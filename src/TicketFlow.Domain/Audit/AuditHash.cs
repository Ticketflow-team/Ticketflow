namespace TicketFlow.Domain.Audit;

using System.Globalization;
using System.Security.Cryptography;
using System.Text;

/// <summary>
/// Calcul canonique et pur (sans I/O) du hash d'une entrée d'audit (DEV-22 / UC8 — inviolabilité).
/// Chaque entrée chaîne la précédente : <c>Hash = SHA256(prevHash | ts | actor | action | type | id | payload)</c>.
/// Toute modification a posteriori d'un champ ou de l'ordre casse le hash recalculé → chaîne vérifiable.
/// </summary>
public static class AuditHash
{
    /// <summary>Hash « genèse » (racine de la chaîne) : 64 zéros hexadécimaux, même largeur qu'un SHA-256.</summary>
    public const string GenesisPrevHash = "0000000000000000000000000000000000000000000000000000000000000000";

    private const char FieldSeparator = '\n';

    /// <summary>
    /// Format d'horodatage déterministe : UTC, précision microseconde (celle de Postgres <c>timestamptz</c>),
    /// pour que le hash recalculé après relecture en base corresponde exactement.
    /// </summary>
    public static string FormatTimestamp(DateTimeOffset timestamp)
        => timestamp.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ss.ffffff'Z'", CultureInfo.InvariantCulture);

    /// <summary>Recalcule le hash hexadécimal (minuscule) d'une entrée à partir de ses champs canoniques.</summary>
    public static string Compute(
        string prevHash,
        DateTimeOffset timestamp,
        string actor,
        string action,
        string entityType,
        string entityId,
        string payloadJson)
    {
        var canonical = string.Join(
            FieldSeparator,
            prevHash,
            FormatTimestamp(timestamp),
            actor,
            action,
            entityType,
            entityId,
            payloadJson);

        var digest = SHA256.HashData(Encoding.UTF8.GetBytes(canonical));
        return Convert.ToHexStringLower(digest);
    }
}
