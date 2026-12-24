namespace Agender.Shared.Contracts;

public record GordianEntryRequest(string Key, string Title, DateTimeOffset StartedAt, DateTimeOffset EndedAt);

public record GordianEntryResult(Guid EntryId, bool Created);

public record GordianIntegrationStatus(bool HasKey, DateTime? KeyCreatedAt, DateTime? LastEntryAt, Guid? ProjectId, string? ProjectName);

public record GordianKeyCreated(string Key);

public record GordianProjectRequest(Guid? ProjectId);
