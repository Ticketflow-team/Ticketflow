import { useState, type ReactNode } from 'react';
import { Link, NavLink } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext';

export type PortalKind = 'customer' | 'organizer' | 'admin';

interface SidebarItem {
  to: string;
  label: string;
  icon: string;
  badge?: string;
  end?: boolean;
}

const PORTAL_CONFIG: Record<
  PortalKind,
  {
    subtitle: string;
    brandIcon: string;
    brandBg: string;
    roleHint: string;
    items: SidebarItem[];
  }
> = {
  customer: {
    subtitle: 'Customer Portal',
    brandIcon: 'verified_user',
    brandBg: 'bg-light-primary text-light-on-primary',
    roleHint: 'Passkey protected',
    items: [
      { to: '/dashboard', label: 'My Tickets', icon: 'qr_code_2', badge: '2', end: true },
      { to: '/account', label: 'Mon compte', icon: 'account_circle' },
      { to: '/events', label: 'Explore Events', icon: 'explore' },
      { to: '/security', label: 'Security & Passkeys', icon: 'passkey' },
      { to: '/', label: 'Public Landing', icon: 'home', end: true },
    ],
  },
  organizer: {
    subtitle: 'Organizer Workspace',
    brandIcon: 'verified_user',
    brandBg: 'bg-light-primary text-light-on-primary',
    roleHint: 'Verified Organizer',
    items: [
      { to: '/organizer', label: 'Overview', icon: 'dashboard', end: true },
      { to: '/organizer/events/new', label: 'Create Event', icon: 'add_circle' },
      { to: '/organizer/orders', label: 'Orders & Attendees', icon: 'receipt_long' },
      { to: '/events', label: 'Public Catalogue', icon: 'explore' },
    ],
  },
  admin: {
    subtitle: 'Admin Control Center',
    brandIcon: 'admin_panel_settings',
    brandBg: 'bg-light-secondary text-light-on-secondary',
    roleHint: 'Keycloak Role: admin',
    items: [
      { to: '/admin', label: 'Console Overview', icon: 'dashboard', end: true },
      { to: '/admin/audit', label: 'Security & Audit Logs', icon: 'history' },
      { to: '/organizer', label: 'Organizer View', icon: 'storefront', end: true },
      { to: '/events', label: 'Event Catalogue', icon: 'event' },
    ],
  },
};

