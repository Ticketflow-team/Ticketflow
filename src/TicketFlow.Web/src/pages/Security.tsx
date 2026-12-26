import { useState } from 'react';
import { Check, Fingerprint, KeyRound, LockKeyhole, LogOut, ShieldCheck, Smartphone } from 'lucide-react';
import { isKeycloakEnabled, startKeycloakAction } from '../lib/keycloak';
import { DashboardShell } from '../components/DashboardShell';
import type { User } from '../types';

type SecurityProps = {
  user: User;
  notify: (message: string) => void;
  onSignOut: () => void;
};

type MfaState = 'not-set' | 'required';

const SECURITY_EVENTS = [
  { label: 'Signed in', detail: 'OpenID Connect with PKCE', time: 'Current session' },
  { label: 'Profile viewed', detail: 'Account portal', time: 'Today' },
  { label: 'Sign-in method', detail: 'Password + second factor when enabled', time: 'Policy' },
];

export function Security({ user, notify, onSignOut }: SecurityProps) {
  const keycloak = isKeycloakEnabled();
  const [mfa, setMfa] = useState<MfaState>('not-set');
  const [busy, setBusy] = useState<'passkey' | 'totp' | null>(null);

  const initials =
    user.name
      .split(' ')
      .filter(Boolean)
      .slice(0, 2)
      .map((part) => part[0]?.toUpperCase() ?? '')
      .join('') || 'G';

  async function startAction(action: 'webauthn-register' | 'CONFIGURE_TOTP', label: 'passkey' | 'totp') {
    if (!keycloak) {
      notify(`${label === 'passkey' ? 'Passkeys' : 'Authenticator codes'} need Keycloak. This build uses preview sign-in.`);
      setMfa('required');
      return;
    }
    setBusy(label);
    try {
      await startKeycloakAction(action);
    } catch (error) {
      setBusy(null);
      notify(error instanceof Error ? error.message : 'Keycloak action could not start.');
    }
  }

  return (
    <DashboardShell
      role="customer"
      user={user}
      title="Security & passkeys"
      subtitle="Sign-in methods, second factors and account protection."
    >
      <div className="ws-grid ws-grid--main">
        <div className="ws-grid">
          <section className="ws-card">
            <div className="ws-card-head">
              <h2>Sign-in and multi-factor authentication</h2>
              <small>{keycloak ? 'Managed by Keycloak' : 'Preview mode'}</small>
            </div>

            <div className="ws-list">
              <article className="ws-list-item">
                <span className="ws-kpi-icon ws-kpi-icon--violet">
                  <Fingerprint size={19} aria-hidden="true" />
                </span>
                <div className="ws-list-item-info">
                  <strong>Passkeys (WebAuthn / FIDO2)</strong>
                  <small>Sign in with your fingerprint, face or device PIN. Phishing-resistant.</small>
                </div>
                <div className="ws-list-item-actions">
                  <span className={`pill-status ${mfa === 'not-set' ? 'pill-status--neutral' : 'pill-status--pending'}`}>
                    {mfa === 'not-set' ? 'Not set up' : 'Action requested'}
                  </span>
                  <button
                    type="button"
                    className="ws-btn ws-btn--primary"
                    onClick={() => startAction('webauthn-register', 'passkey')}
                    disabled={busy !== null}
                  >
                    Add a passkey
                  </button>
                </div>
              </article>

              <article className="ws-list-item">
                <span className="ws-kpi-icon">
                  <Smartphone size={19} aria-hidden="true" />
                </span>
                <div className="ws-list-item-info">
                  <strong>Authenticator app (6-digit code)</strong>
                  <small>Use a TOTP app such as Google Authenticator or 1Password as a backup factor.</small>
                </div>
                <div className="ws-list-item-actions">
                  <span className={`pill-status ${mfa === 'not-set' ? 'pill-status--neutral' : 'pill-status--pending'}`}>
                    {mfa === 'not-set' ? 'Off' : 'Action requested'}
                  </span>
                  <button
                    type="button"
                    className="ws-btn"
                    onClick={() => startAction('CONFIGURE_TOTP', 'totp')}
                    disabled={busy !== null}
                  >
                    Set up codes
                  </button>
                </div>
              </article>
            </div>

            <p className="ws-note" style={{ marginTop: 16 }}>
              <LockKeyhole size={15} aria-hidden="true" />
              {keycloak
                ? 'These buttons send you to Keycloak to register the factor. The realm must allow the WebAuthn and TOTP required actions.'
                : 'Keycloak is not configured in this build, so no passkey or authenticator can be registered here. Set the VITE_KEYCLOAK_* values and rebuild to enable them.'}
            </p>
          </section>

          <section className="ws-card">
            <div className="ws-card-head">
              <h2>Recent security activity</h2>
              <small>This device</small>
            </div>
            <div className="ws-table-wrap">
              <table className="ws-table">
                <thead>
                  <tr>
                    <th>Event</th>
                    <th>Detail</th>
                    <th>When</th>
                  </tr>
                </thead>
                <tbody>
                  {SECURITY_EVENTS.map((item) => (
                    <tr key={item.label}>
                      <td>
                        <strong>{item.label}</strong>
                      </td>
                      <td>{item.detail}</td>
                      <td>{item.time}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <p className="ws-note" style={{ marginTop: 14 }}>
              <ShieldCheck size={15} aria-hidden="true" />
              In production the API keeps a hash-chained audit log of sign-ins, token revocations and
              sensitive account changes.
            </p>
          </section>
        </div>

        <aside className="ws-grid">
          <section className="ws-card">
            <div style={{ display: 'flex', alignItems: 'center', gap: 14, marginBottom: 14 }}>
              <span className="ws-avatar ws-avatar--lg">{initials}</span>
              <div>
                <h2 style={{ margin: 0, fontFamily: 'var(--font-display)', fontSize: '1.02rem', fontWeight: 700 }}>
                  {user.name}
                </h2>
                <p style={{ margin: '2px 0 0', color: 'var(--muted)', fontSize: '.8rem' }}>{user.email}</p>
              </div>
            </div>
            <div className="ws-chips">
              <span className="ws-chip">
                <i aria-hidden="true" />
                Account active
              </span>
              <span className="ws-chip">
                <KeyRound size={13} aria-hidden="true" />
                {keycloak ? 'Keycloak session' : 'Preview session'}
              </span>
            </div>
            <button type="button" className="ws-btn ws-btn--danger" style={{ marginTop: 16, width: '100%' }} onClick={onSignOut}>
              <LogOut size={15} aria-hidden="true" />
              Sign out of this device
            </button>
          </section>

          <section className="ws-card">
            <div className="ws-card-head">
              <h2>How we protect your account</h2>
            </div>
            <ul className="fraud-signals">
              <li>
                <Check size={15} aria-hidden="true" style={{ color: 'var(--success)', marginTop: 2 }} />
                Passwords never reach this app; Keycloak handles them.
              </li>
              <li>
                <Check size={15} aria-hidden="true" style={{ color: 'var(--success)', marginTop: 2 }} />
                Tokens live in session storage and are cleared when the tab closes.
              </li>
              <li>
                <Check size={15} aria-hidden="true" style={{ color: 'var(--success)', marginTop: 2 }} />
                Sign-out ends the Keycloak session and revokes the token.
              </li>
            </ul>
          </section>
        </aside>
      </div>
    </DashboardShell>
  );
}
