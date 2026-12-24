using System.Net;
using System.Net.Http.Json;
using Agender.Shared.Contracts;
using FluentAssertions;

namespace Agender.Tests.Api;

public sealed class GordianApiTests(AgenderApiFactory factory) : IClassFixture<AgenderApiFactory>
{
    private const string EntriesPath = "/api/integrations/gordian/entries";

    private static DateTimeOffset Local(int day, int hour, int minute) => new(new DateTime(2026, 12, day, hour, minute, 0, DateTimeKind.Local));

    private async Task<HttpClient> KeyClientAsync(HttpClient owner)
    {
        HttpResponseMessage response = await owner.PostAsync("/api/gordian/integration/key", null);
        HttpClient client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Gordian-Key", (await response.Content.ReadFromJsonAsync<GordianKeyCreated>())!.Key);
        return client;
    }

    private static async Task<IReadOnlyList<TimeEntryDto>> EntriesAsync(HttpClient owner) =>
        (await owner.GetFromJsonAsync<IReadOnlyList<TimeEntryDto>>("/api/entries?from=2026-12-01&to=2026-12-31"))!;

    [Fact]
    public async Task CreateEntry_WithWrongKey_ReturnsUnauthorized()
    {
        using HttpClient client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Gordian-Key", "agt_wrong");

        (await client.PostAsJsonAsync(EntriesPath, new GordianEntryRequest("t", "GPP", Local(1, 9, 0), Local(1, 10, 0)))).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData(1, 9, 0, 1, 11, 15, 540, 675)]
    [InlineData(1, 9, 0, 1, 9, 5, 540, 570)]
    [InlineData(1, 23, 50, 1, 23, 55, 1410, 1440)]
    [InlineData(1, 9, 0, 4, 15, 0, 870, 900)]
    [InlineData(1, 9, 0, 4, 0, 10, 0, 30)]
    public async Task CreateEntry_StartAndEnd_FollowTheMinimumAndTheDayRule(int startDay, int startHour, int startMinute, int endDay, int endHour, int endMinute, int expectedStart, int expectedEnd)
    {
        using HttpClient owner = await factory.CreateAuthenticatedClientAsync($"gordian-{Guid.NewGuid():N}@example.com");
        using HttpClient ingest = await KeyClientAsync(owner);

        (await ingest.PostAsJsonAsync(EntriesPath, new GordianEntryRequest("t", "GPP - Tema", Local(startDay, startHour, startMinute), Local(endDay, endHour, endMinute)))).EnsureSuccessStatusCode();

        (await EntriesAsync(owner)).Should().ContainSingle().Which.Should().Match<TimeEntryDto>(e =>
            e.Date == new DateOnly(2026, 12, endDay) && e.StartMinute == expectedStart && e.EndMinute == expectedEnd && e.IsCompleted && e.Description == "GPP - Tema");
    }

    [Fact]
    public async Task CreateEntry_SentTwice_CreatesOneThatCanBeAdjustedWhileCompleted()
    {
        using HttpClient owner = await factory.CreateAuthenticatedClientAsync("gordian-twice@example.com");
        using HttpClient ingest = await KeyClientAsync(owner);
        GordianEntryRequest request = new("thread:1", "GPP", Local(1, 9, 0), Local(1, 10, 0));

        await ingest.PostAsJsonAsync(EntriesPath, request);
        (await (await ingest.PostAsJsonAsync(EntriesPath, request)).Content.ReadFromJsonAsync<GordianEntryResult>())!.Created.Should().BeFalse();

        TimeEntryDto entry = (await EntriesAsync(owner)).Should().ContainSingle().Subject;
        (await owner.PutAsJsonAsync($"/api/entries/{entry.Id}", entry with { EndMinute = 660 })).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await EntriesAsync(owner)).Should().ContainSingle().Which.EndMinute.Should().Be(660);
    }
}
