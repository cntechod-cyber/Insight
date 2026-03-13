using FluentAssertions;
using Insight.Infrastructure.Data;
using Insight.Infrastructure.Migrations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;
using Microsoft.EntityFrameworkCore.Migrations;
using NUnit.Framework;
using System.Reflection;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class MigrationCoverageTests
{
    [Test]
    public void Should_InvokeInitialSchemaMigration()
    {
        InvokeMigration(new InitialSchema());
    }

    [Test]
    public void Should_InvokeUserAndPermissionModulesMigration()
    {
        InvokeMigration(new UserAndPermissionModules());
    }

    [Test]
    public void Should_InvokeRoleDefinitionsMigration()
    {
        InvokeMigration(new RoleDefinitions());
    }

    [Test]
    public void Should_InvokeLicenseEntitlementsMigration()
    {
        InvokeMigration(new LicenseEntitlements20260313());
    }

    [Test]
    public void Should_InvokeLicenseQuotaControlsMigration()
    {
        InvokeMigration(new LicenseQuotaControls20260313());
    }

    [Test]
    public void Should_InvokeModelSnapshotBuildModel()
    {
        Type? snapshotType = typeof(AppDbContext).Assembly.GetType("Insight.Infrastructure.Migrations.AppDbContextModelSnapshot", true);
        object snapshot = Activator.CreateInstance(snapshotType!, true)!;
        var modelBuilder = new ModelBuilder(new ConventionSet());
        MethodInfo? buildModel = snapshotType!.GetMethod("BuildModel", BindingFlags.Instance | BindingFlags.NonPublic);

        buildModel.Should().NotBeNull();
        buildModel!.Invoke(snapshot, new object[] { modelBuilder });

        modelBuilder.Model.Should().NotBeNull();
        modelBuilder.Model.GetEntityTypes().Should().NotBeEmpty();
    }

    private static void InvokeMigration(Migration migration)
    {
        var builder = new MigrationBuilder("Sqlite");
        MethodInfo? up = migration.GetType().GetMethod("Up", BindingFlags.Instance | BindingFlags.NonPublic);
        MethodInfo? down = migration.GetType().GetMethod("Down", BindingFlags.Instance | BindingFlags.NonPublic);

        up.Should().NotBeNull();
        down.Should().NotBeNull();

        up!.Invoke(migration, new object[] { builder });
        down!.Invoke(migration, new object[] { builder });
    }
}
