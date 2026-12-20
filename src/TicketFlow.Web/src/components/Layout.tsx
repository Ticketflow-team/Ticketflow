import { Link, NavLink } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext';
import type { ReactNode } from 'react';

export function Layout({ children }: { children: ReactNode }) {
  const { isAuthenticated, userName, signIn, signOut } = useAuth();

  const navLinkClass = ({ isActive }: { isActive: boolean }) =>
    `font-label text-label-lg transition-colors duration-state-change ${
      isActive ? 'text-dark-primary' : 'text-dark-on-surface-variant hover:text-light-inverse-on-surface'
    }`;

  return (
    <div className="min-h-screen flex flex-col bg-light-background text-light-on-surface font-body">
      <header className="bg-midnight-navy/[0.92] backdrop-blur-xl text-light-inverse-on-surface border-b border-white/10 sticky top-0 z-30">
        <div className="max-w-7xl mx-auto px-gutter-md lg:px-page-margin h-16 flex items-center justify-between gap-6">
          <Link
            to="/"
            className="flex items-center gap-2.5 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-electric-blue rounded"
          >
            <div className="w-8 h-8 rounded bg-electric-blue flex items-center justify-center text-light-on-primary">
              <span className="material-symbols-outlined text-[20px]" aria-hidden="true">
                verified_user
              </span>
            </div>
            <span className="font-headline text-title-md text-light-inverse-on-surface">
              TicketFlow Guardian
            </span>
          </Link>

          <nav aria-label="Primary navigation" className="hidden md:flex items-center gap-6">
            <NavLink to="/events" className={navLinkClass}>
              Discover
            </NavLink>
            <NavLink to="/dashboard" className={navLinkClass}>
              My Tickets
            </NavLink>
            <NavLink to="/organizer" className={navLinkClass}>
              Organizer
            </NavLink>
            <NavLink to="/admin" className={navLinkClass}>
              Admin
            </NavLink>
            <NavLink to="/security" className={navLinkClass}>
              Passkeys
            </NavLink>
          </nav>

          <div className="flex items-center gap-3">
            {isAuthenticated ? (
              <>
                <span className="hidden sm:inline font-mono text-mono-sm text-dark-secondary">
                  {userName}
                </span>
                <button
                  type="button"
                  onClick={() => void signOut()}
                  className="px-4 py-2 rounded bg-dark-surface-container text-light-inverse-on-surface font-label text-label-lg hover:bg-dark-surface-bright transition-colors"
                >
                  Sign out
                </button>
              </>
            ) : (
              <>
                <button
                  type="button"
                  onClick={() => void signIn()}
                  className="hidden sm:inline-flex items-center justify-center px-4 py-2 rounded font-label text-label-lg text-light-inverse-on-surface hover:bg-dark-surface-container transition-colors"
                >
                  Sign in (PKCE)
                </button>
                <Link
                  to="/events"
                  className="inline-flex items-center justify-center gap-2 px-4 py-2 rounded bg-electric-blue text-light-on-primary font-label text-label-lg hover:opacity-90 transition-opacity"
                >
                  Explore events
                </Link>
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
