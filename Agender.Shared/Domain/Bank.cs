using System.Text.Json.Serialization;

namespace Agender.Shared.Domain;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum BankAccountType
{
    Checking,
    Savings,
    CreditCard,
    MealCard,
    Prepaid,
    Brokerage,
    Cash,
    Other
}

public static class BankAccountTypes
{
    public static string Name(BankAccountType type) => type switch
    {
        BankAccountType.Checking => "Conta à ordem",
        BankAccountType.Savings => "Poupança",
        BankAccountType.CreditCard => "Cartão de crédito",
        BankAccountType.MealCard => "Cartão refeição",
        BankAccountType.Prepaid => "Pré-pago",
        BankAccountType.Brokerage => "Corretora",
        BankAccountType.Cash => "Dinheiro",
        _ => "Outra"
    };

    public static string DefaultEmoji(BankAccountType type) => type switch
    {
        BankAccountType.Checking => "🏦",
        BankAccountType.Savings => "🐷",
        BankAccountType.CreditCard => "💳",
        BankAccountType.MealCard => "🍽️",
        BankAccountType.Prepaid => "📱",
        BankAccountType.Brokerage => "📈",
        BankAccountType.Cash => "💶",
        _ => "💰"
    };

    public static bool IsCredit(BankAccountType type) => type == BankAccountType.CreditCard;
}

public class BankAccount
{
    public const int NameMaxLength = 80;
    public const int BankMaxLength = 60;
    public const int EmojiMaxLength = 16;
    public const int IbanMaxLength = 34;
    public const int NoteMaxLength = 500;
    public const decimal MaxAmount = 100_000_000m;

    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name { get; set; } = string.Empty;

    public string Bank { get; set; } = string.Empty;

    public BankAccountType Type { get; set; } = BankAccountType.Checking;

    public IncomeCurrency Currency { get; set; } = IncomeCurrency.Eur;

    public string Emoji { get; set; } = string.Empty;

    public EntryColor Color { get; set; } = EntryColor.Indigo;

    public string? CustomColor { get; set; }

    public string? Iban { get; set; }

    public decimal? CreditLimit { get; set; }

    public string Note { get; set; } = string.Empty;

    public bool IsArchived { get; set; }

    public int SortOrder { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class BankCard
{
    public const int LabelMaxLength = 60;
    public const int NoteMaxLength = 300;

    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid AccountId { get; set; }

    public string Label { get; set; } = string.Empty;

    public string Last4 { get; set; } = string.Empty;

    public int? ExpiryMonth { get; set; }

    public int? ExpiryYear { get; set; }

    public string Note { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class BalanceSnapshot
{
    public const int NoteMaxLength = 300;

    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid AccountId { get; set; }

    public DateOnly Date { get; set; }

    public decimal Amount { get; set; }

    public string Note { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
