import { useEffect, useState } from 'react';
import { ChevronDown, Menu, ShieldCheck, ShoppingBag, X } from 'lucide-react';
import { CATEGORIES } from '../data/events';
import { CATEGORY_META } from '../lib/categories';
import { homeRouteFor, primaryRole, ROLE_LABEL } from '../lib/roles';
import type { Route } from '../lib/useHashRoute';
import type { AuthMode, User } from '../types';
import { Logo } from './Logo';

type HeaderProps = {
  route: Route;
  user: User | null;
  cartTotal: number;
  savedCount: number;
  onOpenAuth: (mode: AuthMode) => void;
  onOpenBag: () => void;
  onSignOut: () => void;
};

function initialsOf(name: string): string {
  return (
    name
      .split(' ')
      .filter(Boolean)
      .slice(0, 2)
      .map((part) => part[0]?.toUpperCase() ?? '')
      .join('') || 'G'
  );
}

export function Header({
  route,
  user,
  cartTotal,
  savedCount: _savedCount,
  onOpenAuth,
  onOpenBag,
  onSignOut,
}: HeaderProps) {
  const [menuOpen, setMenuOpen] = useState(false);
  const [catOpen, setCatOpen] = useState(false);

  const activeCategory = route.query.get('category');
  const isDiscover = route.path === '/events' && !activeCategory;
  const isCategories = route.path === '/events' && Boolean(activeCategory);
  const isTickets = route.path === '/dashboard' || route.path.startsWith('/tickets') || route.path === '/account' || route.path === '/security';
  const isOrganizer = route.path === '/organizers' || route.path.startsWith('/organizer');
  const portalHref = `#${homeRouteFor(user)}`;

  useEffect(() => {
    setMenuOpen(false);
    setCatOpen(false);
  }, [route.raw]);

  useEffect(() => {
    if (!menuOpen && !catOpen) return;
    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        setMenuOpen(false);
        setCatOpen(false);
      }
    };
    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, [menuOpen, catOpen]);

  function openAuth(mode: AuthMode) {
    setMenuOpen(false);
    onOpenAuth(mode);
  }

  function openBag() {
    setMenuOpen(false);
    onOpenBag();
  }

  const firstName = user?.name.split(' ')[0] ?? '';

  return (
    <header className="site-header">
      <div className="container header-inner">
        <Logo theme="dark" />

        <nav className="desktop-nav" aria-label="Main navigation">
          <a
            href="#/events"
            className={`nav-link ${isDiscover ? 'is-active' : ''}`}
            aria-current={isDiscover ? 'page' : undefined}
          >
            Discover events
          </a>

          <div className="nav-dd" onMouseLeave={() => setCatOpen(false)}>
            <button
              type="button"
              className={`nav-link nav-link--button ${isCategories || catOpen ? 'is-active' : ''}`}
              aria-expanded={catOpen}
              aria-haspopup="true"
              onClick={() => setCatOpen((value) => !value)}
            >
              Categories
              <ChevronDown size={15} className={catOpen ? 'chevron-up' : ''} aria-hidden="true" />
            </button>
            {catOpen && (
              <div className="nav-dd-panel">
                {CATEGORIES.map((category) => {
                  const meta = CATEGORY_META[category];
                  const Icon = meta.icon;
                  return (
                    <a
                      key={category}
                      href={`#/events?category=${encodeURIComponent(category)}`}
                      className="nav-dd-item"
                      onClick={() => setCatOpen(false)}
                    >
                      <span className={`nav-dd-icon nav-dd-icon--${meta.slug}`}>
                        <Icon size={18} aria-hidden="true" />
                      </span>
                      <span>
                        <strong>{category}</strong>
                        <small>{meta.blurb}</small>
                      </span>
                    </a>
                  );
                })}
              </div>
            )}
          </div>

          <a
            href="#/dashboard"
            className={`nav-link ${isTickets ? 'is-active' : ''}`}
            aria-current={isTickets ? 'page' : undefined}
          >
            My tickets
          </a>
          <a
            href="#/organizers"
            className={`nav-link ${isOrganizer ? 'is-active' : ''}`}
            aria-current={isOrganizer ? 'page' : undefined}
          >
            For organizers
          </a>
        </nav>

        <div className="header-actions">
          <button type="button" className="bag-btn" onClick={openBag} aria-label={`Open ticket bag, ${cartTotal} tickets`}>
            <ShoppingBag size={18} aria-hidden="true" />
            <span className="bag-btn-label">Bag</span>
            {cartTotal > 0 && <span className="bag-count">{cartTotal > 9 ? '9+' : cartTotal}</span>}
          </button>

          <span className="header-divider" aria-hidden="true" />

          {user ? (
            <>
              <a className="user-chip" href={portalHref} title="Open your portal">
                <span className="avatar">{initialsOf(user.name)}</span>
                <span className="user-chip-name">{firstName}</span>
              </a>
              <a className="header-portal-btn" href={portalHref}>
                <ShieldCheck size={15} aria-hidden="true" />
                My portal
              </a>
              <button type="button" className="header-text-btn" onClick={onSignOut}>
                Sign out
              </button>
            </>
          ) : (
            <>
              <button type="button" className="header-text-btn" onClick={() => openAuth('signin')}>
                Sign in
              </button>
              <button type="button" className="btn btn-primary btn-sm" onClick={() => openAuth('signup')}>
                Sign up
              </button>
            </>
          )}

          <button
            type="button"
            className="menu-toggle"
            aria-label={menuOpen ? 'Close menu' : 'Open menu'}
            aria-expanded={menuOpen}
            aria-controls="mobile-menu"
            onClick={() => setMenuOpen((value) => !value)}
          >
            {menuOpen ? <X size={22} aria-hidden="true" /> : <Menu size={22} aria-hidden="true" />}
          </button>
        </div>
      </div>

      {menuOpen && (
        <div className="mobile-menu" id="mobile-menu">
          <nav className="mobile-nav" aria-label="Mobile navigation">
            <a href="#/events">Discover events</a>
            <a href="#/events?category=Concerts">Concerts</a>
            <a href="#/events?category=Summits">Summits</a>
            <a href="#/events?category=Exhibitions">Exhibitions</a>
            <a href="#/events?category=Workshops">Workshops</a>
            <a href="#/dashboard">My tickets</a>
            <a href="#/tickets?tab=saved">Saved events</a>
            <a href="#/organizers">For organizers</a>
          </nav>
          <div className="mobile-menu-actions">
            {user ? (
              <>
                <a href={portalHref} className="mobile-user">
                  <span className="avatar">{initialsOf(user.name)}</span>
                  <span>
                    <strong>{user.name}</strong>
                    <small>
                      {ROLE_LABEL[primaryRole(user)]} portal
                    </small>
                  </span>
                </a>
                <button type="button" className="btn btn-outline-dark btn-block" onClick={() => { setMenuOpen(false); onSignOut(); }}>
                  Sign out
                </button>
              </>
            ) : (
              <>
                <button type="button" className="btn btn-outline-dark" onClick={() => openAuth('signin')}>
                  Sign in
                </button>
                <button type="button" className="btn btn-primary" onClick={() => openAuth('signup')}>
                  Create account
                </button>
              </>
            )}
          </div>
        </div>
      )}
    </header>
  );
}
