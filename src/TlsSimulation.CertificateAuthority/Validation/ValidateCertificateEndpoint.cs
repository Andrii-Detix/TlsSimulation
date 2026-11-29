using TlsSimulation.CertificateAuthority.Contracts;

namespace TlsSimulation.CertificateAuthority.Validation;

public static class ValidateCertificateEndpoint
{
    public static IEndpointRouteBuilder MapValidateCertificateEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPost("/certificates/validate", (ValidateCertificateRequest request, CertificateValidator validator) =>
            IsMissingRequiredField(request)
                ? BadRequest("The fields certificatePem and expectedNodeId are required.")
                : Results.Ok(validator.Validate(request.CertificatePem, request.ExpectedNodeId)));
        return app;
    }

    private static bool IsMissingRequiredField(ValidateCertificateRequest request)
    {
        return string.IsNullOrWhiteSpace(request.CertificatePem)
            || string.IsNullOrWhiteSpace(request.ExpectedNodeId);
    }

    private static IResult BadRequest(string detail)
    {
        return Results.Problem(detail: detail, statusCode: StatusCodes.Status400BadRequest);
    }
}
