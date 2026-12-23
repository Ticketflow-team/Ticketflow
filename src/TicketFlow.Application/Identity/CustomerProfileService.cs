namespace TicketFlow.Application.Identity;

using Microsoft.EntityFrameworkCore;
using TicketFlow.Application.Abstractions;
using TicketFlow.Application.Contracts;
using TicketFlow.Domain.Common;
using TicketFlow.Domain.Identity;

/// <summary>
/// Implémentation du profil client sur la table locale <see cref="CustomerProfile"/>.
/// <see cref="GetAsync"/> est en lecture seule (profil par défaut si absent) ; <see cref="UpdateAsync"/>
/// fait un upsert validé. Aucun secret n'est stocké ni renvoyé.
/// </summary>
public sealed class CustomerProfileService : ICustomerProfileService
{
    private static readonly string[] AllowedLanguages = ["fr", "en", "ar"];

    private const int MaxDisplayName = 120;
    private const int MaxPhone = 32;
    private const int MaxCity = 100;

    private readonly IAppDbContext _db;
    private readonly IClock _clock;

    public CustomerProfileService(IAppDbContext db, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(clock);

        _db = db;
        _clock = clock;
    }

    public async Task<ProfileDetailsDto> GetAsync(string userId, CancellationToken ct = default)
    {
        var entity = await _db.CustomerProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == userId, ct)
            .ConfigureAwait(false);

        if (entity is null)
        {
            var now = _clock.UtcNow;
            return new ProfileDetailsDto(userId, string.Empty, null, null, null, "fr", false, now, now);
        }

        return Map(entity);
    }

    public async Task<Result<ProfileDetailsDto>> UpdateAsync(
        string userId,
        UpdateProfileDto update,
        CancellationToken ct = default)
    {
        if (update is null)
        {
            return Result.Fail<ProfileDetailsDto>("PROFILE_INVALID", "Update payload is required.");
        }

        var displayName = (update.DisplayName ?? string.Empty).Trim();
        if (displayName.Length > MaxDisplayName)
        {
            return Result.Fail<ProfileDetailsDto>("PROFILE_DISPLAYNAME_TOO_LONG", $"Display name exceeds {MaxDisplayName} characters.");
        }

        var phone = Normalize(update.Phone, MaxPhone);
        if (update.Phone is not null && phone is null)
        {
            return Result.Fail<ProfileDetailsDto>("PROFILE_PHONE_INVALID", "Phone number is invalid.");
        }

        var city = Normalize(update.City, MaxCity);

        string? country = null;
        if (!string.IsNullOrWhiteSpace(update.Country))
        {
            var c = update.Country.Trim().ToUpperInvariant();
            if (c.Length != 2 || !c.All(char.IsAsciiLetter))
            {
                return Result.Fail<ProfileDetailsDto>("PROFILE_COUNTRY_INVALID", "Country must be an ISO-3166-1 alpha-2 code.");
            }

            country = c;
        }

        var language = (update.PreferredLanguage ?? "fr").Trim().ToLowerInvariant();
        if (!AllowedLanguages.Contains(language))
        {
            return Result.Fail<ProfileDetailsDto>("PROFILE_LANGUAGE_INVALID", "Preferred language must be one of fr, en, ar.");
        }

        var now = _clock.UtcNow;
        var entity = await _db.CustomerProfiles
            .FirstOrDefaultAsync(p => p.UserId == userId, ct)
            .ConfigureAwait(false);

        if (entity is null)
        {
            entity = new CustomerProfile { UserId = userId, CreatedAt = now };
            _db.CustomerProfiles.Add(entity);
        }

        entity.DisplayName = displayName;
        entity.Phone = phone;
        entity.City = city;
        entity.Country = country;
        entity.PreferredLanguage = language;
        entity.MarketingEmailsOptIn = update.MarketingEmailsOptIn;
        entity.UpdatedAt = now;

        await _db.SaveChangesAsync(ct).ConfigureAwait(false);

        return Result.Ok(Map(entity));
    }

    private static string? Normalize(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        return trimmed.Length > maxLength ? null : trimmed;
    }

    private static ProfileDetailsDto Map(CustomerProfile p) => new(
        p.UserId,
        p.DisplayName,
        p.Phone,
        p.City,
        p.Country,
        p.PreferredLanguage,
        p.MarketingEmailsOptIn,
        p.CreatedAt,
        p.UpdatedAt);
}
