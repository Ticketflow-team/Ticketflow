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

        <section className="bg-light-surface rounded-2xl border border-light-outline-variant shadow-card p-6 flex flex-col gap-4">
          <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
            <div className="flex items-start gap-3">
              <span className="w-10 h-10 rounded-xl bg-light-primary-container text-light-on-primary-container flex items-center justify-center shrink-0" aria-hidden="true">
                <span className="material-symbols-outlined text-[22px]">passkey</span>
              </span>
              <div>
                <h2 className="font-title text-title-md text-light-on-surface">
                  WebAuthn / FIDO2 Passkeys (Primary MFA)
                </h2>
                <p className="text-body-sm text-light-on-surface-variant">
                  Phishing-resistant hardware or platform passkey managed via Keycloak (T01 / P29).
                </p>
              </div>
            </div>
            <button
              type="button"
              onClick={() => setPasskeyRegistered(true)}
              disabled={passkeyRegistered}
              className={`inline-flex items-center justify-center gap-1.5 px-4 py-2 rounded-lg font-label text-label-md transition duration-state-change shrink-0 ${
                passkeyRegistered
                  ? 'bg-success-container text-on-success-container cursor-default'
                  : 'bg-electric-blue text-light-on-primary shadow-brand hover:brightness-110'
              }`}
            >
              {passkeyRegistered && (
                <span className="material-symbols-outlined text-[18px]" aria-hidden="true">
                  check_circle
                </span>
              )}
              {passkeyRegistered ? 'Passkey active' : 'Register passkey'}
            </button>
          </div>

          <div className="border-t border-light-outline-variant pt-4 flex flex-col sm:flex-row sm:items-center justify-between gap-4">
            <div className="flex items-start gap-3">
              <span className="w-10 h-10 rounded-xl bg-light-surface-container text-light-on-surface-variant flex items-center justify-center shrink-0" aria-hidden="true">
                <span className="material-symbols-outlined text-[22px]">pin</span>
              </span>
              <div>
                <h2 className="font-title text-title-md text-light-on-surface">
                  TOTP Authenticator (Fallback)
                </h2>
                <p className="text-body-sm text-light-on-surface-variant">
                  Time-based one-time password fallback when passkeys are unavailable.
                </p>
              </div>
            </div>
            <button
              type="button"
              onClick={() => void signIn()}
              className="px-4 py-2 rounded-lg border border-light-outline-variant bg-light-surface-container-low font-label text-label-md text-light-on-surface hover:border-light-outline hover:bg-light-surface-container transition-colors shrink-0"
            >
              Configure in Keycloak
            </button>
          </div>
        </section>
      </div>
    </DashboardShell>
  );
}
