import { useCallback, useEffect, useRef, useState, type ReactNode } from 'react';
import { CheckCircle2, X } from 'lucide-react';
import { Header } from './components/Header';
import { Footer } from './components/Footer';
import { AuthModal } from './components/AuthModal';
import { AuthGate } from './components/AuthGate';
import { ChatWidget } from './components/ChatWidget';
import { CheckoutDrawer } from './components/CheckoutDrawer';
import { Home } from './pages/Home';
import { Discover } from './pages/Discover';
import { EventDetail } from './pages/EventDetail';
import { Tickets } from './pages/Tickets';
import { Organizers } from './pages/Organizers';
import { Dashboard } from './pages/Dashboard';
import { TicketPass } from './pages/TicketPass';
import { Account } from './pages/Account';
import { Security } from './pages/Security';
import { OrganizerWorkspace } from './pages/OrganizerWorkspace';
import { OrganizerEventNew } from './pages/OrganizerEventNew';
import { OrganizerOrders } from './pages/OrganizerOrders';
import { AdminConsole } from './pages/AdminConsole';
import { AdminAudit } from './pages/AdminAudit';
import { ValidateTicket } from './pages/ValidateTicket';
import { findEventBySlug } from './data/events';
import { MAX_PER_ORDER, clamp, getTier, type CartItem, type TicketOrder } from './lib/format';
import { useStoredState } from './lib/storage';
import { navigate, useHashRoute } from './lib/useHashRoute';
import {
  completeKeycloakLogin,
  getKeycloakUser,
  isKeycloakEnabled,
  restoreKeycloakUser,
  signOutKeycloak,
  startKeycloakLogin,
} from './lib/keycloak';
import { canAccess, homeRouteFor } from './lib/roles';
import type { AuthMode, User } from './types';

type DrawerState = {
  open: boolean;
  startAt: 'bag' | 'checkout';
};

function NotFound() {
  return (
    <section className="not-found">
      <div className="container not-found-inner">
        <span className="not-found-code" aria-hidden="true">
          404
        </span>
        <h1>This page took a wrong turn.</h1>
        <p>The link may be old, or the page may have moved. Let&apos;s get you back to the good stuff.</p>
        <div className="empty-actions">
          <a href="#/" className="btn btn-primary btn-lg">
            Back to home
          </a>
          <a href="#/events" className="btn btn-ghost btn-lg">
            Discover events
          </a>
        </div>
      </div>
    </section>
  );
}

function Forbidden({ user }: { user: User }) {
  const portal = homeRouteFor(user);
  return (
    <section className="not-found">
      <div className="container not-found-inner">
        <span className="not-found-code" aria-hidden="true">
          403
        </span>
        <h1>This workspace is not for your role.</h1>
        <p>Your account does not have access to this page. Open your own portal to continue.</p>
        <div className="empty-actions">
          <a href={`#${portal}`} className="btn btn-primary btn-lg">
            Open my portal
          </a>
          <a href="#/" className="btn btn-ghost btn-lg">
            Back to home
          </a>
        </div>
      </div>
    </section>
  );
}

