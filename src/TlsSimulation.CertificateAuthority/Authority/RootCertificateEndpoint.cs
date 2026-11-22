namespace TlsSimulation.CertificateAuthority.Authority;

public static class RootCertificateEndpoint
{
    public static IEndpointRouteBuilder MapRootCertificateEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapGet("/root-certificate", (RootCertificateAuthority authority) =>
            Results.Text(authority.CertificatePem, "text/plain"));
        return app;
    }
}
