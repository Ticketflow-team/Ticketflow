import { useState } from 'react';
import { useAuth } from '../auth/AuthContext';
import { DashboardShell } from '../components/DashboardShell';

export function CustomerSecuritySettingsPage() {
  const { userName, email, signIn } = useAuth();
  const [passkeyRegistered, setPasskeyRegistered] = useState(false);

  return (
    <DashboardShell portal="customer" title="Security & Passkey Settings">
      <div className="max-w-4xl w-full flex flex-col gap-6">
        <p className="text-body-md text-light-on-surface-variant">
          Account: {userName} {email ? `(${email})` : ''} · OIDC PKCE (Keycloak)
        </p>

        <section className="bg-light-surface rounded-md border border-light-outline-variant p-6 flex flex-col gap-4">
          <div className="flex items-center justify-between gap-4">
            <div>
              <h2 className="font-title text-title-md">WebAuthn / FIDO2 Passkeys (Primary MFA)</h2>
              <p className="text-body-sm text-light-on-surface-variant">
                Phishing-resistant hardware or platform passkey managed via Keycloak (T01 / P29).
              </p>
            </div>
            <button
              type="button"
              onClick={() => setPasskeyRegistered(true)}
              className="px-4 py-2 rounded bg-electric-blue text-light-on-primary font-label text-label-md"
            >
              {passkeyRegistered ? 'Passkey Active ✓' : 'Register Passkey'}
            </button>
          </div>

          <div className="border-t border-light-outline-variant pt-4 flex items-center justify-between gap-4">
            <div>
              <h2 className="font-title text-title-md">TOTP Authenticator (Fallback)</h2>
              <p className="text-body-sm text-light-on-surface-variant">
                Time-based one-time password fallback when passkeys are unavailable.
              </p>
            </div>
            <button
              type="button"
              onClick={() => void signIn()}
              className="px-4 py-2 rounded border border-light-outline-variant bg-light-surface-container-low font-label text-label-md"
            >
              Configure in Keycloak
            </button>
          </div>
        </section>
      </div>
    </DashboardShell>
  );
}