export default function App() {
  const route = useHashRoute();

  const [savedIds, setSavedIds] = useStoredState<string[]>('tfg_saved_v1', []);
  const [cart, setCart] = useStoredState<CartItem[]>('tfg_cart_v1', []);
  const [promo, setPromo] = useStoredState<string | null>('tfg_promo_v1', null);
  const [previewUser, setPreviewUser] = useStoredState<User | null>('tfg_user_v1', null);
  const [keycloakUser, setKeycloakUser] = useState<User | null>(() => (isKeycloakEnabled() ? getKeycloakUser() : null));
  const [tickets, setTickets] = useStoredState<TicketOrder[]>('tfg_tickets_v1', []);

  const user = isKeycloakEnabled() ? keycloakUser : previewUser;

  const [authMode, setAuthMode] = useState<AuthMode | null>(null);
  const [authNotice, setAuthNotice] = useState<string | undefined>(undefined);
  const [pendingSave, setPendingSave] = useState<string | null>(null);
  const [drawer, setDrawer] = useState<DrawerState>({ open: false, startAt: 'bag' });
  const [toast, setToast] = useState<{ id: number; message: string } | null>(null);
  const toastTimer = useRef<number | null>(null);

  const notify = useCallback((message: string) => {
    setToast({ id: Date.now(), message });
    if (toastTimer.current !== null) window.clearTimeout(toastTimer.current);
    toastTimer.current = window.setTimeout(() => setToast(null), 3200);
  }, []);

  useEffect(
    () => () => {
      if (toastTimer.current !== null) window.clearTimeout(toastTimer.current);
    },
    [],
  );

  useEffect(() => {
    window.scrollTo(0, 0);
  }, [route.raw]);

  useEffect(() => {
    if (!isKeycloakEnabled()) return;
    let cancelled = false;
    (async () => {
      try {
        const callbackSession = await completeKeycloakLogin();
        if (cancelled) return;
        if (callbackSession) {
          const nextUser = getKeycloakUser();
          setKeycloakUser(nextUser);
          if (nextUser) notify(`Welcome, ${nextUser.name.split(' ')[0]}! You are signed in with Keycloak.`);
          return;
        }
        const restored = await restoreKeycloakUser();
        if (!cancelled) setKeycloakUser(restored);
      } catch (error) {
        if (!cancelled) notify(error instanceof Error ? error.message : 'Keycloak sign-in failed. Please try again.');
      }
    })();
    return () => {
      cancelled = true;
    };
  }, [notify]);

  const closeAuth = useCallback(() => {
    setAuthMode(null);
    setAuthNotice(undefined);
    setPendingSave(null);
  }, []);

  const closeDrawer = useCallback(() => setDrawer({ open: false, startAt: 'bag' }), []);

  const openAuth = useCallback(
    (mode: AuthMode) => {
      if (isKeycloakEnabled()) {
        startKeycloakLogin(mode).catch((error: unknown) => {
          notify(error instanceof Error ? error.message : 'Keycloak sign-in could not start.');
        });
        return;
      }
      setAuthNotice(undefined);
      setAuthMode(mode);
    },
    [notify],
  );

  const toggleSave = useCallback(
    (eventId: string) => {
      if (!user) {
        if (isKeycloakEnabled()) {
          notify('Sign in to save events to your account.');
          startKeycloakLogin('signin').catch((error: unknown) => {
            notify(error instanceof Error ? error.message : 'Keycloak sign-in could not start.');
          });
          return;
        }
        setPendingSave(eventId);
        setAuthNotice('Sign in to save events to your account.');
        setAuthMode('signin');
        return;
      }
      const isSaved = savedIds.includes(eventId);
      setSavedIds(isSaved ? savedIds.filter((id) => id !== eventId) : [...savedIds, eventId]);
      notify(isSaved ? 'Removed from saved events.' : 'Saved to your list.');
    },
    [notify, savedIds, setSavedIds, user],
  );

  const goToDiscover = useCallback((query = '', category = 'All') => {
    const params = new URLSearchParams();
    const trimmed = query.trim();
    if (trimmed) params.set('q', trimmed);
    if (category && category !== 'All') params.set('category', category);
    const search = params.toString();
    navigate(`/events${search ? `?${search}` : ''}`);
  }, []);

  const addToBag = useCallback(
    (eventId: string, tierId: string, qty: number, goToCheckout: boolean) => {
      const tier = getTier(eventId, tierId);
      if (!tier) return;
      const maxQty = Math.max(1, Math.min(MAX_PER_ORDER, tier.capacityLeft));

      setCart((previous) => {
        const index = previous.findIndex((item) => item.eventId === eventId && item.tierId === tierId);
        if (index === -1) {
          return [...previous, { eventId, tierId, qty: clamp(qty, 1, maxQty) }];
        }
        const next = previous.map((item, itemIndex) =>
          itemIndex === index ? { ...item, qty: clamp(item.qty + qty, 1, maxQty) } : item,
        );
        return next;
      });

      if (goToCheckout) {
        setDrawer({ open: true, startAt: 'checkout' });
      }
    },
    [setCart],
  );

  const changeQty = useCallback(
    (eventId: string, tierId: string, qty: number) => {
      const tier = getTier(eventId, tierId);
      if (!tier) return;
      if (qty < 1) {
        setCart((previous) => previous.filter((item) => !(item.eventId === eventId && item.tierId === tierId)));
        return;
      }
      const maxQty = Math.max(1, Math.min(MAX_PER_ORDER, tier.capacityLeft));
      setCart((previous) =>
        previous.map((item) =>
          item.eventId === eventId && item.tierId === tierId ? { ...item, qty: clamp(qty, 1, maxQty) } : item,
        ),
      );
    },
    [setCart],
  );

  const removeItem = useCallback(
    (eventId: string, tierId: string) => {
      setCart((previous) => previous.filter((item) => !(item.eventId === eventId && item.tierId === tierId)));
      notify('Ticket removed from your bag.');
    },
    [notify, setCart],
  );

  const applyPromo = useCallback(
    (code: string | null) => {
      setPromo(code);
    },
    [setPromo],
  );

  const completeOrder = useCallback(
    (order: TicketOrder) => {
      setTickets((previous) => [order, ...previous]);
      setCart([]);
      setPromo(null);
      notify('Order confirmed. Your demo passes are in your wallet.');
    },
    [notify, setCart, setPromo, setTickets],
  );

  const viewTicketsFromDrawer = useCallback(() => {
    closeDrawer();
    const target = user ? '/dashboard' : '/tickets';
    navigate(target);
  }, [closeDrawer, user]);

  const browseFromDrawer = useCallback(() => {
    closeDrawer();
    navigate('/events');
  }, [closeDrawer]);

  const handleAuthenticate = useCallback(
    (nextUser: User) => {
      setPreviewUser(nextUser);
      setAuthMode(null);
      setAuthNotice(undefined);
      if (pendingSave && !savedIds.includes(pendingSave)) {
        setSavedIds([...savedIds, pendingSave]);
        notify('Signed in. Event saved to your list.');
      } else {
        notify(`Welcome, ${nextUser.name.split(' ')[0]}! You are signed in.`);
      }
      setPendingSave(null);
    },
    [notify, pendingSave, savedIds, setPreviewUser, setSavedIds],
  );

  const handleSignOut = useCallback(() => {
    if (isKeycloakEnabled()) {
      signOutKeycloak();
      return;
    }
    setPreviewUser(null);
    notify('You are signed out. Your saved events stay on this device.');
    navigate('/');
  }, [notify, setPreviewUser]);

  const openBag = useCallback(() => setDrawer({ open: true, startAt: 'bag' }), []);

  const cartTotal = cart.reduce((sum, item) => sum + item.qty, 0);

  const gate = (purpose: string, description: string, suggestedRole?: User['roles']) => (
    <AuthGate
      purpose={purpose}
      description={description}
      suggestedRole={
        suggestedRole?.includes('organizer')
          ? 'organizer'
          : suggestedRole?.includes('admin')
            ? 'admin'
            : suggestedRole?.includes('controller')
              ? 'controller'
              : 'customer'
      }
      onSignIn={openAuth}
      onPreviewSignIn={handleAuthenticate}
    />
  );

  const path = route.path;
  let page: ReactNode;

  if (path === '/') {
    page = <Home savedIds={savedIds} onToggleSave={toggleSave} onSearch={goToDiscover} />;
  } else if (path === '/events') {
    page = (
      <Discover
        key={route.raw}
        initialQuery={route.query.get('q') ?? ''}
        initialCategory={route.query.get('category') ?? 'All'}
        savedIds={savedIds}
        onToggleSave={toggleSave}
      />
    );
  } else if (path.startsWith('/events/')) {
    const slug = decodeURIComponent(path.slice('/events/'.length));
    const event = findEventBySlug(slug);
    page = event ? (
      <EventDetail
        key={event.id}
        event={event}
        savedIds={savedIds}
        onToggleSave={toggleSave}
        onAddToBag={addToBag}
        notify={notify}
      />
    ) : (
      <NotFound />
    );
  } else if (path === '/organizers') {
    page = <Organizers notify={notify} />;
  } else if (path === '/dashboard') {
    page = !user
      ? gate('Customer portal', 'Sign in to see your passes, orders and saved events in one place.')
      : <Dashboard user={user} tickets={tickets} savedIds={savedIds} notify={notify} />;
  } else if (path === '/tickets') {
    page = !user ? (
      gate('Your wallet', 'Sign in to open your tickets and saved events.')
    ) : (
      <Tickets
        key={route.raw}
        tickets={tickets}
        savedIds={savedIds}
        initialTab={route.query.get('tab') === 'saved' ? 'saved' : 'upcoming'}
        onToggleSave={toggleSave}
      />
    );
  } else if (path === '/tickets/validate') {
    if (!user) page = gate('Gate validation', 'Sign in with a gate controller account to validate passes.', ['controller']);
    else if (!canAccess(user, ['controller', 'admin'])) page = <Forbidden user={user} />;
    else page = <ValidateTicket user={user} notify={notify} />;
  } else if (path.startsWith('/tickets/')) {
    page = !user ? (
      gate('Entry pass', 'Sign in to open your live entry pass.')
    ) : (
      <TicketPass key={route.raw} user={user} tickets={tickets} notify={notify} />
    );
  } else if (path === '/account') {
    page = !user ? (
      gate('My account', 'Sign in to view and update your profile and preferences.')
    ) : (
      <Account key={user.email} user={user} tickets={tickets} notify={notify} />
    );
  } else if (path === '/security') {
    page = !user ? (
      gate('Account security', 'Sign in to manage passkeys, authenticator codes and sessions.')
    ) : (
      <Security user={user} notify={notify} onSignOut={handleSignOut} />
    );
  } else if (path === '/organizer') {
    if (!user) page = gate('Organizer workspace', 'Sign in with an organizer account to open your sales dashboard.', ['organizer']);
    else if (!canAccess(user, ['organizer', 'admin'])) page = <Forbidden user={user} />;
    else page = <OrganizerWorkspace user={user} tickets={tickets} notify={notify} />;
  } else if (path === '/organizer/events/new') {
    if (!user) page = gate('Organizer workspace', 'Sign in with an organizer account to create an event.', ['organizer']);
    else if (!canAccess(user, ['organizer', 'admin'])) page = <Forbidden user={user} />;
    else page = <OrganizerEventNew user={user} notify={notify} />;
  } else if (path === '/organizer/orders') {
    if (!user) page = gate('Organizer workspace', 'Sign in with an organizer account to manage orders.', ['organizer']);
    else if (!canAccess(user, ['organizer', 'admin'])) page = <Forbidden user={user} />;
    else page = <OrganizerOrders user={user} tickets={tickets} notify={notify} />;
  } else if (path === '/admin') {
    if (!user) page = gate('Admin console', 'Sign in with an administrator account to open the control center.', ['admin']);
    else if (!canAccess(user, ['admin'])) page = <Forbidden user={user} />;
    else page = <AdminConsole user={user} tickets={tickets} notify={notify} />;
  } else if (path === '/admin/audit') {
    if (!user) page = gate('Admin console', 'Sign in with an administrator account to review the audit log.', ['admin']);
    else if (!canAccess(user, ['admin'])) page = <Forbidden user={user} />;
    else page = <AdminAudit user={user} notify={notify} />;
  } else {
    page = <NotFound />;
  }

  return (
    <div className="app">
      <button
        type="button"
        className="skip-link"
        onClick={() => {
          const main = document.getElementById('main-content');
          main?.focus();
          main?.scrollIntoView();
        }}
      >
        Skip to content
      </button>

      <Header
        route={route}
        user={user}
        cartTotal={cartTotal}
        savedCount={savedIds.length}
        onOpenAuth={openAuth}
        onOpenBag={openBag}
        onSignOut={handleSignOut}
      />

      <main id="main-content" tabIndex={-1}>
        {page}
      </main>

      <Footer notify={notify} />

      {authMode && !isKeycloakEnabled() && (
        <AuthModal
          initialMode={authMode}
          notice={authNotice}
          onClose={closeAuth}
          onAuthenticate={handleAuthenticate}
        />
      )}

      {drawer.open && (
        <CheckoutDrawer
          key={drawer.startAt}
          initialStep={drawer.startAt}
          items={cart}
          promo={promo}
          user={user}
          onClose={closeDrawer}
          onChangeQty={changeQty}
          onRemove={removeItem}
          onApplyPromo={applyPromo}
          onComplete={completeOrder}
          onViewTickets={viewTicketsFromDrawer}
          onBrowse={browseFromDrawer}
          notify={notify}
        />
      )}

      {user && <ChatWidget key={user.email} user={user} />}

      {toast && (
        <div key={toast.id} className="toast" role="status" aria-live="polite">
          <span className="toast-icon">
            <CheckCircle2 size={17} aria-hidden="true" />
          </span>
          <span>{toast.message}</span>
          <button type="button" onClick={() => setToast(null)} aria-label="Dismiss notification">
            <X size={15} aria-hidden="true" />
          </button>
        </div>
      )}
    </div>
  );
}
