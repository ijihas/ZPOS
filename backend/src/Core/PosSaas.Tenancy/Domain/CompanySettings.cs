// Company-wide settings that are not part of the profile (spec 5.1–5.3, 5.5): tax, receipts, financial year,
// document numbering and payment methods. One CompanySettings row per company, created with the company.
using PosSaas.SharedKernel;

namespace PosSaas.Tenancy.Domain;

public sealed class CompanySettings : BaseEntity
{
    // --- Tax (spec 5.2) ---

    /// <summary>Prices are entered tax-inclusive (true) or exclusive (false).</summary>
    public bool PricesIncludeTax { get; set; } = true;

    /// <summary>Rate for items and services that do not set one: a GST slab in India, the VAT rate in the GCC.</summary>
    public decimal DefaultTaxRate { get; set; }

    // --- Receipts (spec 5.8) ---

    public string? ReceiptHeader { get; set; }
    public string? ReceiptFooter { get; set; }
    public bool ReceiptShowLogo { get; set; } = true;

    /// <summary>Print the per-rate tax summary (CGST/SGST/IGST or VAT) under the totals.</summary>
    public bool ReceiptShowTaxBreakdown { get; set; } = true;

    /// <summary>English and Arabic on the receipt (default on for Arabic companies).</summary>
    public bool ReceiptBilingual { get; set; }

    // --- Numbering (spec 5.3) ---

    /// <summary>Month the financial year starts: 4 (April) in India, 1 (January) in the GCC.</summary>
    public int FinancialYearStartMonth { get; set; } = 1;
}

/// <summary>How one document type is numbered; created when the company first changes the defaults.</summary>
public sealed class NumberingRule : BaseEntity
{
    public string DocumentType { get; set; } = string.Empty;

    /// <summary>1–10 letters or digits, e.g. "LD".</summary>
    public string Prefix { get; set; } = string.Empty;

    /// <summary>Digits in the running number (4–8), zero-padded.</summary>
    public int Padding { get; set; } = NumberFormat.DefaultPadding;

    public bool IncludeBranchCode { get; set; } = true;
    public bool IncludeFinancialYear { get; set; } = true;
}

/// <summary>
/// The last number issued per branch, document type and financial year. Incremented with one atomic
/// INSERT … ON CONFLICT DO UPDATE … RETURNING, so concurrent sales never share a number.
/// </summary>
public sealed class DocumentSequence : BaseEntity
{
    public Guid BranchId { get; set; }
    public string DocumentType { get; set; } = string.Empty;

    /// <summary>"2627" (April–March) or "2026" (calendar year).</summary>
    public string FinancialYear { get; set; } = string.Empty;

    public long LastNumber { get; set; }
}

/// <summary>Spec 5.5: the kinds of payment a company records (no gateway in the MVP).</summary>
public enum PaymentMethodKind
{
    Cash,
    Card,
    Upi,
    BankTransfer,
    Wallet,
    Credit,
    Other,
}

public sealed class PaymentMethod : BaseEntity
{
    public PaymentMethodKind Kind { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    /// <summary>Ask for a card/UPI/transfer reference number when taking this payment.</summary>
    public bool AsksForReference { get; set; }

    public int SortOrder { get; set; }
}
