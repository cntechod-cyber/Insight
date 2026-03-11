using FluentAssertions;
using Insight.Application.Models.Integrity;
using Insight.Infrastructure.Options;
using Insight.Infrastructure.Services.Integrity;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class FileIntegrityCheckerTests
{
    [Test]
    public async Task Should_ReturnValid_When_Disabled()
    {
        string root = CreateTempRoot();
        var environment = new Mock<IHostEnvironment>();
        environment.SetupGet(x => x.ContentRootPath).Returns(root);
        var options = Options.Create(new FileIntegrityBaselineOptions { Enabled = false });
        var checker = new FileIntegrityChecker(environment.Object, options);

        FileIntegrityCheckResult result = await checker.CheckAsync(CancellationToken.None);

        result.IsValid.Should().BeTrue();
    }

    [Test]
    public async Task Should_ReturnInvalid_When_BaselineMissing()
    {
        string root = CreateTempRoot();
        var environment = new Mock<IHostEnvironment>();
        environment.SetupGet(x => x.ContentRootPath).Returns(root);
        var options = Options.Create(new FileIntegrityBaselineOptions { Enabled = true, BaselineFilePath = "missing-baseline.json" });
        var checker = new FileIntegrityChecker(environment.Object, options);

        FileIntegrityCheckResult result = await checker.CheckAsync(CancellationToken.None);

        result.IsValid.Should().BeFalse();
        result.Issues.Should().ContainSingle(issue => issue.Reason.Contains("baseline file is missing"));
    }

    [Test]
    public async Task Should_ReturnInvalid_When_BaselineContentInvalid()
    {
        string root = CreateTempRoot();
        string baselinePath = Path.Combine(root, "baseline.json");
        await File.WriteAllTextAsync(baselinePath, "{\"Files\":[]}");
        var environment = new Mock<IHostEnvironment>();
        environment.SetupGet(x => x.ContentRootPath).Returns(root);
        var options = Options.Create(new FileIntegrityBaselineOptions { Enabled = true, BaselineFilePath = "baseline.json" });
        var checker = new FileIntegrityChecker(environment.Object, options);

        FileIntegrityCheckResult result = await checker.CheckAsync(CancellationToken.None);

        result.IsValid.Should().BeFalse();
        result.Issues.Should().ContainSingle(issue => issue.Reason.Contains("baseline content is invalid"));
    }

    [Test]
    public async Task Should_ReturnInvalid_When_PathEscapesContentRoot()
    {
        string root = CreateTempRoot();
        var baseline = new FileIntegrityBaselineDocument
        {
            Files = new[]
            {
                new FileIntegrityBaselineEntry { Path = "..\\escape.txt", Sha256 = "ABC" }
            }
        };
        string baselinePath = Path.Combine(root, "baseline.json");
        await File.WriteAllTextAsync(baselinePath, JsonSerializer.Serialize(baseline));
        var environment = new Mock<IHostEnvironment>();
        environment.SetupGet(x => x.ContentRootPath).Returns(root);
        var options = Options.Create(new FileIntegrityBaselineOptions { Enabled = true, BaselineFilePath = "baseline.json" });
        var checker = new FileIntegrityChecker(environment.Object, options);

        FileIntegrityCheckResult result = await checker.CheckAsync(CancellationToken.None);

        result.IsValid.Should().BeFalse();
        result.Issues.Should().ContainSingle(issue => issue.Reason.Contains("path escapes content root"));
    }

    [Test]
    public async Task Should_ReturnInvalid_When_FileMissingOrHashMismatch()
    {
        string root = CreateTempRoot();
        string filePath = Path.Combine(root, "data.txt");
        await File.WriteAllTextAsync(filePath, "data");
        string wrongHash = ComputeSha256("other");
        var baseline = new FileIntegrityBaselineDocument
        {
            Files = new[]
            {
                new FileIntegrityBaselineEntry { Path = "missing.txt", Sha256 = wrongHash },
                new FileIntegrityBaselineEntry { Path = "data.txt", Sha256 = wrongHash }
            }
        };
        string baselinePath = Path.Combine(root, "baseline.json");
        await File.WriteAllTextAsync(baselinePath, JsonSerializer.Serialize(baseline));
        var environment = new Mock<IHostEnvironment>();
        environment.SetupGet(x => x.ContentRootPath).Returns(root);
        var options = Options.Create(new FileIntegrityBaselineOptions { Enabled = true, BaselineFilePath = "baseline.json" });
        var checker = new FileIntegrityChecker(environment.Object, options);

        FileIntegrityCheckResult result = await checker.CheckAsync(CancellationToken.None);

        result.IsValid.Should().BeFalse();
        result.Issues.Should().Contain(issue => issue.Reason.Contains("file is missing"));
        result.Issues.Should().Contain(issue => issue.Reason.Contains("sha256 mismatch"));
    }

    [Test]
    public async Task Should_ReturnInvalid_When_BaselineEntryInvalid()
    {
        string root = CreateTempRoot();
        var baseline = new FileIntegrityBaselineDocument
        {
            Files = new[]
            {
                new FileIntegrityBaselineEntry { Path = " ", Sha256 = " " }
            }
        };
        string baselinePath = Path.Combine(root, "baseline.json");
        await File.WriteAllTextAsync(baselinePath, JsonSerializer.Serialize(baseline));
        var environment = new Mock<IHostEnvironment>();
        environment.SetupGet(x => x.ContentRootPath).Returns(root);
        var options = Options.Create(new FileIntegrityBaselineOptions { Enabled = true, BaselineFilePath = "baseline.json" });
        var checker = new FileIntegrityChecker(environment.Object, options);

        FileIntegrityCheckResult result = await checker.CheckAsync(CancellationToken.None);

        result.IsValid.Should().BeFalse();
        result.Issues.Should().ContainSingle(issue => issue.Reason.Contains("baseline entry is invalid"));
    }

    [Test]
    public async Task Should_LimitReportedIssues_When_MaxReached()
    {
        string root = CreateTempRoot();
        var baseline = new FileIntegrityBaselineDocument
        {
            Files = new[]
            {
                new FileIntegrityBaselineEntry { Path = "missing1.txt", Sha256 = "AA" },
                new FileIntegrityBaselineEntry { Path = "missing2.txt", Sha256 = "BB" }
            }
        };
        string baselinePath = Path.Combine(root, "baseline.json");
        await File.WriteAllTextAsync(baselinePath, JsonSerializer.Serialize(baseline));
        var environment = new Mock<IHostEnvironment>();
        environment.SetupGet(x => x.ContentRootPath).Returns(root);
        var options = Options.Create(new FileIntegrityBaselineOptions
        {
            Enabled = true,
            BaselineFilePath = "baseline.json",
            MaxReportedIssues = 1
        });
        var checker = new FileIntegrityChecker(environment.Object, options);

        FileIntegrityCheckResult result = await checker.CheckAsync(CancellationToken.None);

        result.IsValid.Should().BeFalse();
        result.Issues.Should().HaveCount(1);
    }

    [Test]
    public async Task Should_UseAbsoluteBaselinePath_When_Configured()
    {
        string root = CreateTempRoot();
        string dataPath = Path.Combine(root, "abs.txt");
        await File.WriteAllTextAsync(dataPath, "abs");
        string hash = ComputeSha256("abs");
        var baseline = new FileIntegrityBaselineDocument
        {
            Files = new[]
            {
                new FileIntegrityBaselineEntry { Path = "abs.txt", Sha256 = hash }
            }
        };
        string baselineFolder = CreateTempRoot();
        string baselinePath = Path.Combine(baselineFolder, "baseline.json");
        await File.WriteAllTextAsync(baselinePath, JsonSerializer.Serialize(baseline));
        var environment = new Mock<IHostEnvironment>();
        environment.SetupGet(x => x.ContentRootPath).Returns(root);
        var options = Options.Create(new FileIntegrityBaselineOptions
        {
            Enabled = true,
            BaselineFilePath = baselinePath
        });
        var checker = new FileIntegrityChecker(environment.Object, options);

        FileIntegrityCheckResult result = await checker.CheckAsync(CancellationToken.None);

        result.IsValid.Should().BeTrue();
    }

    [Test]
    public async Task Should_ReturnValid_When_BaselineMatches()
    {
        string root = CreateTempRoot();
        string filePath = Path.Combine(root, "ok.txt");
        await File.WriteAllTextAsync(filePath, "ok");
        string hash = ComputeSha256("ok");
        var baseline = new FileIntegrityBaselineDocument
        {
            Files = new[]
            {
                new FileIntegrityBaselineEntry { Path = "ok.txt", Sha256 = hash }
            }
        };
        string baselinePath = Path.Combine(root, "baseline.json");
        await File.WriteAllTextAsync(baselinePath, JsonSerializer.Serialize(baseline));
        var environment = new Mock<IHostEnvironment>();
        environment.SetupGet(x => x.ContentRootPath).Returns(root);
        var options = Options.Create(new FileIntegrityBaselineOptions { Enabled = true, BaselineFilePath = "baseline.json" });
        var checker = new FileIntegrityChecker(environment.Object, options);

        FileIntegrityCheckResult result = await checker.CheckAsync(CancellationToken.None);

        result.IsValid.Should().BeTrue();
    }

    private static string CreateTempRoot()
    {
        string root = Path.Combine(Path.GetTempPath(), "insight-integrity-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        return root;
    }

    private static string ComputeSha256(string content)
    {
        using SHA256 sha256 = SHA256.Create();
        byte[] hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(content));
        return Convert.ToHexString(hash);
    }
}
