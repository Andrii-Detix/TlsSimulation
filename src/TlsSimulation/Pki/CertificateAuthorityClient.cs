using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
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
        await EnsureSuccessAsync(response, SimulationFailure.CertificateIssuanceFailed, ct);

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
        await EnsureSuccessAsync(response, SimulationFailure.ProtocolViolation, ct);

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

    private static async Task EnsureSuccessAsync(
        HttpResponseMessage response,
        SimulationFailure failure,
        CancellationToken ct)
    {
        if (!response.IsSuccessStatusCode)
        {
            throw new TlsSimulationException(failure, await ReadProblemMessageAsync(response, ct));
        }
    }

    private static async Task<string> ReadProblemMessageAsync(
        HttpResponseMessage response,
        CancellationToken ct)
    {
        var problem = await ReadProblemAsync(response, ct);

        return ReadString(problem, "detail") ?? ReadString(problem, "title") ?? CreateStatusMessage(response);
    }

    private static async Task<JsonObject?> ReadProblemAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<JsonObject>(ct);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? ReadString(JsonObject? problem, string propertyName)
    {
        return problem?[propertyName] is JsonValue value && value.TryGetValue(out string? text) ? text : null;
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
