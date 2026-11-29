using TlsSimulation.CertificateAuthority.Contracts;

namespace TlsSimulation.CertificateAuthority.Issuance;

public static class IssueCertificateEndpoint
{
    public static IEndpointRouteBuilder MapIssueCertificateEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPost("/certificates", (IssueCertificateRequest request, LeafCertificateIssuer issuer) =>
            IsMissingRequiredField(request)
                ? BadRequest("The fields nodeId and csrPem are required.")
                : IssueCertificate(request, issuer));
        return app;
    }

    private static bool IsMissingRequiredField(IssueCertificateRequest request)
    {
        return string.IsNullOrWhiteSpace(request.NodeId) || string.IsNullOrWhiteSpace(request.CsrPem);
    }

    private static IResult IssueCertificate(IssueCertificateRequest request, LeafCertificateIssuer issuer)
    {
        try
        {
            using var certificate = issuer.Issue(request.NodeId, request.CsrPem);
            return Results.Ok(new IssueCertificateResponse(certificate.ExportCertificatePem()));
        }
        catch (InvalidCertificateRequestException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    private static IResult BadRequest(string detail)
    {
        return Results.Problem(detail: detail, statusCode: StatusCodes.Status400BadRequest);
    }
}
