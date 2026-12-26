import { useState, type FormEvent } from 'react';
import { Check, Globe2, Mail, MapPin, Phone, Save, ShieldCheck, UserRound } from 'lucide-react';
import { useStoredState } from '../lib/storage';
import { formatDateTime } from '../lib/demo';
import { money, type TicketOrder } from '../lib/format';
import { isKeycloakEnabled } from '../lib/keycloak';
import { DashboardShell } from '../components/DashboardShell';
import type { Role, User } from '../types';

type AccountProps = {
  user: User;
  tickets: TicketOrder[];
  notify: (message: string) => void;
};

type Profile = {
  phone: string;
  city: string;
  country: string;
  language: 'en' | 'fr' | 'ar';
  marketing: boolean;
};

const DEFAULT_PROFILE: Profile = { phone: '', city: 'Casablanca', country: 'MA', language: 'en', marketing: false };

export function Account({ user, tickets, notify }: AccountProps) {
  const keycloak = isKeycloakEnabled();
  const [profile, setProfile] = useStoredState<Profile>('tfg_profile_v1', DEFAULT_PROFILE);
  const [draft, setDraft] = useState<Profile>(profile);
  const [saved, setSaved] = useState(false);

  const roles: Role[] = user.roles && user.roles.length > 0 ? user.roles : ['customer'];
  const initials =
    user.name
      .split(' ')
      .filter(Boolean)
      .slice(0, 2)
      .map((part) => part[0]?.toUpperCase() ?? '')
      .join('') || 'G';

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setProfile(draft);
    setSaved(true);
    notify('Profile saved on this device.');
    window.setTimeout(() => setSaved(false), 2600);
  }

  return (
    <DashboardShell
      role="customer"
      user={user}
      title="My account"
      subtitle="Your profile, preferences and order history."
    >
      <div className="ws-grid ws-grid--main">
        <div className="ws-grid">
          <section className="ws-card">
            <div className="ws-card-head">
              <h2>Profile</h2>
              <small>{keycloak ? 'Name and e-mail come from Keycloak' : 'Preview profile'}</small>
            </div>

            <form onSubmit={handleSubmit} noValidate>
              <div className="ws-form-grid">
                <label className="field">
                  <span>
                    <UserRound size={13} aria-hidden="true" /> Display name
                  </span>
                  <input type="text" value={user.name} readOnly={keycloak} autoComplete="name" />
                </label>
                <label className="field">
                  <span>
                    <Mail size={13} aria-hidden="true" /> Email address
                  </span>
                  <input type="email" value={user.email} readOnly={keycloak} autoComplete="email" />
                </label>
                <label className="field">
                  <span>
                    <Phone size={13} aria-hidden="true" /> Phone number
                  </span>
                  <input
                    type="tel"
                    value={draft.phone}
                    onChange={(event) => setDraft({ ...draft, phone: event.target.value })}
                    placeholder="+212 6 12 34 56 78"
                    autoComplete="tel"
                  />
                </label>
                <label className="field">
                  <span>
                    <MapPin size={13} aria-hidden="true" /> City
                  </span>
                  <input
                    type="text"
                    value={draft.city}
                    onChange={(event) => setDraft({ ...draft, city: event.target.value })}
                    placeholder="Casablanca"
                    autoComplete="address-level2"
                  />
                </label>
                <label className="field">
                  <span>
                    <Globe2 size={13} aria-hidden="true" /> Country
                  </span>
                  <select value={draft.country} onChange={(event) => setDraft({ ...draft, country: event.target.value })}>
                    <option value="MA">Morocco</option>
                    <option value="FR">France</option>
                    <option value="ES">Spain</option>
                    <option value="BE">Belgium</option>
                    <option value="NL">Netherlands</option>
                    <option value="GB">United Kingdom</option>
                    <option value="OTHER">Other</option>
                  </select>
                </label>
                <label className="field">
                  <span>
                    <Globe2 size={13} aria-hidden="true" /> Preferred language
                  </span>
                  <select
                    value={draft.language}
                    onChange={(event) => setDraft({ ...draft, language: event.target.value as Profile['language'] })}
                  >
                    <option value="en">English</option>
                    <option value="fr">Français</option>
                    <option value="ar">العربية</option>
                  </select>
                </label>
                <label className="ws-checkbox field--full">
                  <input
                    type="checkbox"
                    checked={draft.marketing}
                    onChange={(event) => setDraft({ ...draft, marketing: event.target.checked })}
                  />
                  Send me new events and early-bird tickets by e-mail
                </label>
              </div>

              <div className="ws-toolbar" style={{ marginTop: 18, marginBottom: 0 }}>
                <span className="ws-note" style={{ flex: 1 }}>
                  <ShieldCheck size={15} aria-hidden="true" />
                  {keycloak
                    ? 'Your name and e-mail are managed in Keycloak. Contact details here are stored for this demo.'
                    : 'This preview keeps your profile in this browser only.'}
                </span>
                <button type="submit" className="ws-btn ws-btn--primary">
                  {saved ? <Check size={15} aria-hidden="true" /> : <Save size={15} aria-hidden="true" />}
                  {saved ? 'Saved' : 'Save changes'}
                </button>
              </div>
            </form>
          </section>

          <section className="ws-card ws-card--flush">
            <div className="ws-table-card">
              <div className="ws-card-head">
                <h2>Order history</h2>
                <small>{tickets.length} order{tickets.length === 1 ? '' : 's'}</small>
              </div>
              {tickets.length > 0 ? (
                <div className="ws-table-wrap">
                  <table className="ws-table">
                    <thead>
                      <tr>
                        <th>Order</th>
                        <th>Placed</th>
                        <th>Tickets</th>
                        <th className="num">Total</th>
                        <th>Status</th>
                      </tr>
                    </thead>
                    <tbody>
                      {tickets.map((order) => (
                        <tr key={order.id}>
                          <td className="mono">{order.id}</td>
                          <td>{formatDateTime(order.purchasedAt)}</td>
                          <td>{order.items.reduce((sum, item) => sum + item.qty, 0)}</td>
                          <td className="num">{money(order.total)}</td>
                          <td>
                            <span className="pill-status pill-status--paid">Paid</span>
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              ) : (
                <div className="ws-empty">
                  <p>No orders yet. Demo orders land here after you complete the checkout.</p>
                </div>
              )}
            </div>
          </section>
        </div>

        <aside className="ws-grid">
          <section className="ws-card">
            <div style={{ display: 'flex', alignItems: 'center', gap: 14, marginBottom: 16 }}>
              <span className="ws-avatar ws-avatar--lg">{initials}</span>
              <div>
                <h2 style={{ margin: 0, fontFamily: 'var(--font-display)', fontSize: '1.05rem', fontWeight: 700 }}>
                  {user.name}
                </h2>
                <p style={{ margin: '2px 0 0', color: 'var(--muted)', fontSize: '.82rem' }}>{user.email}</p>
              </div>
            </div>
            <div className="ws-chips">
              {roles.map((role) => (
                <span className="ws-chip" key={role}>
                  <ShieldCheck size={13} aria-hidden="true" />
                  {role}
                </span>
              ))}
            </div>
            <p className="ws-note" style={{ marginTop: 16 }}>
              <ShieldCheck size={15} aria-hidden="true" />
              Identity provider: {keycloak ? 'Keycloak (OpenID Connect + PKCE)' : 'Preview sign-in'}
            </p>
          </section>

          <section className="ws-card">
            <div className="ws-card-head">
              <h2>Wallet summary</h2>
            </div>
            <div className="ws-list">
              <div className="ws-list-item">
                <div className="ws-list-item-info">
                  <strong>{tickets.reduce((sum, order) => sum + order.items.reduce((inner, item) => inner + item.qty, 0), 0)} tickets</strong>
                  <small>Across all your orders</small>
                </div>
              </div>
              <div className="ws-list-item">
                <div className="ws-list-item-info">
                  <strong>{money(tickets.reduce((sum, order) => sum + order.total, 0))}</strong>
                  <small>Total spent in demo orders</small>
                </div>
              </div>
            </div>
            <a href="#/security" className="ws-btn ws-btn--ghost" style={{ marginTop: 14 }}>
              <ShieldCheck size={14} aria-hidden="true" />
              Security &amp; passkeys
            </a>
          </section>
        </aside>
      </div>
    </DashboardShell>
  );
}
