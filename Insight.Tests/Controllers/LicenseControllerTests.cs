using FluentAssertions;
using Insight.Application.Commands;
using Insight.Application.Interfaces;
using Insight.Application.Models;
using Insight.Application.Queries;
using Insight.Shared.Results.Models;
using Insight.Web.Controllers.Api;
using Insight.Web.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using Insight.Infrastructure.Options;
using Insight.Application.Services;

namespace Insight.Tests.Controllers;

[TestFixture]
public class LicenseControllerTests
{
    private static LicenseController CreateController(
        Mock<ICommandBus> commandBus,
        Mock<IQueryBus> queryBus,
        string traceId,
        Mock<ILicenseIssuerClient>? licenseIssuerClient = null,
        Mock<IServerHardwareDetector>? hardwareDetector = null,
        Mock<ILicenseCertificateVerifier>? certificateVerifier = null)
    {
        var controller = new LicenseController(
            commandBus.Object,
            queryBus.Object,
            Options.Create(new LicenseCertificateOptions
            {
                Enabled = true,
                RequireSignedCertificate = true,
                PublicKeyPemFilePath = "C:/secure/insight/license-public.pem"
            }),
            Options.Create(new LicenseEntitlementOptions
            {
                ExemptPermissionPrefixes = new[] { "users", "roles", "permissions" },
                ExemptPermissions = []
            }),
            licenseIssuerClient?.Object,
            hardwareDetector?.Object,
            certificateVerifier?.Object,
            Options.Create(new LicenseTokenProtectionOptions
            {
                AllowLegacyPlainTextToken = true
            }))
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = traceId }
            }
        };

        return controller;
    }

    [Test]
    public async Task Should_ReturnOkApiResponse_When_ActivateSucceeded()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        commandBus.Setup(x => x.SendAsync<ActivateLicenseCommand, LicenseActivationResult>(
                It.IsAny<ActivateLicenseCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<LicenseActivationResult>.Success(
                new LicenseActivationResult(1, "LIC-001", "Active", DateTime.UtcNow)));

        var controller = CreateController(commandBus, queryBus, "trace-license");

        var result = await controller.ActivateAsync(new ActivateLicenseRequest
        {
            LicenseKey = "LIC-001",
            IdempotencyKey = "idp-lic-1"
        }, CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-license");
    }

    [Test]
    public async Task Should_ReturnOkApiResponse_When_LicenseQueried()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetLicenseQuery, LicenseSummary>(
                It.IsAny<GetLicenseQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LicenseSummary(1, "LIC-001", "Active", DateTime.UtcNow, DateTime.UtcNow.AddDays(30), "hw-001"));

        var controller = CreateController(commandBus, queryBus, "trace-license-query");

        var result = await controller.GetByKeyAsync("LIC-001", CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-license-query");
    }

    [Test]
    public async Task Should_ReturnNotFound_When_LicenseMissing()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetLicenseQuery, LicenseSummary>(
                It.IsAny<GetLicenseQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((LicenseSummary?)null);

        var controller = CreateController(commandBus, queryBus, "trace-license-missing");

        var result = await controller.GetByKeyAsync("LIC-404", CancellationToken.None);

        result.Should().BeOfType<NotFoundObjectResult>();
    }

    [Test]
    public async Task Should_ReturnOkApiResponse_When_HardwareBaselineQueried()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        queryBus.Setup(x => x.SendAsync<GetServerHardwareBaselineQuery, ServerHardwareBaselineDto>(
                It.IsAny<GetServerHardwareBaselineQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ServerHardwareBaselineDto
            {
                Exists = true,
                Baseline = new ServerHardwareSnapshot
                {
                    Fingerprint = "HW-001",
                    CpuInfo = "CPU",
                    MotherboardSerial = "MB",
                    StorageDeviceSerial = "SSD"
                }
            });

        var controller = CreateController(commandBus, queryBus, "trace-license-baseline");

        var result = await controller.GetServerHardwareBaselineAsync(CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-license-baseline");
    }

    [Test]
    public async Task Should_ReturnOkApiResponse_When_HardwareBaselineRebuilt()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        commandBus.Setup(x => x.SendAsync<RebuildServerHardwareBaselineCommand, ServerHardwareBaselineDto>(
                It.IsAny<RebuildServerHardwareBaselineCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<ServerHardwareBaselineDto>.Success(new ServerHardwareBaselineDto
            {
                Exists = true,
                Baseline = new ServerHardwareSnapshot { Fingerprint = "HW-002" }
            }));

        var controller = CreateController(commandBus, queryBus, "trace-license-rebuild");

        var result = await controller.RebuildServerHardwareBaselineAsync(new RebuildServerHardwareBaselineRequest
        {
            Reason = "hardware replacement",
            ChangedBy = "admin",
            IdempotencyKey = "idp-baseline-1"
        }, CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-license-rebuild");
    }

    [Test]
    public void Should_ReturnOkApiResponse_When_GovernanceQueried()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        var controller = CreateController(commandBus, queryBus, "trace-license-governance");

        var result = controller.GetGovernance();

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-license-governance");
    }

    [Test]
    public void Should_ReturnOkApiResponse_When_TokenInspected()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        var certificateVerifier = new Mock<ILicenseCertificateVerifier>();
        string token = LicenseTokenCodec.Encode(new SignedLicenseEnvelope
        {
            CertificatePayload = "{\"licenseKey\":\"LIC-INSPECT-001\"}",
            CertificateSignature = "U0lHTg=="
        });
        certificateVerifier.Setup(x => x.Verify(It.IsAny<string>(), It.IsAny<string>())).Returns(
            new LicenseCertificateValidationResult(true, null, null, new LicenseCertificateClaims(
                "LIC-INSPECT-001",
                DateTime.UtcNow.AddDays(7),
                "sales",
                "dashboard",
                1,
                100,
                10)));

        var controller = CreateController(commandBus, queryBus, "trace-license-inspect", certificateVerifier: certificateVerifier);

        var result = controller.InspectToken(new InspectLicenseTokenRequest
        {
            LicenseToken = token
        });

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-license-inspect");
    }

    [Test]
    public async Task Should_ReturnOkApiResponse_When_OnlineIssueSucceeded()
    {
        var commandBus = new Mock<ICommandBus>();
        var queryBus = new Mock<IQueryBus>();
        var licenseIssuerClient = new Mock<ILicenseIssuerClient>();
        var hardwareDetector = new Mock<IServerHardwareDetector>();
        hardwareDetector.Setup(x => x.CaptureHardwareStateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new ServerHardwareSnapshot
        {
            Fingerprint = "HW-ONLINE-001"
        });
        licenseIssuerClient.Setup(x => x.IssueAsync(It.IsAny<LicenseIssuerIssueRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync(new LicenseIssuerIssueResult
        {
            Success = true,
            Response = new LicenseIssuerIssueResponse
            {
                LicenseKey = "LIC-ONLINE-001",
                LicenseToken = "token-value",
                CertificatePayload = "payload",
                CertificateSignature = "signature",
                IssuedAtUtc = DateTime.UtcNow
            }
        });
        commandBus.Setup(x => x.SendAsync<ActivateLicenseCommand, LicenseActivationResult>(It.IsAny<ActivateLicenseCommand>(), It.IsAny<CancellationToken>())).ReturnsAsync(
            Result<LicenseActivationResult>.Success(new LicenseActivationResult(1, "LIC-ONLINE-001", "Active", DateTime.UtcNow)));

        var controller = CreateController(commandBus, queryBus, "trace-license-online", licenseIssuerClient, hardwareDetector);

        var result = await controller.IssueOnlineAsync(new IssueOnlineLicenseRequest
        {
            LicenseKey = "LIC-ONLINE-001",
            ExpiresAtUtc = DateTime.UtcNow.AddDays(30),
            BindCurrentHardwareFingerprint = true,
            AutoActivate = true
        }, CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        response.Success.Should().BeTrue();
        response.TraceId.Should().Be("trace-license-online");
    }
}
