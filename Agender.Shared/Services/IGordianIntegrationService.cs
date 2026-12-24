using Agender.Shared.Contracts;

namespace Agender.Shared.Services;

public interface IGordianIntegrationService
{
    Task<GordianIntegrationStatus> GetStatusAsync(CancellationToken cancellationToken = default);

    Task<GordianKeyCreated> CreateKeyAsync(CancellationToken cancellationToken = default);

    Task SetProjectAsync(Guid? projectId, CancellationToken cancellationToken = default);

    Task RevokeKeyAsync(CancellationToken cancellationToken = default);
}