export function DashboardShell({
  portal,
  title,
  actions,
  children,
}: {
  portal: PortalKind;
  title: string;
  actions?: ReactNode;
  children: ReactNode;
}) {
  const { isAuthenticated, userName, signIn, signOut } = useAuth();
  const [mobileOpen, setMobileOpen] = useState(false);
  const config = PORTAL_CONFIG[portal];

  const initials =
    userName
      .split(/[.\s_-]+/)
      .filter(Boolean)
      .slice(0, 2)
      .map((part) => part[0]?.toUpperCase() ?? '')
      .join('') || 'TF';

  const navClass = ({ isActive }: { isActive: boolean }) =>
    `group relative flex items-center justify-between gap-2 px-3 py-2.5 rounded-lg font-label text-label-md transition-colors duration-state-change ${
      isActive
        ? 'bg-electric-blue text-light-on-primary shadow-brand'
        : 'text-dark-on-surface-variant hover:bg-white/[0.07] hover:text-light-inverse-on-surface'
    }`;

  return (
    <div className="min-h-screen flex bg-light-background text-light-on-surface font-body">
      {/* Desktop Persistent Sidebar */}
      <aside className="hidden lg:flex lg:flex-col w-64 shrink-0 sticky top-3 h-[calc(100vh-1.5rem)] m-3 rounded-2xl bg-gradient-to-b from-midnight-navy to-deep-navy text-light-inverse-on-surface border border-white/10 shadow-elevated justify-between p-5 z-30">
        <div className="flex flex-col gap-7">
          <Link to="/" className="flex items-center gap-2.5 rounded-lg focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-electric-blue">
            <img src="/logo-ticket.png" alt="" aria-hidden="true" className="w-9 h-9 object-contain shrink-0" />
            <div className="flex flex-col">
              <span className="font-headline text-title-md text-light-inverse-on-surface leading-tight">TicketFlow</span>
              <span className="font-label text-label-sm text-dark-on-surface-variant">{config.subtitle}</span>
            </div>
          </Link>

          <nav aria-label={`${portal} navigation`} className="flex flex-col gap-1">
            {config.items.map((item) => (
              <NavLink key={item.to} to={item.to} end={item.end} className={navClass}>
                <span className="flex items-center gap-3">
                  <span className="material-symbols-outlined text-[18px]" aria-hidden="true">
                    {item.icon}
                  </span>
                  <span>{item.label}</span>
                </span>
                {item.badge && (
                  <span className="px-2 py-0.5 rounded-full bg-white/15 text-light-inverse-on-surface font-label text-label-sm tabular-nums">
                    {item.badge}
                  </span>
                )}
              </NavLink>
            ))}
          </nav>
        </div>

        <div className="pt-4 border-t border-white/10 flex flex-col gap-3">
          <div className="flex items-center gap-3">
            <div className="w-9 h-9 rounded-full bg-brand-gradient text-light-on-primary flex items-center justify-center font-label text-label-md shrink-0 shadow-brand">
              {initials}
            </div>
            <div className="flex flex-col min-w-0">
              <span className="font-label text-label-md text-light-inverse-on-surface truncate">{userName}</span>
              <span className="font-body text-body-sm text-dark-on-surface-variant truncate">{config.roleHint}</span>
            </div>
          </div>

          {isAuthenticated ? (
            <button
              type="button"
              onClick={() => void signOut()}
              className="w-full py-2 px-3 rounded bg-white/10 hover:bg-white/15 text-light-inverse-on-surface font-label text-label-md flex items-center justify-center gap-2 transition-colors"
            >
              <span className="material-symbols-outlined text-[18px]" aria-hidden="true">
                logout
              </span>
              <span>Sign out</span>
            </button>
          ) : (
            <button
              type="button"
              onClick={() => void signIn()}
              className="w-full py-2 px-3 rounded-lg bg-electric-blue hover:brightness-110 text-light-on-primary font-label text-label-md flex items-center justify-center gap-2 shadow-brand transition duration-state-change"
            >
              <span className="material-symbols-outlined text-[18px]" aria-hidden="true">
                login
              </span>
              <span>Sign in (PKCE)</span>
            </button>
          )}
        </div>
      </aside>

      {/* Main Workspace */}
      <div className="flex-1 flex flex-col min-w-0">
        <header className="sticky top-0 z-20 bg-light-surface/90 backdrop-blur-md border-b border-light-outline-variant px-gutter-md lg:px-gutter-xl h-16 flex items-center justify-between gap-3">
          <div className="flex items-center gap-3 min-w-0">
            <button
              type="button"
              onClick={() => setMobileOpen((prev) => !prev)}
              aria-label="Toggle navigation menu"
              className="lg:hidden w-10 h-10 rounded border border-light-outline-variant flex items-center justify-center text-light-on-surface"
            >
              <span className="material-symbols-outlined text-[20px]" aria-hidden="true">
                {mobileOpen ? 'close' : 'menu'}
              </span>
            </button>
            <h1 className="font-headline text-title-lg md:text-headline-md text-light-on-surface truncate">{title}</h1>
          </div>
          <div className="flex items-center gap-2 sm:gap-3 shrink-0">
            {actions}
            {!isAuthenticated && (
              <button
                type="button"
                onClick={() => void signIn()}
                className="lg:hidden px-3 py-2 rounded-lg bg-electric-blue text-light-on-primary font-label text-label-md shadow-brand"
              >
                Sign in
              </button>
            )}
          </div>
        </header>

        {mobileOpen && (
          <nav
            aria-label="Mobile portal navigation"
            className="lg:hidden bg-midnight-navy text-light-inverse-on-surface px-gutter-md py-3 flex flex-col gap-1 border-b border-dark-outline-variant"
          >
            {config.items.map((item) => (
              <NavLink
                key={item.to}
                to={item.to}
                end={item.end}
                onClick={() => setMobileOpen(false)}
                className={navClass}
              >
                <span className="flex items-center gap-3">
                  <span className="material-symbols-outlined text-[18px]" aria-hidden="true">
                    {item.icon}
                  </span>
                  <span>{item.label}</span>
                </span>
              </NavLink>
            ))}
          </nav>
        )}

        <main className="flex-1 p-gutter-md lg:p-gutter-xl max-w-7xl w-full mx-auto flex flex-col gap-6">
          {children}
        </main>
      </div>
    </div>
  );
}
