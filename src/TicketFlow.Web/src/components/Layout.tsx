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
                  className="px-4 py-2 rounded-full font-label text-label-lg text-light-inverse-on-surface hover:bg-white/[0.06] transition-colors"
                >
                  Sign in
                </button>
                <button
                  type="button"
                  onClick={() => void signUp()}
                  className="inline-flex items-center justify-center gap-2 px-4 py-2 rounded-full bg-electric-blue text-light-on-primary font-label text-label-lg shadow-brand hover:brightness-110 transition duration-state-change"
                >
                  Sign up
                </button>
              </>
            )}
          </div>

          {/* Bouton menu mobile */}
          <button
            type="button"
            aria-label={mobileOpen ? 'Close menu' : 'Open menu'}
            aria-expanded={mobileOpen}
            onClick={() => setMobileOpen((v) => !v)}
            className="md:hidden inline-flex items-center justify-center w-10 h-10 rounded-full text-light-inverse-on-surface hover:bg-white/[0.08] transition-colors"
          >
            <span className="material-symbols-outlined" aria-hidden="true">
              {mobileOpen ? 'close' : 'menu'}
            </span>
          </button>
        </div>

        {/* Panneau de navigation mobile */}
        {mobileOpen && (
          <div className="md:hidden border-t border-white/10 bg-midnight-navy/95 backdrop-blur-xl animate-fade-in-up">
            <nav aria-label="Mobile navigation" className="max-w-7xl mx-auto px-gutter-md py-4 flex flex-col gap-1">
              {PRIMARY_NAV.map((item) =>
                item.kind === 'route' ? (
                  <NavLink
                    key={item.label}
                    to={item.to}
                    onClick={() => setMobileOpen(false)}
                    className={({ isActive }) =>
                      `px-3 py-2.5 rounded-lg font-label text-label-lg transition-colors ${
                        isActive
                          ? 'text-light-inverse-on-surface bg-white/[0.08]'
                          : 'text-dark-on-surface-variant hover:bg-white/[0.05]'
                      }`
                    }
                  >
                    {item.label}
                  </NavLink>
                ) : (
                  <a
                    key={item.label}
                    href={item.to}
                    onClick={() => setMobileOpen(false)}
                    className="px-3 py-2.5 rounded-lg font-label text-label-lg text-dark-on-surface-variant hover:bg-white/[0.05] transition-colors"
                  >
                    {item.label}
                  </a>
                ),
              )}

              <div className="h-px bg-white/10 my-3" />

              {isAuthenticated ? (
                <div className="flex flex-col gap-2">
                  <Link
                    to={homeRoute}
                    onClick={() => setMobileOpen(false)}
                    className="inline-flex items-center justify-center gap-1.5 px-4 py-2.5 rounded-full bg-electric-blue text-light-on-primary font-label text-label-lg shadow-brand"
                  >
                    <span className="material-symbols-outlined text-[18px]" aria-hidden="true">
                      dashboard
                    </span>
                    My Portal
                  </Link>
                  <button
                    type="button"
                    onClick={() => {
                      setMobileOpen(false);
                      void signOut();
                    }}
                    className="px-4 py-2.5 rounded-full border border-white/15 text-light-inverse-on-surface font-label text-label-lg"
                  >
                    Sign out
                  </button>
                </div>
              ) : (
                <div className="flex flex-col gap-2">
                  <button
                    type="button"
                    onClick={() => {
                      setMobileOpen(false);
                      void signIn();
                    }}
                    className="px-4 py-2.5 rounded-full border border-white/15 text-light-inverse-on-surface font-label text-label-lg"
                  >
                    Sign in
                  </button>
                  <button
                    type="button"
                    onClick={() => {
                      setMobileOpen(false);
                      void signUp();
                    }}
                    className="px-4 py-2.5 rounded-full bg-electric-blue text-light-on-primary font-label text-label-lg shadow-brand"
                  >
                    Sign up
                  </button>
                </div>
              )}
            </nav>
          </div>
        )}
      </header>

      <main className="flex-1 flex flex-col">{children}</main>

      {/* ── Footer ────────────────────────────────────────────────────────── */}
      <footer className="bg-midnight-navy text-dark-on-surface-variant border-t border-white/10">
        <div className="max-w-7xl mx-auto px-gutter-md lg:px-page-margin py-section-sm">
          <div className="grid grid-cols-1 md:grid-cols-12 gap-10">
            {/* Marque */}
            <div className="md:col-span-5">
              <div className="flex items-center gap-2.5">
                <img src="/logo-ticket.png" alt="" aria-hidden="true" className="w-9 h-9 object-contain" />
                <span className="font-headline text-title-md text-light-inverse-on-surface">
                  TicketFlow <span className="text-dark-secondary">Guardian</span>
                </span>
              </div>
              <p className="mt-4 max-w-sm text-body-md leading-relaxed">
                Event ticketing built on verified trust — server-authoritative pricing, Stripe SAQ-A
                checkout, and passkey-secured rotating QR tickets.
              </p>
            </div>

            {/* Colonnes de liens */}
            <div className="md:col-span-3">
              <h3 className="font-label text-label-md uppercase tracking-wider text-light-inverse-on-surface/70">
                Product
              </h3>
              <ul className="mt-4 space-y-3 text-body-md">
                <li>
                  <Link to="/events" className="hover:text-light-inverse-on-surface transition-colors">
                    Discover events
                  </Link>
                </li>
                <li>
                  <Link
                    to="/events?category=Concerts"
                    className="hover:text-light-inverse-on-surface transition-colors"
                  >
                    Categories
                  </Link>
                </li>
                <li>
                  <Link to="/organizer" className="hover:text-light-inverse-on-surface transition-colors">
                    For organizers
                  </Link>
                </li>
              </ul>
            </div>

            <div className="md:col-span-4">
              <h3 className="font-label text-label-md uppercase tracking-wider text-light-inverse-on-surface/70">
                Security &amp; Trust
              </h3>
              <ul className="mt-4 space-y-3 text-body-md">
                <li>
                  <a href="/#trust-security" className="hover:text-light-inverse-on-surface transition-colors">
                    Guardian security model
                  </a>
                </li>
                <li>
                  <Link to="/admin/audit" className="hover:text-light-inverse-on-surface transition-colors">
                    Hash-chained audit ledger
                  </Link>
                </li>
                <li>
                  <Link to="/security" className="hover:text-light-inverse-on-surface transition-colors">
                    WebAuthn passkeys
                  </Link>
                </li>
              </ul>
            </div>
          </div>

          <div className="mt-10 pt-6 border-t border-white/10 flex flex-col sm:flex-row items-center justify-between gap-4">
            <p className="font-mono text-mono-sm">
              © {new Date().getFullYear()} TicketFlow Guardian. All rights reserved.
            </p>
          </div>
        </div>
      </footer>
    </div>
  );
}
