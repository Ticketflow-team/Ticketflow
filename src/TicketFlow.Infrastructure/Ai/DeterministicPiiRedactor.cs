namespace TicketFlow.Infrastructure.Ai;

using System.Numerics;
using System.Text.RegularExpressions;
using TicketFlow.Application.Ai;

/// <summary>
/// Stage 2 deterministic PII and secret redactor (DEV-23 / T27 / OWASP LLM02).
/// Always runs as a guaranteed safety net after Presidio (and standalone in local/CI environments).
/// Uses ReDoS-protected compiled regexes (200 ms timeout) plus Luhn (PAN) and Mod-97 (IBAN) checksums.
/// </summary>
public sealed partial class DeterministicPiiRedactor : IPiiRedactor
{
    public Task<PiiRedactionResult> RedactAsync(
        string text,
        PiiRedactionContext context,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        ct.ThrowIfCancellationRequested();

        if (string.IsNullOrEmpty(text))
        {
            return Task.FromResult(new PiiRedactionResult(true, text ?? string.Empty, 0, Array.Empty<string>()));
        }

        try
        {
            var categories = new HashSet<string>(StringComparer.Ordinal);
            var count = 0;
            var current = text;

            // Order matters: scrub highest-risk secrets & cards BEFORE phone/IP patterns so
            // partial overlaps cannot leave fragments of credentials or PANs behind.
            current = ReplaceAll(current, JwtRegex(), "SECRET", context, deterministicOnly: true, categories, ref count);
            current = ReplaceAll(current, GoogleCredentialRegex(), "SECRET", context, deterministicOnly: true, categories, ref count);
            current = ReplaceAll(current, StripeCredentialRegex(), "SECRET", context, deterministicOnly: true, categories, ref count);
            current = ReplaceAll(current, GitHubCredentialRegex(), "SECRET", context, deterministicOnly: true, categories, ref count);
            current = ReplaceAll(current, BearerCredentialRegex(), "SECRET", context, deterministicOnly: true, categories, ref count);

            current = ReplaceConditional(
                current,
                CreditCardCandidateRegex(),
                IsValidLuhnCard,
                "CREDIT_CARD",
                context,
                deterministicOnly: true,
                categories,
                ref count);

            current = ReplaceConditional(
                current,
                IbanCandidateRegex(),
                IsValidIban,
                "IBAN",
                context,
                deterministicOnly: true,
                categories,
                ref count);

            current = ReplaceAll(current, EmailRegex(), "EMAIL", context, deterministicOnly: false, categories, ref count);

            current = ReplaceConditional(
                current,
                PhoneCandidateRegex(),
                IsLikelyPhoneNumber,
                "PHONE",
                context,
                deterministicOnly: false,
                categories,
                ref count);

            current = ReplaceAll(current, Ipv4Regex(), "IP", context, deterministicOnly: false, categories, ref count);

            return Task.FromResult(new PiiRedactionResult(
                Ok: true,
                RedactedText: current,
                RedactedCount: count,
                DetectedCategories: categories.OrderBy(c => c, StringComparer.Ordinal).ToArray()));
        }
        catch (RegexMatchTimeoutException)
        {
            // Fail-closed under ReDoS or pathological input: never pass unredacted text onward.
            return Task.FromResult(PiiRedactionResult.Failed("deterministic_redaction_timeout"));
        }
    }

    private static string ReplaceAll(
        string input,
        Regex regex,
        string category,
        PiiRedactionContext context,
        bool deterministicOnly,
        HashSet<string> categories,
        ref int count)
    {
        var localCount = 0;
        var output = regex.Replace(input, match =>
        {
            localCount++;
            categories.Add(category);
            return context.GetOrCreatePlaceholder(category, match.Value, deterministicOnly);
        });

        count += localCount;
        return output;
    }

    private static string ReplaceConditional(
        string input,
        Regex regex,
        Func<string, bool> predicate,
        string category,
        PiiRedactionContext context,
        bool deterministicOnly,
        HashSet<string> categories,
        ref int count)
    {
        var localCount = 0;
        var output = regex.Replace(input, match =>
        {
            if (!predicate(match.Value))
            {
                return match.Value;
            }

            localCount++;
            categories.Add(category);
            return context.GetOrCreatePlaceholder(category, match.Value, deterministicOnly);
        });

        count += localCount;
        return output;
    }

    /// <summary>
    /// Validates candidate 13-19 digit PANs with the Luhn mod-10 checksum to avoid
    /// false positives on timestamps or numeric order identifiers.
    /// </summary>
    internal static bool IsValidLuhnCard(string candidate)
    {
        Span<int> digits = stackalloc int[19];
        var length = 0;

        foreach (var ch in candidate)
        {
            if (ch is >= '0' and <= '9')
            {
                if (length >= digits.Length)
                {
                    return false;
                }

                digits[length++] = ch - '0';
            }
            else if (ch is not (' ' or '-'))
            {
                return false;
            }
        }

        if (length is < 13 or > 19)
        {
            return false;
        }

        var sum = 0;
        var doubleNext = false;
        for (var i = length - 1; i >= 0; i--)
        {
            var digit = digits[i];
            if (doubleNext)
            {
                digit *= 2;
                if (digit > 9)
                {
                    digit -= 9;
                }
            }

            sum += digit;
            doubleNext = !doubleNext;
        }

        return sum % 10 == 0;
    }

