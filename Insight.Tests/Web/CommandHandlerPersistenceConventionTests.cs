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
