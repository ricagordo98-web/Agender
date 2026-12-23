using Agender.Shared.Contracts;

namespace Agender.Shared.Services;

public interface IBankService
{
    Task<IReadOnlyList<BankAccountDto>> GetAccountsAsync(CancellationToken cancellationToken = default);

    Task<BankAccountDto> CreateAccountAsync(BankAccountInput input, CancellationToken cancellationToken = default);

    Task<BankAccountDto> UpdateAccountAsync(Guid id, BankAccountInput input, CancellationToken cancellationToken = default);

    Task DeleteAccountAsync(Guid id, CancellationToken cancellationToken = default);

    Task ReorderAccountsAsync(IReadOnlyList<Guid> accountIds, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> GetBankNamesAsync(CancellationToken cancellationToken = default);

    Task<BankCardDto> CreateCardAsync(Guid accountId, BankCardInput input, CancellationToken cancellationToken = default);

    Task<BankCardDto> UpdateCardAsync(Guid id, BankCardInput input, CancellationToken cancellationToken = default);

    Task DeleteCardAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BalanceSnapshotDto>> GetSnapshotsAsync(Guid? accountId = null, CancellationToken cancellationToken = default);

    Task<BalanceSnapshotDto> RecordSnapshotAsync(Guid accountId, BalanceSnapshotInput input, CancellationToken cancellationToken = default);

    Task<BalanceSnapshotDto> UpdateSnapshotAsync(Guid id, BalanceSnapshotInput input, CancellationToken cancellationToken = default);

    Task DeleteSnapshotAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<IncomeEntryDto>> GetLinkedEntriesAsync(Guid? accountId = null, CancellationToken cancellationToken = default);
}
