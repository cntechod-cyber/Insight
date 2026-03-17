using FluentAssertions;
using Insight.Shared.Events.Implementations;
using Insight.Shared.Events.Interfaces;
using Insight.Tests.Shared;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace Insight.Tests.Events
{
    /// <summary>
    /// 事件发布器测试。
    /// </summary>
    [TestFixture]
    public class EventPublisherTests : TestBase
    {
        /// <summary>
        /// 服务集合。
        /// </summary>
        private IServiceCollection _serviceCollection = null!;

        /// <summary>
        /// 服务提供器。
        /// </summary>
        private IServiceProvider _serviceProvider = null!;

        /// <summary>
        /// 日志记录器模拟。
        /// </summary>
        private Mock<ILogger<EventPublisher>> _mockLogger = null!;

        [SetUp]
        public void Setup()
        {
            _serviceCollection = new ServiceCollection();
            _mockLogger = new Mock<ILogger<EventPublisher>>();
        }

        /// <summary>
        /// 测试发布事件到单个处理器。
        /// </summary>
        [Test]
        public async Task Should_PublishEventToSingleHandler_When_HandlerRegistered()
        {
            // Arrange
            var testEvent = new TestEvent { Message = "Test Message" };
            var mockHandler = new Mock<IEventHandler<TestEvent>>();
            mockHandler
                .Setup(h => h.HandleAsync(testEvent, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            _serviceCollection.AddSingleton(mockHandler.Object);
            _serviceProvider = _serviceCollection.BuildServiceProvider();
            var publisher = new EventPublisher(_serviceProvider, _mockLogger.Object);

            // Act
            await publisher.PublishAsync(testEvent);

            // Assert
            mockHandler.Verify(h => h.HandleAsync(testEvent, It.IsAny<CancellationToken>()), Times.Once);
        }

        /// <summary>
        /// 测试发布事件到多个处理器。
        /// </summary>
        [Test]
        public async Task Should_PublishEventToMultipleHandlers_When_MultipleHandlersRegistered()
        {
            // Arrange
            var testEvent = new TestEvent { Message = "Test Message" };
            var mockHandler1 = new Mock<IEventHandler<TestEvent>>();
            var mockHandler2 = new Mock<IEventHandler<TestEvent>>();

            mockHandler1
                .Setup(h => h.HandleAsync(testEvent, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
            mockHandler2
                .Setup(h => h.HandleAsync(testEvent, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            _serviceCollection.AddSingleton(mockHandler1.Object);
            _serviceCollection.AddSingleton(mockHandler2.Object);
            _serviceProvider = _serviceCollection.BuildServiceProvider();
            var publisher = new EventPublisher(_serviceProvider, _mockLogger.Object);

            // Act
            await publisher.PublishAsync(testEvent);

            // Assert
            mockHandler1.Verify(h => h.HandleAsync(testEvent, It.IsAny<CancellationToken>()), Times.Once);
            mockHandler2.Verify(h => h.HandleAsync(testEvent, It.IsAny<CancellationToken>()), Times.Once);
        }

        /// <summary>
        /// 测试发布事件的异常处理。
        /// </summary>
        [Test]
        public async Task Should_ContinuePublishing_When_HandlerThrowsException()
        {
            // Arrange
            var testEvent = new TestEvent { Message = "Test Message" };
            var mockHandler1 = new Mock<IEventHandler<TestEvent>>();
            var mockHandler2 = new Mock<IEventHandler<TestEvent>>();

            mockHandler1
                .Setup(h => h.HandleAsync(testEvent, It.IsAny<CancellationToken>()))
                .Throws(new InvalidOperationException("Handler error"));
            mockHandler2
                .Setup(h => h.HandleAsync(testEvent, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            _serviceCollection.AddSingleton(mockHandler1.Object);
            _serviceCollection.AddSingleton(mockHandler2.Object);
            _serviceProvider = _serviceCollection.BuildServiceProvider();
            var publisher = new EventPublisher(_serviceProvider, _mockLogger.Object);

            // Act
            var action = async () => await publisher.PublishAsync(testEvent);

            // Assert
            await action.Should().ThrowAsync<AggregateException>();
            mockHandler1.Verify(h => h.HandleAsync(testEvent, It.IsAny<CancellationToken>()), Times.Once);
            mockHandler2.Verify(h => h.HandleAsync(testEvent, It.IsAny<CancellationToken>()), Times.Once);
        }

        /// <summary>
        /// 测试取消时应立即传播取消异常。
        /// </summary>
        [Test]
        public async Task Should_ThrowOperationCanceledException_When_CancellationRequested()
        {
            // Arrange
            var testEvent = new TestEvent { Message = "Test Message" };
            var cancellationTokenSource = new CancellationTokenSource();
            cancellationTokenSource.Cancel();
            var mockHandler = new Mock<IEventHandler<TestEvent>>();
            mockHandler
                .Setup(h => h.HandleAsync(testEvent, cancellationTokenSource.Token))
                .ThrowsAsync(new OperationCanceledException(cancellationTokenSource.Token));

            _serviceCollection.AddSingleton(mockHandler.Object);
            _serviceProvider = _serviceCollection.BuildServiceProvider();
            var publisher = new EventPublisher(_serviceProvider, _mockLogger.Object);

            // Act
            var action = async () => await publisher.PublishAsync(testEvent, cancellationTokenSource.Token);

            // Assert
            await action.Should().ThrowAsync<OperationCanceledException>();
        }

        /// <summary>
        /// 测试发布空事件应抛出异常。
        /// </summary>
        [Test]
        public async Task Should_ThrowArgumentNullException_When_EventIsNull()
        {
            // Arrange
            _serviceProvider = _serviceCollection.BuildServiceProvider();
            var publisher = new EventPublisher(_serviceProvider, _mockLogger.Object);
            TestEvent? nullEvent = null;

            // Act
            var action = async () => await publisher.PublishAsync(nullEvent!);

            // Assert
            await action.Should().ThrowAsync<ArgumentNullException>();
        }

        /// <summary>
        /// 测试发布事件且等待处理完成。
        /// </summary>
        [Test]
        public async Task Should_PublishAndWaitAsync_When_HandlersRegistered()
        {
            // Arrange
            var testEvent = new TestEvent { Message = "Test Message" };
            var mockHandler1 = new Mock<IEventHandler<TestEvent>>();
            var mockHandler2 = new Mock<IEventHandler<TestEvent>>();

            mockHandler1
                .Setup(h => h.HandleAsync(testEvent, It.IsAny<CancellationToken>()))
                .Returns(async () => { await Task.Delay(50); });
            mockHandler2
                .Setup(h => h.HandleAsync(testEvent, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            _serviceCollection.AddSingleton(mockHandler1.Object);
            _serviceCollection.AddSingleton(mockHandler2.Object);
            _serviceProvider = _serviceCollection.BuildServiceProvider();
            var publisher = new EventPublisher(_serviceProvider, _mockLogger.Object);

            // Act
            await publisher.PublishAndWaitAsync(testEvent);

            // Assert
            mockHandler1.Verify(h => h.HandleAsync(testEvent, It.IsAny<CancellationToken>()), Times.Once);
            mockHandler2.Verify(h => h.HandleAsync(testEvent, It.IsAny<CancellationToken>()), Times.Once);
        }

        /// <summary>
        /// 测试发布事件且等待处理完成时的异常。
        /// </summary>
        [Test]
        public async Task Should_PublishAndWaitAsync_WithExceptionFromHandler()
        {
            // Arrange
            var testEvent = new TestEvent { Message = "Test Message" };
            var mockHandler = new Mock<IEventHandler<TestEvent>>();

            mockHandler
                .Setup(h => h.HandleAsync(testEvent, It.IsAny<CancellationToken>()))
                .Throws(new InvalidOperationException("Handler error"));

            _serviceCollection.AddSingleton(mockHandler.Object);
            _serviceProvider = _serviceCollection.BuildServiceProvider();
            var publisher = new EventPublisher(_serviceProvider, _mockLogger.Object);

            // Act
            var action = async () => await publisher.PublishAndWaitAsync(testEvent);

            // Assert
            await action.Should().ThrowAsync<InvalidOperationException>();
        }

        /// <summary>
        /// 测试发布事件时无可用处理器。
        /// </summary>
        [Test]
        public async Task Should_PublishEvent_When_NoHandlersRegistered()
        {
            // Arrange
            var testEvent = new TestEvent { Message = "Test Message" };
            _serviceProvider = _serviceCollection.BuildServiceProvider();
            var publisher = new EventPublisher(_serviceProvider, _mockLogger.Object);

            // Act
            var action = async () => await publisher.PublishAsync(testEvent);

            // Assert
            await action.Should().NotThrowAsync();
        }

        /// <summary>
        /// 测试发布事件传递取消令牌。
        /// </summary>
        [Test]
        public async Task Should_PassCancellationToken_ToHandler()
        {
            // Arrange
            var testEvent = new TestEvent { Message = "Test Message" };
            var cancellationToken = new CancellationToken();
            var mockHandler = new Mock<IEventHandler<TestEvent>>();

            mockHandler
                .Setup(h => h.HandleAsync(testEvent, cancellationToken))
                .Returns(Task.CompletedTask);

            _serviceCollection.AddSingleton(mockHandler.Object);
            _serviceProvider = _serviceCollection.BuildServiceProvider();
            var publisher = new EventPublisher(_serviceProvider, _mockLogger.Object);

            // Act
            await publisher.PublishAsync(testEvent, cancellationToken);

            // Assert
            mockHandler.Verify(h => h.HandleAsync(testEvent, cancellationToken), Times.Once);
        }

        /// <summary>
        /// 测试事件的 PublishAndWaitAsync 当没有处理器时。
        /// </summary>
        [Test]
        public async Task Should_PublishAndWaitAsync_When_NoHandlersRegistered()
        {
            // Arrange
            var testEvent = new TestEvent { Message = "Test Message" };
            _serviceProvider = _serviceCollection.BuildServiceProvider();
            var publisher = new EventPublisher(_serviceProvider, _mockLogger.Object);

            // Act
            var action = async () => await publisher.PublishAndWaitAsync(testEvent);

            // Assert
            await action.Should().NotThrowAsync();
        }
    }

}