    /// <summary>
    /// Validates IBAN candidates with ISO 13616 Mod-97 checksum.
    /// </summary>
    internal static bool IsValidIban(string candidate)
    {
        Span<char> normalized = stackalloc char[34];
        var length = 0;

        foreach (var ch in candidate)
        {
            if (ch is ' ' or '-')
            {
                continue;
            }

            if (length >= normalized.Length || !char.IsAsciiLetterOrDigit(ch))
            {
                return false;
            }

            normalized[length++] = char.ToUpperInvariant(ch);
        }

        if (length is < 15 or > 34)
        {
            return false;
        }

        if (!char.IsAsciiLetterUpper(normalized[0]) ||
            !char.IsAsciiLetterUpper(normalized[1]) ||
            !char.IsAsciiDigit(normalized[2]) ||
            !char.IsAsciiDigit(normalized[3]))
        {
            return false;
        }

        // Rearrange: move first 4 chars to the end, expand letters A=10..Z=35, compute mod 97 == 1.
        var numericBuilder = new System.Text.StringBuilder(length * 2);
        for (var i = 4; i < length; i++)
        {
            AppendIbanChar(numericBuilder, normalized[i]);
        }

        for (var i = 0; i < 4; i++)
        {
            AppendIbanChar(numericBuilder, normalized[i]);
        }

        return BigInteger.TryParse(numericBuilder.ToString(), System.Globalization.CultureInfo.InvariantCulture, out var value)
            && value % 97 == 1;
    }

    private static void AppendIbanChar(System.Text.StringBuilder builder, char ch)
    {
        if (char.IsAsciiDigit(ch))
        {
            builder.Append(ch);
        }
        else
        {
            builder.Append(ch - 'A' + 10);
        }
    }

    private static bool IsLikelyPhoneNumber(string candidate)
    {
        var digitCount = 0;
        foreach (var ch in candidate)
        {
            if (char.IsAsciiDigit(ch))
            {
                digitCount++;
            }
        }

        // Guard against matching ISO dates (YYYY-MM-DD = 8 digits with 4-2-2 hyphen pattern)
        if (IsoDateRegex().IsMatch(candidate))
        {
            return false;
        }

        return digitCount is >= 8 and <= 15;
    }

    [GeneratedRegex(@"eyJ[A-Za-z0-9_-]{8,}\.eyJ[A-Za-z0-9_-]{8,}\.[A-Za-z0-9_-]{8,}", RegexOptions.CultureInvariant, 200)]
    private static partial Regex JwtRegex();

    [GeneratedRegex(@"\bAIza[0-9A-Za-z_-]{20,}\b", RegexOptions.CultureInvariant, 200)]
    private static partial Regex GoogleCredentialRegex();

    [GeneratedRegex(@"\b(?:sk|pk|rk|whsec)_(?:live|test)_[0-9A-Za-z]{12,}\b", RegexOptions.CultureInvariant, 200)]
    private static partial Regex StripeCredentialRegex();

    [GeneratedRegex(@"\b(?:ghp|gho|ghu|ghs|ghr)_[0-9A-Za-z]{20,}\b", RegexOptions.CultureInvariant, 200)]
    private static partial Regex GitHubCredentialRegex();

    [GeneratedRegex(@"\bBearer\s+[A-Za-z0-9\-._~+/]{16,}=*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, 200)]
    private static partial Regex BearerCredentialRegex();

    [GeneratedRegex(@"(?<!\d)(?:\d[ -]?){13,19}(?!\d)", RegexOptions.CultureInvariant, 200)]
    private static partial Regex CreditCardCandidateRegex();

    [GeneratedRegex(@"\b[A-Z]{2}\d{2}(?:[ -]?[A-Z0-9]{4}){2,7}(?:[ -]?[A-Z0-9]{1,4})?\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, 200)]
    private static partial Regex IbanCandidateRegex();

    [GeneratedRegex(@"\b[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}\b", RegexOptions.CultureInvariant, 200)]
    private static partial Regex EmailRegex();

    [GeneratedRegex(@"(?:\+\d{1,3}[\s.-]?(?:\(?\d{1,4}\)?[\s.-]?){2,5}\d{2,4}|\b0[1-9](?:[\s.-]?\d{2}){4}\b)", RegexOptions.CultureInvariant, 200)]
    private static partial Regex PhoneCandidateRegex();

    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}$", RegexOptions.CultureInvariant, 200)]
    private static partial Regex IsoDateRegex();

    [GeneratedRegex(@"\b(?:(?:25[0-5]|2[0-4]\d|1?\d?\d)\.){3}(?:25[0-5]|2[0-4]\d|1?\d?\d)\b", RegexOptions.CultureInvariant, 200)]
    private static partial Regex Ipv4Regex();
}
