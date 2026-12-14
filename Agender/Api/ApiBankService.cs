using Agender.Auth;
using Agender.Shared.Contracts;
using Agender.Shared.Services;

namespace Agender.Api;

public sealed class ApiBankService(IHttpClientFactory httpClientFactory, AuthSession session)
    : ApiClientBase(httpClientFactory, session), IBankService
{
    public async Task<IReadOnlyList<BankAccountDto>> GetAccountsAsync(CancellationToken cancellationToken = default) =>
        await GetAsync<BankAccountDto[]>("/api/banks/accounts", cancellationToken);

    public Task<BankAccountDto> CreateAccountAsync(BankAccountInput input, CancellationToken cancellationToken = default) =>
        SendAsync<BankAccountDto>(HttpMethod.Post, "/api/banks/accounts", input, cancellationToken);

    public Task<BankAccountDto> UpdateAccountAsync(Guid id, BankAccountInput input, CancellationToken cancellationToken = default) =>
        SendAsync<BankAccountDto>(HttpMethod.Put, $"/api/banks/accounts/{id}", input, cancellationToken);

    public Task DeleteAccountAsync(Guid id, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Delete, $"/api/banks/accounts/{id}", null, cancellationToken);

    public Task ReorderAccountsAsync(IReadOnlyList<Guid> accountIds, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Put, "/api/banks/accounts/order", new BankAccountOrderInput(accountIds), cancellationToken);

    public async Task<IReadOnlyList<string>> GetBankNamesAsync(CancellationToken cancellationToken = default) =>
        await GetAsync<string[]>("/api/banks/accounts/names", cancellationToken);

    public Task<BankCardDto> CreateCardAsync(Guid accountId, BankCardInput input, CancellationToken cancellationToken = default) =>
        SendAsync<BankCardDto>(HttpMethod.Post, $"/api/banks/accounts/{accountId}/cards", input, cancellationToken);

    public Task<BankCardDto> UpdateCardAsync(Guid id, BankCardInput input, CancellationToken cancellationToken = default) =>
        SendAsync<BankCardDto>(HttpMethod.Put, $"/api/banks/cards/{id}", input, cancellationToken);

    public Task DeleteCardAsync(Guid id, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Delete, $"/api/banks/cards/{id}", null, cancellationToken);

    public async Task<IReadOnlyList<BalanceSnapshotDto>> GetSnapshotsAsync(Guid? accountId = null, CancellationToken cancellationToken = default) =>
        await GetAsync<BalanceSnapshotDto[]>(accountId is { } id ? $"/api/banks/snapshots?accountId={id}" : "/api/banks/snapshots", cancellationToken);

    public Task<BalanceSnapshotDto> RecordSnapshotAsync(Guid accountId, BalanceSnapshotInput input, CancellationToken cancellationToken = default) =>
        SendAsync<BalanceSnapshotDto>(HttpMethod.Post, $"/api/banks/accounts/{accountId}/snapshots", input, cancellationToken);

    public Task<BalanceSnapshotDto> UpdateSnapshotAsync(Guid id, BalanceSnapshotInput input, CancellationToken cancellationToken = default) =>
        SendAsync<BalanceSnapshotDto>(HttpMethod.Put, $"/api/banks/snapshots/{id}", input, cancellationToken);

    public Task DeleteSnapshotAsync(Guid id, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Delete, $"/api/banks/snapshots/{id}", null, cancellationToken);

    public async Task<IReadOnlyList<IncomeEntryDto>> GetLinkedEntriesAsync(Guid? accountId = null, CancellationToken cancellationToken = default) =>
        await GetAsync<IncomeEntryDto[]>(accountId is { } id ? $"/api/banks/accounts/{id}/income" : "/api/banks/income", cancellationToken);
}
