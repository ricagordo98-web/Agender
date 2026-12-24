namespace Agender.Infrastructure.Gordian;

public class GordianLink
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string UserId { get; set; } = string.Empty;

    public string KeyHash { get; set; } = string.Empty;

    public Guid? ProjectId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? LastEntryAt { get; set; }
}
