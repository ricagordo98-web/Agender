using System.Net;
using System.Net.Http.Json;
using Agender.Shared.Contracts;
using Agender.Shared.Domain;
using FluentAssertions;

namespace Agender.Tests.Api;

public sealed class BankApiTests(AgenderApiFactory factory) : IClassFixture<AgenderApiFactory>
{
    private static BankAccountInput Input(string name = "Ordenado") =>
        new(name, "CGD", BankAccountType.Checking, IncomeCurrency.Eur, "🏦", EntryColor.Indigo, null, null, null, string.Empty, false);

    [Fact]
    public async Task Banks_AccountCardAndBalance_OnlyTheOwnerCanReadThem()
    {
        using HttpClient owner = await factory.CreateAuthenticatedClientAsync("banks-owner@example.com");
        using HttpClient stranger = await factory.CreateAuthenticatedClientAsync("banks-stranger@example.com");

        HttpResponseMessage created = await owner.PostAsJsonAsync("/api/banks/accounts", Input());
        created.StatusCode.Should().Be(HttpStatusCode.OK);
        BankAccountDto account = (await created.Content.ReadFromJsonAsync<BankAccountDto>())!;

        (await owner.PostAsJsonAsync($"/api/banks/accounts/{account.Id}/cards", new BankCardInput("Débito", "1234", 5, 2028, string.Empty))).EnsureSuccessStatusCode();
        (await owner.PostAsJsonAsync($"/api/banks/accounts/{account.Id}/snapshots", new BalanceSnapshotInput(new DateOnly(2026, 12, 14), 1200, string.Empty))).EnsureSuccessStatusCode();

        (await owner.GetFromJsonAsync<IReadOnlyList<BankAccountDto>>("/api/banks/accounts"))!.Single().Cards.Should().ContainSingle();
        (await owner.GetFromJsonAsync<IReadOnlyList<BalanceSnapshotDto>>($"/api/banks/snapshots?accountId={account.Id}"))!.Single().Amount.Should().Be(1200);
        (await stranger.GetFromJsonAsync<IReadOnlyList<BankAccountDto>>("/api/banks/accounts"))!.Should().BeEmpty();
        (await stranger.GetFromJsonAsync<IReadOnlyList<BalanceSnapshotDto>>("/api/banks/snapshots"))!.Should().BeEmpty();
    }

    [Fact]
    public async Task Banks_FullCardNumber_ReturnsBadRequest()
    {
        using HttpClient client = await factory.CreateAuthenticatedClientAsync("banks-card@example.com");
        BankAccountDto account = (await (await client.PostAsJsonAsync("/api/banks/accounts", Input())).Content.ReadFromJsonAsync<BankAccountDto>())!;

        HttpResponseMessage response = await client.PostAsJsonAsync($"/api/banks/accounts/{account.Id}/cards", new BankCardInput("Débito", "4111111111111111", null, null, string.Empty));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Banks_EarnedIncomeLinkedToAccount_IsListedAndRemembered()
    {
        using HttpClient client = await factory.CreateAuthenticatedClientAsync("banks-income@example.com");
        BankAccountDto account = (await (await client.PostAsJsonAsync("/api/banks/accounts", Input("PayPal"))).Content.ReadFromJsonAsync<BankAccountDto>())!;
        IncomeSourceDto source = (await (await client.PostAsJsonAsync("/api/income/sources", new IncomeSourceInput("Surveys", "📝", EntryColor.Teal, false))).Content.ReadFromJsonAsync<IncomeSourceDto>())!;

        (await client.PostAsJsonAsync("/api/income/entries", new IncomeEntryInput(source.Id, new DateOnly(2026, 12, 2), 5, "Prolific", string.Empty, AccountId: account.Id))).EnsureSuccessStatusCode();

        (await client.GetFromJsonAsync<IReadOnlyList<IncomeEntryDto>>($"/api/banks/accounts/{account.Id}/income"))!.Should().ContainSingle();
        (await client.GetFromJsonAsync<LastAccountDto>($"/api/income/sources/{source.Id}/last-account"))!.AccountId.Should().Be(account.Id);
    }

    [Fact]
    public async Task Banks_DeleteUnknownAccount_ReturnsNotFound()
    {
        using HttpClient client = await factory.CreateAuthenticatedClientAsync("banks-missing@example.com");

        (await client.DeleteAsync($"/api/banks/accounts/{Guid.NewGuid()}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
