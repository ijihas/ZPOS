// A customer of the company (spec 5.4), shared by every module. The phone is the search key and is unique per company.
using PosSaas.SharedKernel;

namespace PosSaas.Customers.Domain;

public enum CustomerType
{
    Retail,
    Wholesale,
    Vip,
}

public sealed class Customer : BaseEntity
{
    /// <summary>CUS-000001…: given on creation when none is entered; unique per company.</summary>
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;
    public string? NameAr { get; set; }

    /// <summary>Normalized (see <see cref="CustomerPhones"/>); unique among the company's live customers.</summary>
    public string Phone { get; set; } = string.Empty;

    public string? AlternatePhone { get; set; }
    public string? WhatsApp { get; set; }
    public string? Email { get; set; }
    public CustomerType Type { get; set; } = CustomerType.Retail;
    public string? Country { get; set; }

    /// <summary>Customer GSTIN (India, B2B) or TRN (GCC).</summary>
    public string? TaxNumber { get; set; }

    /// <summary>India: GST state code for the place of supply (from the GSTIN when one is given). Null = walk-in / same state.</summary>
    public string? StateCode { get; set; }

    public string? Notes { get; set; }
    public List<string> Tags { get; set; } = [];

    /// <summary>"en" or "ar": the language for messages and receipts sent to the customer.</summary>
    public string? PreferredLanguage { get; set; }

    /// <summary>Optional limit for buying on credit (khata); null means no limit.</summary>
    public decimal? CreditLimit { get; set; }

    /// <summary>Days the customer has to pay an invoice on credit (0 = due on receipt).</summary>
    public int PaymentTermsDays { get; set; }

    /// <summary>What the customer owed when added; part of <see cref="Balance"/>.</summary>
    public decimal OpeningBalance { get; set; }

    public int LoyaltyPoints { get; set; }

    /// <summary>Inactive customers stay on old documents but are not offered for new sales.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// What the customer owes (positive) or has in advance (negative). Maintained by ledger postings, which arrive with
    /// Accounts (Phase 5) through <see cref="Application.ICustomerLedger"/>; never edited directly.
    /// </summary>
    public decimal Balance { get; set; }

    public List<CustomerAddress> Addresses { get; set; } = [];
}

public sealed class CustomerAddress : BaseEntity
{
    public Guid CustomerId { get; set; }

    /// <summary>e.g. "Home", "Office".</summary>
    public string? Label { get; set; }

    public string Line { get; set; } = string.Empty;
    public string? City { get; set; }
    public string? PostalCode { get; set; }
    public bool IsDefault { get; set; }
}

/// <summary>
/// Phone normalization for matching and uniqueness: separators removed; an international number keeps its "+",
/// a local one loses a single trunk "0" ("050 123 4567" and "50 1234567" are the same customer).
/// </summary>
public static class CustomerPhones
{
    public const int MinDigits = 6;
    public const int MaxDigits = 15;

    public static string? Normalize(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var value = raw.Trim();
        var international = value.StartsWith('+');
        if (international) value = value[1..];
        if (value.Any(c => !char.IsAsciiDigit(c) && c is not (' ' or '-' or '.' or '(' or ')'))) return null;

        var digits = new string(value.Where(char.IsAsciiDigit).ToArray());
        if (!international && digits.StartsWith('0')) digits = digits[1..];
        if (digits.Length is < MinDigits or > MaxDigits) return null;
        return international ? "+" + digits : digits;
    }

    /// <summary>The digits of a search term, when it looks like (part of) a phone number.</summary>
    public static string? SearchDigits(string term)
    {
        var digits = new string(term.Where(char.IsAsciiDigit).ToArray());
        return digits.Length >= 3 && term.All(c => char.IsAsciiDigit(c) || c is ' ' or '-' or '+' or '(' or ')') ? digits.TrimStart('0') : null;
    }
}
