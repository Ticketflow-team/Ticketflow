import { useState } from 'react';
import { ArrowRight, Building2, Check, ShieldCheck, Ticket, UserRound, WalletCards } from 'lucide-react';
import { isKeycloakEnabled } from '../lib/keycloak';
import { PREVIEW_ACCOUNTS, ROLE_LABEL } from '../lib/roles';
import type { AuthMode, Role, User } from '../types';
import { Logo } from './Logo';

type GateRole = Extract<Role, 'customer' | 'organizer' | 'admin' | 'controller'>;

type AuthGateProps = {
  purpose: string;
  description: string;
  suggestedRole?: GateRole;
  onSignIn: (mode: AuthMode) => void;
  onPreviewSignIn: (user: User) => void;
};

const ROLE_OPTIONS: GateRole[] = ['customer', 'organizer', 'admin', 'controller'];

const ROLE_ICON: Record<GateRole, typeof Ticket> = {
  customer: Ticket,
  organizer: Building2,
  admin: ShieldCheck,
  controller: WalletCards,
};

export function AuthGate({ purpose, description, suggestedRole = 'customer', onSignIn, onPreviewSignIn }: AuthGateProps) {
  const keycloak = isKeycloakEnabled();
  const [role, setRole] = useState<GateRole>(suggestedRole);

  return (
    <section className="gate">
      <div className="container gate-grid">
        <div className="gate-copy">
          <span className="pill pill--glass">
            <ShieldCheck size={14} aria-hidden="true" />
            Secure account area
          </span>
          <h1>
            Sign in to open <em>your portal.</em>
          </h1>
          <p className="gate-lead">{description}</p>
          <ul className="gate-benefits">
            <li>
              <span>
                <Ticket size={16} aria-hidden="true" />
              </span>
              <div>
                <strong>One account for every ticket</strong>
                <small>Passes, orders and saved events stay together.</small>
              </div>
            </li>
            <li>
              <span>
                <ShieldCheck size={16} aria-hidden="true" />
              </span>
              <div>
                <strong>Protected by Keycloak</strong>
                <small>OpenID Connect with PKCE, passkeys and one-time codes.</small>
              </div>
            </li>
            <li>
              <span>
                <WalletCards size={16} aria-hidden="true" />
              </span>
              <div>
                <strong>Role-aware workspace</strong>
                <small>Customers, organizers and admins each get the right tools.</small>
              </div>
            </li>
          </ul>
          <div className="gate-logo">
            <Logo theme="light" />
          </div>
        </div>

        <div className="gate-card">
          <span className="eyebrow">{purpose}</span>
          <h2>{keycloak ? 'Continue with your TicketFlow account' : 'Preview sign-in'}</h2>
          <p className="gate-card-sub">
            {keycloak
              ? 'You will be sent to the secure Keycloak page. After sign-in you come straight back to this page.'
              : 'Keycloak is not configured in this build. Pick a role to open the portal with a demo account. Set the VITE_KEYCLOAK_* values to use the real sign-in.'}
          </p>

          {!keycloak && (
            <div className="gate-roles" role="group" aria-label="Preview role">
              {ROLE_OPTIONS.map((item) => {
                const Icon = ROLE_ICON[item];
                return (
                  <button
                    key={item}
                    type="button"
                    className={`gate-role ${role === item ? 'is-active' : ''}`}
                    aria-pressed={role === item}
                    onClick={() => setRole(item)}
                  >
                    <Icon size={15} aria-hidden="true" />
                    {ROLE_LABEL[item]}
                  </button>
                );
              })}
            </div>
          )}

          {keycloak ? (
            <>
              <button type="button" className="btn btn-primary btn-lg btn-block" onClick={() => onSignIn('signin')}>
                Sign in with Keycloak
                <ArrowRight size={17} aria-hidden="true" />
              </button>
              <button type="button" className="btn btn-ghost btn-block gate-secondary" onClick={() => onSignIn('signup')}>
                Create a new account
              </button>
            </>
          ) : (
            <>
              <div className="gate-preview-user">
                <span className="ws-avatar">
                  <UserRound size={16} aria-hidden="true" />
                </span>
                <div>
                  <strong>{PREVIEW_ACCOUNTS[role].name}</strong>
                  <small>{PREVIEW_ACCOUNTS[role].email}</small>
                </div>
              </div>
              <button
                type="button"
                className="btn btn-primary btn-lg btn-block"
                onClick={() => onPreviewSignIn(PREVIEW_ACCOUNTS[role])}
              >
                Continue as {ROLE_LABEL[role].toLowerCase()}
                <ArrowRight size={17} aria-hidden="true" />
              </button>
              <button type="button" className="btn btn-ghost btn-block gate-secondary" onClick={() => onSignIn('signup')}>
                Create an account instead
              </button>
            </>
          )}

          <p className="gate-note">
            <Check size={14} aria-hidden="true" />
            Protected page. You will return here right after sign-in.
          </p>
        </div>
      </div>
    </section>
  );
}
