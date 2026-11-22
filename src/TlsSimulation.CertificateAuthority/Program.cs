using Microsoft.Extensions.DependencyInjection.Extensions;
using TlsSimulation.CertificateAuthority;
using TlsSimulation.CertificateAuthority.Authority;
using TlsSimulation.CertificateAuthority.Issuance;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddOptions<CertificateAuthorityOptions>()
    .Bind(builder.Configuration.GetSection(CertificateAuthorityOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.TryAddSingleton(TimeProvider.System);
builder.Services.AddSingleton<RootCertificateAuthority>();
builder.Services.AddSingleton<LeafCertificateIssuer>();
builder.Services.AddProblemDetails();

var app = builder.Build();

app.Services.GetRequiredService<RootCertificateAuthority>();
app.MapRootCertificateEndpoint();
app.MapIssueCertificateEndpoint();
app.Run();

public partial class Program;
