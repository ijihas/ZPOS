// Company and branch code rules: "FCL-001" from the company name's initials, branch codes "BR1", "BR2", ...
using System.Text;

namespace PosSaas.Tenancy.Domain;

public static class CompanyCodes
{
    public const string FallbackPrefix = "CO";

    /// <summary>Initials of the first three Latin words, e.g. "Fresh Clean Laundry" → "FCL"; non-Latin names → "CO".</summary>
    public static string PrefixFor(string companyName)
    {
        var words = companyName.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(w => new string(w.Where(char.IsAsciiLetterOrDigit).ToArray()))
            .Where(w => w.Length > 0)
            .ToList();

        var prefix = new StringBuilder();
        foreach (var word in words.Take(3)) prefix.Append(char.ToUpperInvariant(word[0]));
        if (prefix.Length == 1 && words[0].Length > 1) prefix.Append(char.ToUpperInvariant(words[0][1]));

        return prefix.Length == 0 ? FallbackPrefix : prefix.ToString();
    }

    /// <summary>Next code for the prefix given the codes already taken: "FCL-001", "FCL-002", ...</summary>
    public static string Next(string prefix, IEnumerable<string> existingCodes)
    {
        var highest = existingCodes
            .Select(code => code.StartsWith(prefix + "-", StringComparison.Ordinal) && int.TryParse(code[(prefix.Length + 1)..], out var n) ? n : 0)
            .DefaultIfEmpty(0)
            .Max();
        return $"{prefix}-{highest + 1:000}";
    }

    /// <summary>Next branch code "BR{n}" not yet used in the company.</summary>
    public static string NextBranchCode(IEnumerable<string> existingCodes)
    {
        var taken = existingCodes.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var n = 1;
        while (taken.Contains($"BR{n}")) n++;
        return $"BR{n}";
    }
}
