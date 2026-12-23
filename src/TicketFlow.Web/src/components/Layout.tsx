import { useState } from 'react';
import { Link, NavLink } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext';
import type { ReactNode } from 'react';

const PRIMARY_NAV = [
  { label: 'Discover events', to: '/events', kind: 'route' as const },
  { label: 'Categories', to: '/events?category=Concerts', kind: 'link' as const },
  { label: 'Guardian security', to: '/#trust-security', kind: 'anchor' as const },
  { label: 'For organizers', to: '/organizer', kind: 'route' as const },
];

export function Layout({ children }: { children: ReactNode }) {
  const { isAuthenticated, userName, homeRoute, signIn, signUp, signOut } = useAuth();
  const [mobileOpen, setMobileOpen] = useState(false);

  const navLinkClass = ({ isActive }: { isActive: boolean }) =>
    `relative font-label text-label-lg px-3 py-2 rounded-full transition-colors duration-state-change ${
      isActive
        ? 'text-light-inverse-on-surface bg-white/[0.08]'
        : 'text-dark-on-surface-variant hover:text-light-inverse-on-surface hover:bg-white/[0.05]'
    }`;

  const Brand = (
    <Link
      to="/"
      onClick={() => setMobileOpen(false)}
      className="flex items-center gap-2.5 rounded-lg focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-electric-blue focus-visible:ring-offset-2 focus-visible:ring-offset-midnight-navy"
    >
      <img src="/logo-ticket.png" alt="" aria-hidden="true" className="w-9 h-9 object-contain" />
      <span className="font-headline text-title-md leading-none text-light-inverse-on-surface">
        TicketFlow <span className="text-dark-secondary">Guardian</span>
      </span>
    </Link>
  );

  return (
    <div className="min-h-screen flex flex-col bg-light-background text-light-on-surface font-body">
      {/* ── Header / Navbar ───────────────────────────────────────────────── */}
      <header className="bg-midnight-navy/80 backdrop-blur-xl text-light-inverse-on-surface border-b border-white/10 sticky top-0 z-40">
        <div className="max-w-7xl mx-auto px-gutter-md lg:px-page-margin h-16 flex items-center justify-between gap-6">
          {Brand}

          <nav aria-label="Primary navigation" className="hidden md:flex items-center gap-1">
            {PRIMARY_NAV.map((item) =>
              item.kind === 'route' ? (
                <NavLink key={item.label} to={item.to} className={navLinkClass}>
                  {item.label}
                </NavLink>
              ) : (
                <a
                  key={item.label}
                  href={item.to}
                  className="font-label text-label-lg px-3 py-2 rounded-full text-dark-on-surface-variant hover:text-light-inverse-on-surface hover:bg-white/[0.05] transition-colors duration-state-change"
                >
                  {item.label}
                </a>
              ),
            )}
          </nav>

          <div className="hidden md:flex items-center gap-2.5">
            {isAuthenticated ? (
              <>
                <span className="hidden lg:inline font-mono text-mono-sm text-dark-secondary px-2">
                  {userName}
                </span>
                <Link
                  to={homeRoute}
                  className="inline-flex items-center gap-1.5 px-3.5 py-2 rounded-full bg-electric-blue text-light-on-primary font-label text-label-md shadow-brand hover:brightness-110 transition duration-state-change"
                >
                  <span className="material-symbols-outlined text-[16px]" aria-hidden="true">
                    dashboard
                  </span>
                  <span>My Portal</span>
                </Link>
                <button
                  type="button"
                  onClick={() => void signOut()}
                  className="px-4 py-2 rounded-full border border-white/15 text-light-inverse-on-surface font-label text-label-lg hover:bg-white/[0.06] transition-colors"
                >
                  Sign out
                </button>
              </>
            ) : (
              <>
                <button
                  type="button"
                  onClick={() => void signIn()}
                  className="inline-flex items-center justify-center px-4 py-2 rounded font-label text-label-lg text-light-inverse-on-surface hover:bg-dark-surface-container transition-colors"
                >
                  Sign in
                </button>
                <button
                  type="button"
                  onClick={() => void signUp()}
                  className="inline-flex items-center justify-center gap-2 px-4 py-2 rounded bg-electric-blue text-light-on-primary font-label text-label-lg hover:bg-light-primary transition-colors"
                >
                  Sign up
                </button>
              </>
            )}
          </div>
        </div>
      </header>

      <main className="flex-1 flex flex-col">{children}</main>

      <footer className="bg-midnight-navy text-dark-on-surface-variant border-t border-white/10 py-8">
        <div className="max-w-7xl mx-auto px-gutter-md lg:px-page-margin flex flex-col sm:flex-row items-center justify-between gap-4 text-body-sm">
          <div className="flex items-center gap-2">
            <span className="material-symbols-outlined text-success text-[18px]" aria-hidden="true">
              shield_lock
            </span>
            <span>
              TicketFlow Guardian · Strict CSP · SRI SHA-384 · Trusted Types · Stripe SAQ-A · Ed25519 QR
            </span>
          </div>
          <div className="flex items-center gap-4 font-mono text-mono-sm">
            <Link to="/admin/audit" className="hover:text-light-inverse-on-surface">
              Audit Ledger
            </Link>
            <Link to="/security" className="hover:text-light-inverse-on-surface">
              WebAuthn Passkeys
            </Link>
          </div>
        </div>
      </footer>
    </div>
  );
}
