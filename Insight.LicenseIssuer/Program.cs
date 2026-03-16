using Insight.LicenseIssuer.Options;
using Insight.LicenseIssuer.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.Configure<IssuerSecurityOptions>(builder.Configuration.GetSection(IssuerSecurityOptions.SectionName));
builder.Services.Configure<IssuerStorageOptions>(builder.Configuration.GetSection(IssuerStorageOptions.SectionName));
builder.Services.AddSingleton<IssuedLicenseRegistry>();
builder.Services.AddSingleton<LicenseIssuanceService>();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();
app.MapControllers();

app.Run();