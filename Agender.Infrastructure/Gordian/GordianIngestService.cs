using Agender.Infrastructure.Data;
using Agender.Shared.Contracts;
using Agender.Shared.Domain;
using Agender.Shared.Services;
using Microsoft.EntityFrameworkCore;

namespace Agender.Infrastructure.Gordian;

public interface IGordianIngestService
{
    Task<GordianEntryResult> CreateAsync(GordianEntryRequest request, CancellationToken cancellationToken = default);
}

public class GordianIngestService(IUserDbContextFactory contextFactory, ITimeEntryService entries, TimeProvider time) : IGordianIngestService
{
    public const int MinimumMinutes = 30;

    public async Task<GordianEntryResult> CreateAsync(GordianEntryRequest request, CancellationToken cancellationToken = default)
    {
        await using AgenderDbContext context = await contextFactory.CreateAsync(cancellationToken);
        Guid? existing = await context.TimeEntries.Where(e => e.GordianKey == request.Key).Select(e => (Guid?)e.Id).FirstOrDefaultAsync(cancellationToken);

        if (existing is Guid existingId)
        {
            return new GordianEntryResult(existingId, false);
        }

        Guid? projectId = await context.GordianLinks.Where(l => l.UserId == context.ActorId).Select(l => l.ProjectId).FirstOrDefaultAsync(cancellationToken);
        Project? project = await context.Projects.AsNoTracking().FirstOrDefaultAsync(p => p.Id == projectId, cancellationToken);
        (DateOnly date, TimeSlot slot) = Schedule(request.StartedAt, request.EndedAt, time.LocalTimeZone);

        TimeEntry entry = await entries.CreateAsync(new TimeEntry
        {
            Date = date,
            StartMinute = slot.StartMinute,
            EndMinute = slot.EndMinute,
            Description = request.Title,
            Color = project?.Color ?? EntryColor.Indigo,
            CustomColor = project?.CustomColor,
            ProjectId = project?.Id,
            IsCompleted = true,
            GordianKey = request.Key
        }, cancellationToken);

        DateTime now = time.GetUtcNow().UtcDateTime;
        await context.GordianLinks.Where(l => l.UserId == context.ActorId).ExecuteUpdateAsync(set => set.SetProperty(l => l.LastEntryAt, now), cancellationToken);

        return new GordianEntryResult(entry.Id, true);
    }

    // Work that spans several days was mostly waiting, so it only gets the minimum, on the last day.
    private static (DateOnly Date, TimeSlot Slot) Schedule(DateTimeOffset startedAt, DateTimeOffset endedAt, TimeZoneInfo zone)
    {
        DateTime end = TimeZoneInfo.ConvertTime(endedAt, zone).DateTime;
        DateTime start = TimeZoneInfo.ConvertTime(startedAt < endedAt ? startedAt : endedAt, zone).DateTime;
        int endMinute = end.Hour * 60 + end.Minute;

        int startMinute = start.Date == end.Date
            ? start.Hour * 60 + start.Minute
            : Math.Max(0, endMinute - MinimumMinutes);
        endMinute = Math.Min(TimeSlot.MinutesPerDay, Math.Max(endMinute, startMinute + MinimumMinutes));

        return (DateOnly.FromDateTime(end), new TimeSlot(Math.Min(startMinute, endMinute - MinimumMinutes), endMinute));
    }
}
