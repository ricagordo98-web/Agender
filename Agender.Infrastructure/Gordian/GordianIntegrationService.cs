using Agender.Infrastructure.Data;
using Agender.Infrastructure.Services;
using Agender.Infrastructure.Trader;
using Agender.Shared.Contracts;
using Agender.Shared.Services;
using Microsoft.EntityFrameworkCore;

namespace Agender.Infrastructure.Gordian;

public class GordianIntegrationService(IUserDbContextFactory contextFactory, TimeProvider time) : IGordianIntegrationService
{
    public async Task<GordianIntegrationStatus> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        await using AgenderDbContext context = await contextFactory.CreateAsync(cancellationToken);
        GordianLink? link = await context.GordianLinks.AsNoTracking().FirstOrDefaultAsync(l => l.UserId == context.ActorId, cancellationToken);
        string? projectName = link?.ProjectId is Guid projectId
            ? await context.Projects.Where(p => p.Id == projectId).Select(p => p.Name).FirstOrDefaultAsync(cancellationToken)
            : null;

        return new GordianIntegrationStatus(link is not null, link?.CreatedAt, link?.LastEntryAt, link?.ProjectId, projectName);
    }

    public async Task<GordianKeyCreated> CreateKeyAsync(CancellationToken cancellationToken = default)
    {
        await using AgenderDbContext context = await contextFactory.CreateAsync(cancellationToken);
        GordianLink? link = await context.GordianLinks.FirstOrDefaultAsync(l => l.UserId == context.ActorId, cancellationToken);

        if (link is null)
        {
            link = new GordianLink { UserId = context.ActorId };
            context.GordianLinks.Add(link);
        }

        string key = TraderKey.Generate();
        link.KeyHash = TraderKey.Hash(key);
        link.CreatedAt = time.GetUtcNow().UtcDateTime;
        await context.SaveChangesAsync(cancellationToken);

        return new GordianKeyCreated(key);
    }

    public async Task SetProjectAsync(Guid? projectId, CancellationToken cancellationToken = default)
    {
        await using AgenderDbContext context = await contextFactory.CreateAsync(cancellationToken);
        await OwnershipGuard.EnsureProjectAsync(context, projectId, cancellationToken);
        await context.GordianLinks.Where(l => l.UserId == context.ActorId).ExecuteUpdateAsync(set => set.SetProperty(l => l.ProjectId, projectId), cancellationToken);
    }

    public async Task RevokeKeyAsync(CancellationToken cancellationToken = default)
    {
        await using AgenderDbContext context = await contextFactory.CreateAsync(cancellationToken);
        await context.GordianLinks.Where(l => l.UserId == context.ActorId).ExecuteDeleteAsync(cancellationToken);
    }
}
