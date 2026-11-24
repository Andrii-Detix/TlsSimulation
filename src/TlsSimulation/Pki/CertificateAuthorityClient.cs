using System.Net.Http.Json;
using System.Text.Json;
using TlsSimulation.CertificateAuthority.Contracts;
using TlsSimulation.Setup;

namespace TlsSimulation.Pki;

public sealed class CertificateAuthorityClient(HttpClient httpClient)
{
    private const string IssuePath = "certificates";
    private const string ValidatePath = "certificates/validate";

    private readonly HttpClient _httpClient = httpClient;

    public async Task<string> IssueCertificateAsync(string nodeId, string csrPem, CancellationToken ct)
    {
        using var response = await PostAsync(IssuePath, new IssueCertificateRequest(nodeId, csrPem), ct);

        if (!response.IsSuccessStatusCode)
        {
            throw new TlsSimulationException(
                SimulationFailure.CertificateIssuanceFailed,
                await ReadProblemMessageAsync(response, ct));
        }

        var body = await ReadBodyAsync<IssueCertificateResponse>(response, ct);

        return body.CertificatePem;
    }

    public async Task<ValidateCertificateResponse> ValidateAsync(
        string certificatePem,
        string expectedNodeId,
        CancellationToken ct)
    {
        var request = new ValidateCertificateRequest(certificatePem, expectedNodeId);
        using var response = await PostAsync(ValidatePath, request, ct);

        return await ReadBodyAsync<ValidateCertificateResponse>(response, ct);
    }

    private async Task<HttpResponseMessage> PostAsync<TRequest>(
        string path,
        TRequest request,
        CancellationToken ct)
    {
        try
        {
            return await _httpClient.PostAsJsonAsync(path, request, ct);
        }
        catch (HttpRequestException)
        {
            throw CreateUnavailableException();
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw CreateUnavailableException();
        }
    }

    private async Task<TBody> ReadBodyAsync<TBody>(HttpResponseMessage response, CancellationToken ct)
        where TBody : class
    {
        TBody? body;

        try
        {
            body = await response.Content.ReadFromJsonAsync<TBody>(ct);
        }
        catch (JsonException)
        {
            throw CreateProtocolViolationException();
        }

        return body ?? throw CreateProtocolViolationException();
    }

    private static async Task<string> ReadProblemMessageAsync(
        HttpResponseMessage response,
        CancellationToken ct)
    {
        try
        {
            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

            return ReadProblemText(document.RootElement) ?? CreateStatusMessage(response);
        }
        catch (JsonException)
        {
            return CreateStatusMessage(response);
        }
    }

    private static string? ReadProblemText(JsonElement problem)
    {
        if (problem.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        return ReadString(problem, "detail") ?? ReadString(problem, "title");
    }

    private static string? ReadString(JsonElement problem, string propertyName)
    {
        return problem.TryGetProperty(propertyName, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
    }

    private static string CreateStatusMessage(HttpResponseMessage response)
    {
        return $"Certificate authority answered with status {(int)response.StatusCode}";
    }

    private TlsSimulationException CreateUnavailableException()
    {
        return new TlsSimulationException(
            SimulationFailure.CertificateAuthorityUnavailable,
            $"Certificate authority unavailable at {_httpClient.BaseAddress}");
    }

    private TlsSimulationException CreateProtocolViolationException()
    {
        return new TlsSimulationException(
            SimulationFailure.ProtocolViolation,
            $"Certificate authority at {_httpClient.BaseAddress} sent an unreadable response");
    }
}
