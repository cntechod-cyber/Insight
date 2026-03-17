using FluentAssertions;
using Insight.Application.Modules.DepartmentManagement.Commands;
using Insight.Application.Modules.DepartmentManagement.Models;
using Insight.Application.Modules.DepartmentManagement.Queries;
using Insight.Infrastructure.Core.Data;
using Insight.Models.Entities;
using Insight.Shared.Results.Interfaces;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class DepartmentCommandHandlerTests
{
    [Test]
    public async Task Should_CreateDepartment_When_CommandValid()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;
        var handler = new CreateDepartmentCommandHandler(context, new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context));

        IResult<DepartmentSummary> result = await ExecuteWithTransactionAsync(context, handler, new CreateDepartmentCommand
        {
            DepartmentCode = "D-100",
            Name = "研发中心"
        });

        result.IsSuccess.Should().BeTrue();
        context.Departments.Should().ContainSingle(item => item.DepartmentCode == "D-100" && item.Name == "研发中心");
    }

    [Test]
    public async Task Should_ReturnConflict_When_DepartmentCodeExists()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;
        context.Departments.Add(new Department
        {
            DepartmentCode = "D-101",
            Name = "财务",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        });
        await context.SaveChangesAsync();
        var handler = new CreateDepartmentCommandHandler(context, new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context));

        IResult<DepartmentSummary> result = await ExecuteWithTransactionAsync(context, handler, new CreateDepartmentCommand
        {
            DepartmentCode = "D-101",
            Name = "重复部门"
        });

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("DEPARTMENT_CODE_CONFLICT");
    }

    [Test]
    public async Task Should_ReturnParentNotFound_When_ParentMissing()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;
        var handler = new CreateDepartmentCommandHandler(context, new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context));

        IResult<DepartmentSummary> result = await ExecuteWithTransactionAsync(context, handler, new CreateDepartmentCommand
        {
            DepartmentCode = "D-102",
            Name = "子部门",
            ParentId = 99
        });

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("DEPARTMENT_PARENT_NOT_FOUND");
    }

    [Test]
    public async Task Should_ReturnInvalid_When_UpdateIdInvalid()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;
        var handler = new UpdateDepartmentCommandHandler(context, new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context));

        IResult<DepartmentSummary> result = await handler.HandleAsync(new UpdateDepartmentCommand
        {
            Id = 0,
            DepartmentCode = "D-200"
        });

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("DEPARTMENT_ID_INVALID");
    }

    [Test]
    public async Task Should_ReturnEmpty_When_NoFieldsProvided()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;
        var handler = new UpdateDepartmentCommandHandler(context, new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context));

        IResult<DepartmentSummary> result = await handler.HandleAsync(new UpdateDepartmentCommand
        {
            Id = 1
        });

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("DEPARTMENT_UPDATE_EMPTY");
    }

    [Test]
    public async Task Should_ReturnNotFound_When_DepartmentMissing()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;
        var handler = new UpdateDepartmentCommandHandler(context, new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context));

        IResult<DepartmentSummary> result = await handler.HandleAsync(new UpdateDepartmentCommand
        {
            Id = 1,
            Name = "不存在"
        });

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("DEPARTMENT_NOT_FOUND");
    }

    [Test]
    public async Task Should_ReturnConflict_When_UpdateCodeExists()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;
        context.Departments.Add(new Department
        {
            DepartmentCode = "D-201",
            Name = "部门A",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        });
        context.Departments.Add(new Department
        {
            DepartmentCode = "D-202",
            Name = "部门B",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        });
        await context.SaveChangesAsync();
        var handler = new UpdateDepartmentCommandHandler(context, new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context));

        Department existing = context.Departments.Single(item => item.DepartmentCode == "D-202");
        IResult<DepartmentSummary> result = await handler.HandleAsync(new UpdateDepartmentCommand
        {
            Id = existing.Id,
            DepartmentCode = "D-201"
        });

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("DEPARTMENT_CODE_CONFLICT");
    }

    [Test]
    public async Task Should_ReturnParentInvalid_When_ParentSame()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;
        var entity = new Department
        {
            DepartmentCode = "D-203",
            Name = "部门C",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        };
        context.Departments.Add(entity);
        await context.SaveChangesAsync();
        var handler = new UpdateDepartmentCommandHandler(context, new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context));

        IResult<DepartmentSummary> result = await handler.HandleAsync(new UpdateDepartmentCommand
        {
            Id = entity.Id,
            ParentId = entity.Id
        });

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("DEPARTMENT_PARENT_INVALID");
    }

    [Test]
    public async Task Should_ReturnParentNotFound_When_ParentInactive()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;
        var parent = new Department
        {
            DepartmentCode = "D-204",
            Name = "父部门",
            IsActive = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        };
        var child = new Department
        {
            DepartmentCode = "D-205",
            Name = "子部门",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        };
        context.Departments.AddRange(parent, child);
        await context.SaveChangesAsync();
        var handler = new UpdateDepartmentCommandHandler(context, new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context));

        IResult<DepartmentSummary> result = await handler.HandleAsync(new UpdateDepartmentCommand
        {
            Id = child.Id,
            ParentId = parent.Id
        });

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("DEPARTMENT_PARENT_NOT_FOUND");
    }

    [Test]
    public async Task Should_UpdateDepartment_When_Valid()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;
        var parent = new Department
        {
            DepartmentCode = "D-206",
            Name = "父部门",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        };
        var child = new Department
        {
            DepartmentCode = "D-207",
            Name = "子部门",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        };
        context.Departments.AddRange(parent, child);
        await context.SaveChangesAsync();
        var handler = new UpdateDepartmentCommandHandler(context, new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context));

        IResult<DepartmentSummary> result = await handler.HandleAsync(new UpdateDepartmentCommand
        {
            Id = child.Id,
            DepartmentCode = "D-207-NEW",
            Name = "子部门新",
            ParentId = parent.Id
        });

        result.IsSuccess.Should().BeTrue();
        Department updated = context.Departments.Single(item => item.Id == child.Id);
        updated.DepartmentCode.Should().Be("D-207-NEW");
        updated.Name.Should().Be("子部门新");
        updated.ParentId.Should().Be(parent.Id);
        updated.UpdatedAt.Should().NotBeNull();
    }

    [Test]
    public async Task Should_EnableDepartment_When_Valid()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;
        var entity = new Department
        {
            DepartmentCode = "D-208",
            Name = "停用部门",
            IsActive = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        };
        context.Departments.Add(entity);
        await context.SaveChangesAsync();
        var handler = new EnableDepartmentCommandHandler(context, new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context));

        IResult<bool> result = await handler.HandleAsync(new EnableDepartmentCommand { Id = entity.Id });

        result.IsSuccess.Should().BeTrue();
        context.Departments.Single(item => item.Id == entity.Id).IsActive.Should().BeTrue();
    }

    [Test]
    public async Task Should_ReturnNotFound_When_EnableTargetMissing()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;
        var handler = new EnableDepartmentCommandHandler(context, new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context));

        IResult<bool> result = await handler.HandleAsync(new EnableDepartmentCommand { Id = 999 });

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("DEPARTMENT_NOT_FOUND");
    }

    [Test]
    public async Task Should_DisableDepartment_When_Valid()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;
        var entity = new Department
        {
            DepartmentCode = "D-209",
            Name = "启用部门",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        };
        context.Departments.Add(entity);
        await context.SaveChangesAsync();
        var handler = new DisableDepartmentCommandHandler(context, new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context));

        IResult<bool> result = await handler.HandleAsync(new DisableDepartmentCommand { Id = entity.Id });

        result.IsSuccess.Should().BeTrue();
        context.Departments.Single(item => item.Id == entity.Id).IsActive.Should().BeFalse();
    }

    [Test]
    public async Task Should_ReturnInvalid_When_DisableIdInvalid()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;
        var handler = new DisableDepartmentCommandHandler(context, new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context));

        IResult<bool> result = await handler.HandleAsync(new DisableDepartmentCommand { Id = 0 });

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("DEPARTMENT_ID_INVALID");
    }

    [Test]
    public async Task Should_ReturnDepartmentList_WithIncludeInactive()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;
        context.Departments.Add(new Department
        {
            DepartmentCode = "D-210",
            Name = "启用部门",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        });
        context.Departments.Add(new Department
        {
            DepartmentCode = "D-211",
            Name = "停用部门",
            IsActive = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        });
        await context.SaveChangesAsync();
        var handler = new GetDepartmentListQueryHandler(context);

        IResult<IReadOnlyCollection<DepartmentSummary>> activeOnly = await handler.HandleAsync(new GetDepartmentListQuery { IncludeInactive = false });
        IResult<IReadOnlyCollection<DepartmentSummary>> includeInactive = await handler.HandleAsync(new GetDepartmentListQuery { IncludeInactive = true });

        activeOnly.IsSuccess.Should().BeTrue();
        activeOnly.Value.Should().HaveCount(1);
        includeInactive.IsSuccess.Should().BeTrue();
        includeInactive.Value.Should().HaveCount(2);
    }

    [Test]
    public async Task Should_DeleteDepartment_When_NoChildrenOrUsers()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;
        var entity = new Department
        {
            DepartmentCode = "D-212",
            Name = "待删除部门",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        };
        context.Departments.Add(entity);
        await context.SaveChangesAsync();
        var handler = new DeleteDepartmentCommandHandler(context, new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context));

        IResult<bool> result = await handler.HandleAsync(new DeleteDepartmentCommand { Id = entity.Id });

        result.IsSuccess.Should().BeTrue();
        Department deleted = context.Departments.Single(item => item.Id == entity.Id);
        deleted.IsDeleted.Should().BeTrue();
        deleted.IsActive.Should().BeFalse();
    }

    [Test]
    public async Task Should_ReturnFailure_When_DeleteDepartmentHasChildren()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;
        var parent = new Department
        {
            DepartmentCode = "D-213",
            Name = "父部门",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        };
        context.Departments.Add(parent);
        await context.SaveChangesAsync();
        context.Departments.Add(new Department
        {
            DepartmentCode = "D-214",
            Name = "子部门",
            ParentId = parent.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        });
        await context.SaveChangesAsync();
        var handler = new DeleteDepartmentCommandHandler(context, new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context));

        IResult<bool> result = await handler.HandleAsync(new DeleteDepartmentCommand { Id = parent.Id });

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("DEPARTMENT_HAS_CHILDREN");
    }

    [Test]
    public async Task Should_ReturnFailure_When_DeleteDepartmentHasUsers()
    {
        var contextInfo = await CreateDbContextAsync();
        using var connection = contextInfo.Connection;
        await using var context = contextInfo.Context;
        var department = new Department
        {
            DepartmentCode = "D-215",
            Name = "用户部门",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        };
        context.Departments.Add(department);
        await context.SaveChangesAsync();
        context.UserAccounts.Add(new UserAccount
        {
            UserId = "user-dept-1",
            DisplayName = "部门用户",
            Email = "dept-user@test.local",
            DepartmentId = department.Id,
            Roles = "user",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "seed"
        });
        await context.SaveChangesAsync();
        var handler = new DeleteDepartmentCommandHandler(context, new global::Insight.Infrastructure.Modules.SystemManagement.Services.UnitOfWork.UnitOfWork(context));

        IResult<bool> result = await handler.HandleAsync(new DeleteDepartmentCommand { Id = department.Id });

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("DEPARTMENT_HAS_USERS");
    }

    private static async Task<IResult<DepartmentSummary>> ExecuteWithTransactionAsync(
        AppDbContext context,
        CreateDepartmentCommandHandler handler,
        CreateDepartmentCommand command)
    {
        await using var transaction = await context.Database.BeginTransactionAsync();
        IResult<DepartmentSummary> result = await handler.HandleAsync(command, CancellationToken.None);
        if (result.IsSuccess)
        {
            await context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        else
        {
            await transaction.RollbackAsync();
        }

        return result;
    }

    private static async Task<(SqliteConnection Connection, AppDbContext Context)> CreateDbContextAsync()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        return (connection, context);
    }
}


