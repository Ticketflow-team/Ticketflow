namespace TicketFlow.Infrastructure.Identity;

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using TicketFlow.Application.Identity;

/// <summary>
/// Privacy-preserving Have I Been Pwned (HIBP) Pwned Passwords checker using k-anonymity (DEV-10 / T01).
/// Only the first 5 hex characters of the SHA-1 hash are sent to HIBP with <c>Add-Padding: true</c>;
/// the remaining 35-character suffix is matched locally using constant-time comparison.
/// </summary>
public sealed class HibpPwnedPasswordChecker : IHibpPasswordChecker
{
    private const string RangeBaseUrl = "https://api.pwnedpasswords.com/range/";
    private const int PrefixLength = 5;

    private readonly HttpClient _httpClient;

    public HibpPwnedPasswordChecker(HttpClient httpClient)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        _httpClient = httpClient;
    }

    public async Task<HibpCheckResult> CheckPasswordAsync(string password, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);

        var fullHashHex = ComputeUpperSha1Hex(password);
        var prefix = fullHashHex[..PrefixLength];
        var suffix = fullHashHex[PrefixLength..];
        var suffixBytes = Encoding.ASCII.GetBytes(suffix);

        var requestUri = new Uri($"{RangeBaseUrl}{prefix}", UriKind.Absolute);
        using var request = new HttpRequestMessage(HttpMethod.Get, requestUri);
        request.Headers.TryAddWithoutValidation("Add-Padding", "true");
        request.Headers.TryAddWithoutValidation("User-Agent", "TicketFlow-Guardian-HIBP/1.0");

        try
        {
            using var response = await _httpClient.SendAsync(request, ct).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                return new HibpCheckResult(false, 0, CheckPerformed: false);
            }

            var body = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            var breachCount = FindBreachCount(body, suffixBytes);
            return new HibpCheckResult(breachCount > 0, breachCount, CheckPerformed: true);
        }
        catch (HttpRequestException)
        {
            return new HibpCheckResult(false, 0, CheckPerformed: false);
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            return new HibpCheckResult(false, 0, CheckPerformed: false);
        }
    }

    [SuppressMessage(
        "Security",
        "CA5350:Do Not Use Weak Cryptographic Algorithms",
        Justification = "HIBP Pwned Passwords k-anonymity API mandates SHA-1 5-character prefix; raw passwords and full hashes never leave the process.")]
    public static string ComputeUpperSha1Hex(string password)
    {
        var inputBytes = Encoding.UTF8.GetBytes(password);
        var hashBytes = SHA1.HashData(inputBytes);
        return Convert.ToHexString(hashBytes);
    }

    private static int FindBreachCount(string responseBody, byte[] targetSuffixBytes)
    {
        var lines = responseBody.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
        foreach (var rawLine in lines)
        {
            var colonIdx = rawLine.IndexOf(':', StringComparison.Ordinal);
            if (colonIdx <= 0 || colonIdx == rawLine.Length - 1)
            {
                continue;
            }

            var candidateSuffix = rawLine[..colonIdx].Trim();
            var candidateBytes = Encoding.ASCII.GetBytes(candidateSuffix);
            if (candidateBytes.Length != targetSuffixBytes.Length)
            {
                continue;
            }

            if (CryptographicOperations.FixedTimeEquals(candidateBytes, targetSuffixBytes))
            {
                var countText = rawLine[(colonIdx + 1)..].Trim();
                if (int.TryParse(countText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var count) && count > 0)
                {
                    return count;
                }
            }
        }

        return 0;
    }
}
