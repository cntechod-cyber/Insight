using System.Text.RegularExpressions;
using FluentAssertions;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class CommandHandlerPersistenceConventionTests
{
    [Test]
    public void Should_NotUse_DirectDbContextWriteApis_InCommandHandlers()
    {
        string handlersPath = GetHandlersPath();
        string[] files = Directory.GetFiles(handlersPath, "*CommandHandler.cs", SearchOption.TopDirectoryOnly);
        Regex[] forbiddenPatterns =
        {
            new("_dbContext\\.[A-Za-z0-9_]+\\.AddAsync\\(", RegexOptions.Compiled),
            new("_dbContext\\.[A-Za-z0-9_]+\\.Add\\(", RegexOptions.Compiled),
            new("_dbContext\\.[A-Za-z0-9_]+\\.Update\\(", RegexOptions.Compiled),
            new("_dbContext\\.[A-Za-z0-9_]+\\.Remove\\(", RegexOptions.Compiled),
            new("_dbContext\\.SaveChangesAsync\\(", RegexOptions.Compiled),
            new("_dbContext\\.SaveChanges\\(", RegexOptions.Compiled)
        };

        List<string> violations = new();
        foreach (string file in files)
        {
            string content = File.ReadAllText(file);
            foreach (Regex pattern in forbiddenPatterns)
            {
                if (pattern.IsMatch(content))
                {
                    violations.Add($"{Path.GetFileName(file)} => {pattern}");
                }
            }
        }

        violations.Should().BeEmpty();
    }

    [Test]
    public void Should_UseUnitOfWorkDependency_InCommandHandlers()
    {
        string handlersPath = GetHandlersPath();
        string[] files = Directory.GetFiles(handlersPath, "*CommandHandler.cs", SearchOption.TopDirectoryOnly);

        List<string> violations = new();
        foreach (string file in files)
        {
            string content = File.ReadAllText(file);
            if (!content.Contains("IUnitOfWork", StringComparison.Ordinal))
            {
                violations.Add($"{Path.GetFileName(file)} => missing IUnitOfWork dependency");
            }
        }

        violations.Should().BeEmpty();
    }

    [Test]
    public void Should_NotUse_ExecuteUpdateAsync_OutsideWhitelistedHandler()
    {
        string handlersPath = GetHandlersPath();
        string[] files = Directory.GetFiles(handlersPath, "*CommandHandler.cs", SearchOption.TopDirectoryOnly);

        List<string> violations = new();
        foreach (string file in files)
        {
            string fileName = Path.GetFileName(file);
            string content = File.ReadAllText(file);
            bool containsExecuteUpdate = content.Contains(".ExecuteUpdateAsync(", StringComparison.Ordinal);
            if (containsExecuteUpdate && !string.Equals(fileName, "RecoverSystemCommandHandler.cs", StringComparison.Ordinal))
            {
                violations.Add($"{fileName} => ExecuteUpdateAsync is not allowed");
            }
        }

        violations.Should().BeEmpty();
    }

    private static string GetHandlersPath()
    {
        return Path.GetFullPath(Path.Combine(
            TestContext.CurrentContext.TestDirectory,
            "..",
            "..",
            "..",
            "..",
            "Insight.Infrastructure",
            "Services",
            "Handlers"));
    }
}
