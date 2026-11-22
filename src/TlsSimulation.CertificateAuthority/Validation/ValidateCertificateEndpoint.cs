using TlsSimulation.CertificateAuthority.Contracts;

namespace TlsSimulation.CertificateAuthority.Validation;

public static class ValidateCertificateEndpoint
{
    public static IEndpointRouteBuilder MapValidateCertificateEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPost("/certificates/validate", (ValidateCertificateRequest request, CertificateValidator validator) =>
            string.IsNullOrWhiteSpace(request.CertificatePem) || string.IsNullOrWhiteSpace(request.ExpectedNodeId)
                ? Results.Problem(detail: "The fields certificatePem and expectedNodeId are required.", statusCode: StatusCodes.Status400BadRequest)
                : Results.Ok(validator.Validate(request.CertificatePem, request.ExpectedNodeId)));
        return app;
    }
}
