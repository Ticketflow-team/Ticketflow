# Identity MFA — WebAuthn Passkeys & TOTP Fallback (DEV-09 / TF-24)

## Overview

TicketFlow Guardian enforces multi-factor authentication through Keycloak 26 using the existing **`TicketFlow Browser 2FA`** browser authentication flow (`Browser - Conditional 2FA` subflow):

- **Primary (phishing-resistant):** **WebAuthn / Passkeys** (`ES256`, `RS256`, resident key `Yes`, user verification `required`).
- **Fallback:** **TOTP** (6 digits, 30-second period, `realmReusableOtpCode: false`).

## Hardened Realm Settings (`keycloak/ticketflow-realm.sanitized.json`)

| Setting | Value | Rationale |
| :--- | :--- | :--- |
| `browserFlow` | `TicketFlow Browser 2FA` | Preserved from Part 1 (`X6`). |
| `webAuthnPolicyRpEntityName` | `TicketFlow Guardian` | Clear relying-party identity in browser prompts. |
| `webAuthnPolicyRpId` | `localhost` (dev) | Override to the deployed HTTPS domain in staging/prod. |
| `webAuthnPolicyRequireResidentKey` | `Yes` | Enables discoverable passkeys. |
| `webAuthnPolicyUserVerificationRequirement` | `required` | Enforces biometric/PIN presence check. |
| `webAuthnPolicySignatureAlgorithms` | `["ES256", "RS256"]` | Matches strict API JWT allowlist (`DEV-08`). |
| `webAuthnPolicyPasswordless*` | Same hardened values | Consistent passwordless passkey policy. |
| `otpPolicyType` / `realmReusableOtpCode` | `totp` / `false` | 6-digit 30s TOTP fallback without code replay. |

## API Assurance Evaluation

`MfaAssuranceEvaluator` (`TicketFlow.Infrastructure.Identity`) inspects server-validated `amr` and `acr` JWT claims:

- `hwk`, `webauthn`, `passkey`, `fido2`, `pop` → `IsMfaSatisfied = true`, `IsPhishingResistant = true`.
- `otp`, `totp`, `mfa` (or elevated `acr` level `2`/`silver`/`urn:ticketflow:loa:mfa`) → `IsMfaSatisfied = true`, `IsPhishingResistant = false`.
- Password-only (`pwd`) or malformed claims → **fail-closed** (`IsMfaSatisfied = false`).

## Production Note

Before deploying to staging/production, configure `webAuthnPolicyRpId` and `webAuthnPolicyPasswordlessRpId` to the exact production HTTPS hostname (without scheme or port).
