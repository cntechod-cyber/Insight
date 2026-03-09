using FluentAssertions;
using Insight.Application.Models.Integrity;
using Insight.Infrastructure.Options;
using Insight.Infrastructure.Services.Integrity;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using System.Security.Cryptography;
using System.Text.Json;

namespace Insight.Tests.Web;

/// <summary>
/// 文件完整性检查器测试。
/// </summary>
[TestFixture]
public class FileIntegrityCheckerTests
{
    /// <summary>
    /// 测试基线与文件一致时返回通过结果。
    /// </summary>
    [Test]
    public async Task Should_ReturnValid_When_FilesMatchBaseline()
    {
        string root = CreateTempRoot();
        try
        {
            string filePath = Path.Combine(root, "sample.txt");
            await File.WriteAllTextAsync(filePath, "hello");
            string hash = await ComputeSha256Async(filePath);
            await WriteBaselineAsync(root, new FileIntegrityBaselineDocument
            {
                Files = new[]
                {
                    new FileIntegrityBaselineEntry
                    {
                        Path = "sample.txt",
                        Sha256 = hash
                    }
                }
            });

            var checker = CreateChecker(root);
            FileIntegrityCheckResult result = await checker.CheckAsync(CancellationToken.None);

            result.IsValid.Should().BeTrue();
            result.Issues.Should().BeEmpty();
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    /// <summary>
    /// 测试文件哈希与基线不一致时返回失败结果。
    /// </summary>
    [Test]
    public async Task Should_ReturnInvalid_When_FileHashMismatch()
    {
        string root = CreateTempRoot();
        try
        {
            string filePath = Path.Combine(root, "sample.txt");
            await File.WriteAllTextAsync(filePath, "hello");
            await WriteBaselineAsync(root, new FileIntegrityBaselineDocument
            {
                Files = new[]
                {
                    new FileIntegrityBaselineEntry
                    {
                        Path = "sample.txt",
                        Sha256 = "DEADBEEF"
                    }
                }
            });

            var checker = CreateChecker(root);
            FileIntegrityCheckResult result = await checker.CheckAsync(CancellationToken.None);

            result.IsValid.Should().BeFalse();
            result.Issues.Should().ContainSingle();
            result.Issues[0].FilePath.Should().Be("sample.txt");
            result.Issues[0].Reason.Should().Be("sha256 mismatch");
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Test]
    public async Task Should_ReturnValid_When_Disabled()
    {
        string root = CreateTempRoot();
        try
        {
            var checker = CreateChecker(root, new FileIntegrityBaselineOptions
            {
                Enabled = false,
                BaselineFilePath = "integrity-baseline.json"
            });

            FileIntegrityCheckResult result = await checker.CheckAsync(CancellationToken.None);

            result.IsValid.Should().BeTrue();
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Test]
    public async Task Should_ReturnInvalid_When_BaselineMissing()
    {
        string root = CreateTempRoot();
        try
        {
            var checker = CreateChecker(root, new FileIntegrityBaselineOptions
            {
                Enabled = true,
                BaselineFilePath = "integrity-baseline.json"
            });

            FileIntegrityCheckResult result = await checker.CheckAsync(CancellationToken.None);

            result.IsValid.Should().BeFalse();
            result.Issues.Should().ContainSingle(issue => issue.Reason == "baseline file is missing");
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Test]
    public async Task Should_ReturnInvalid_When_BaselineEmpty()
    {
        string root = CreateTempRoot();
        try
        {
            await WriteBaselineAsync(root, new FileIntegrityBaselineDocument());
            var checker = CreateChecker(root, new FileIntegrityBaselineOptions
            {
                Enabled = true,
                BaselineFilePath = "integrity-baseline.json"
            });

            FileIntegrityCheckResult result = await checker.CheckAsync(CancellationToken.None);

            result.IsValid.Should().BeFalse();
            result.Issues.Should().ContainSingle(issue => issue.Reason == "baseline content is invalid");
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Test]
    public async Task Should_ReturnInvalid_When_BaselineEntryInvalid()
    {
        string root = CreateTempRoot();
        try
        {
            await WriteBaselineAsync(root, new FileIntegrityBaselineDocument
            {
                Files = new[]
                {
                    new FileIntegrityBaselineEntry
                    {
                        Path = " ",
                        Sha256 = ""
                    }
                }
            });
            var checker = CreateChecker(root);

            FileIntegrityCheckResult result = await checker.CheckAsync(CancellationToken.None);

            result.IsValid.Should().BeFalse();
            result.Issues.Should().ContainSingle(issue => issue.Reason == "baseline entry is invalid");
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Test]
    public async Task Should_ReturnInvalid_When_PathEscapesRoot()
    {
        string root = CreateTempRoot();
        try
        {
            await WriteBaselineAsync(root, new FileIntegrityBaselineDocument
            {
                Files = new[]
                {
                    new FileIntegrityBaselineEntry
                    {
                        Path = "..\\outside.txt",
                        Sha256 = "DEADBEEF"
                    }
                }
            });
            var checker = CreateChecker(root);

            FileIntegrityCheckResult result = await checker.CheckAsync(CancellationToken.None);

            result.IsValid.Should().BeFalse();
            result.Issues.Should().ContainSingle(issue => issue.Reason == "path escapes content root");
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Test]
    public async Task Should_ReturnInvalid_When_FileMissing()
    {
        string root = CreateTempRoot();
        try
        {
            await WriteBaselineAsync(root, new FileIntegrityBaselineDocument
            {
                Files = new[]
                {
                    new FileIntegrityBaselineEntry
                    {
                        Path = "missing.txt",
                        Sha256 = "DEADBEEF"
                    }
                }
            });
            var checker = CreateChecker(root);

            FileIntegrityCheckResult result = await checker.CheckAsync(CancellationToken.None);

            result.IsValid.Should().BeFalse();
            result.Issues.Should().ContainSingle(issue => issue.Reason == "file is missing");
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Test]
    public async Task Should_LimitReportedIssues_When_ExceedingMax()
    {
        string root = CreateTempRoot();
        try
        {
            await WriteBaselineAsync(root, new FileIntegrityBaselineDocument
            {
                Files = new[]
                {
                    new FileIntegrityBaselineEntry { Path = "missing-1.txt", Sha256 = "DEAD" },
                    new FileIntegrityBaselineEntry { Path = "missing-2.txt", Sha256 = "DEAD" },
                    new FileIntegrityBaselineEntry { Path = "missing-3.txt", Sha256 = "DEAD" }
                }
            });
            var checker = CreateChecker(root, new FileIntegrityBaselineOptions
            {
                Enabled = true,
                BaselineFilePath = "integrity-baseline.json",
                MaxReportedIssues = 1
            });

            FileIntegrityCheckResult result = await checker.CheckAsync(CancellationToken.None);

            result.IsValid.Should().BeFalse();
            result.Issues.Should().HaveCount(1);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    private static string CreateTempRoot()
    {
        string root = Path.Combine(Path.GetTempPath(), $"insight-integrity-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        return root;
    }

    private static async Task WriteBaselineAsync(string root, FileIntegrityBaselineDocument baseline)
    {
        string baselinePath = Path.Combine(root, "integrity-baseline.json");
        await File.WriteAllTextAsync(baselinePath, JsonSerializer.Serialize(baseline));
    }

    private static FileIntegrityChecker CreateChecker(string root, FileIntegrityBaselineOptions? baselineOptions = null)
    {
        var env = new Mock<IHostEnvironment>();
        env.SetupGet(x => x.ContentRootPath).Returns(root);
        var options = Options.Create(baselineOptions ?? new FileIntegrityBaselineOptions
        {
            Enabled = true,
            BaselineFilePath = "integrity-baseline.json"
        });
        return new FileIntegrityChecker(env.Object, options);
    }

    private static async Task<string> ComputeSha256Async(string filePath)
    {
        await using FileStream stream = File.OpenRead(filePath);
        using SHA256 sha256 = SHA256.Create();
        byte[] hash = await sha256.ComputeHashAsync(stream);
        return Convert.ToHexString(hash);
    }
}
