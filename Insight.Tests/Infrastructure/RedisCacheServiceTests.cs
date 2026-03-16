using FluentAssertions;
using Insight.Infrastructure.Modules.AuditOutbox.Options;
using Insight.Infrastructure.Modules.SystemManagement.Services;
using Moq;
using NUnit.Framework;
using StackExchange.Redis;
using System.Text.Json;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class RedisCacheServiceTests
{
    [Test]
    public void Should_ThrowException_When_KeyInvalid()
    {
        RedisCacheService service = CreateService(out _, out _);

        Func<Task> action = () => service.GetAsync<string>(" ", CancellationToken.None);

        action.Should().ThrowAsync<ArgumentException>();
    }

    [Test]
    public void Should_ThrowException_When_RedisConnectionStringMissing()
    {
        Mock<IConnectionMultiplexer> connectionMultiplexer = new();
        Mock<IDatabase> database = new();
        connectionMultiplexer
            .Setup(x => x.GetDatabase(It.IsAny<int>(), It.IsAny<object>()))
            .Returns(database.Object);
        RedisCacheService service = new(connectionMultiplexer.Object, new CachingProviderSettings
        {
            Provider = "Redis",
            RedisConnectionString = string.Empty
        });

        Func<Task> action = () => service.ExistsAsync("cache:key", CancellationToken.None);

        action.Should().ThrowAsync<InvalidOperationException>();
    }

    [Test]
    public async Task Should_ReturnDefault_When_GetMissed()
    {
        RedisCacheService service = CreateService(out Mock<IDatabase> database, out _);
        database
            .Setup(x => x.StringGetAsync("cache:miss", CommandFlags.None))
            .ReturnsAsync(RedisValue.Null);

        TestPayload? result = await service.GetAsync<TestPayload>("cache:miss", CancellationToken.None);

        result.Should().BeNull();
    }

    [Test]
    public async Task Should_ReturnDeserializedValue_When_GetHit()
    {
        RedisCacheService service = CreateService(out Mock<IDatabase> database, out _);
        string payload = JsonSerializer.Serialize(new TestPayload("p1", 3));
        database
            .Setup(x => x.StringGetAsync("cache:hit", CommandFlags.None))
            .ReturnsAsync(payload);

        TestPayload? result = await service.GetAsync<TestPayload>("cache:hit", CancellationToken.None);

        result.Should().NotBeNull();
        result!.Name.Should().Be("p1");
        result.Count.Should().Be(3);
    }

    [Test]
    public async Task Should_SetValue_When_CalledSetAsync()
    {
        RedisCacheService service = CreateService(out Mock<IDatabase> database, out _);
        TestPayload payload = new("p2", 7);
        TimeSpan expiry = TimeSpan.FromMinutes(5);

        await service.SetAsync("cache:set", payload, expiry, CancellationToken.None);

        var stringSetInvocation = database.Invocations.Single(x => x.Method.Name == nameof(IDatabase.StringSetAsync));
        stringSetInvocation.Arguments[0].Should().Be((RedisKey)"cache:set");
        stringSetInvocation.Arguments[1]!.ToString().Should().Be(JsonSerializer.Serialize(payload));
        database.Verify(x => x.KeyExpireAsync(
            "cache:set",
            expiry,
            ExpireWhen.Always,
            CommandFlags.None), Times.Once);
    }

    [Test]
    public async Task Should_RemoveAndCheckExists_When_Called()
    {
        RedisCacheService service = CreateService(out Mock<IDatabase> database, out _);
        database
            .Setup(x => x.KeyExistsAsync("cache:exists", CommandFlags.None))
            .ReturnsAsync(true);

        await service.RemoveAsync("cache:exists", CancellationToken.None);
        bool exists = await service.ExistsAsync("cache:exists", CancellationToken.None);

        database.Verify(x => x.KeyDeleteAsync("cache:exists", CommandFlags.None), Times.Once);
        exists.Should().BeTrue();
    }

    [Test]
    public void Should_ThrowOperationCanceled_When_CancellationRequested()
    {
        RedisCacheService service = CreateService(out _, out _);
        CancellationToken cancellationToken = new(canceled: true);

        Func<Task> action = () => service.RemoveAsync("cache:key", cancellationToken);

        action.Should().ThrowAsync<OperationCanceledException>();
    }

    private static RedisCacheService CreateService(out Mock<IDatabase> database, out Mock<IConnectionMultiplexer> connectionMultiplexer)
    {
        connectionMultiplexer = new Mock<IConnectionMultiplexer>();
        database = new Mock<IDatabase>();
        connectionMultiplexer
            .Setup(x => x.GetDatabase(It.IsAny<int>(), It.IsAny<object>()))
            .Returns(database.Object);

        return new RedisCacheService(connectionMultiplexer.Object, new CachingProviderSettings
        {
            Provider = "Redis",
            RedisConnectionString = "localhost:6379"
        });
    }

}


