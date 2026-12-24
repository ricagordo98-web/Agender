using Agender.Auth;
using Agender.Shared.Contracts;
using Agender.Shared.Services;

namespace Agender.Api;

public sealed class ApiGordianIntegrationService(IHttpClientFactory httpClientFactory, AuthSession session)
    : ApiClientBase(httpClientFactory, session), IGordianIntegrationService
{
    public Task<GordianIntegrationStatus> GetStatusAsync(CancellationToken cancellationToken = default) =>
        GetAsync<GordianIntegrationStatus>("/api/gordian/integration", cancellationToken);

    public Task<GordianKeyCreated> CreateKeyAsync(CancellationToken cancellationToken = default) =>
        SendAsync<GordianKeyCreated>(HttpMethod.Post, "/api/gordian/integration/key", null, cancellationToken);

    public Task SetProjectAsync(Guid? projectId, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Put, "/api/gordian/integration/project", new GordianProjectRequest(projectId), cancellationToken);

    public Task RevokeKeyAsync(CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Delete, "/api/gordian/integration/key", null, cancellationToken);
}
