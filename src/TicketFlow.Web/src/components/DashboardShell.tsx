import { useState, type ReactNode } from 'react';
import {
  BarChart3,
  CalendarPlus,
  Compass,
  Home,
  LayoutDashboard,
  Menu,
  ReceiptText,
  ScanLine,
  Settings2,
  ShieldCheck,
  Ticket,
  Users,
  X,
} from 'lucide-react';
import type { Role, User } from '../types';
import { ROLE_LABEL } from '../lib/roles';
import { useHashRoute } from '../lib/useHashRoute';

type NavItem = {
  href: string;
  label: string;
  icon: typeof Home;
  match?: (path: string, raw: string) => boolean;
};

const CUSTOMER_NAV: NavItem[] = [
  { href: '#/dashboard', label: 'My tickets', icon: Ticket, match: (path) => path === '/dashboard' },
  { href: '#/events', label: 'Explore events', icon: Compass, match: (path) => path === '/events' },
  { href: '#/account', label: 'My account', icon: Settings2, match: (path) => path === '/account' },
  { href: '#/security', label: 'Security & passkeys', icon: ShieldCheck, match: (path) => path === '/security' },
  { href: '#/', label: 'Public landing', icon: Home, match: (path) => path === '/' },
];

const ORGANIZER_NAV: NavItem[] = [
  { href: '#/organizer', label: 'Overview', icon: LayoutDashboard, match: (path) => path === '/organizer' },
  { href: '#/organizer/events/new', label: 'Create event', icon: CalendarPlus, match: (path) => path === '/organizer/events/new' },
  { href: '#/organizer/orders', label: 'Orders & attendees', icon: ReceiptText, match: (path) => path === '/organizer/orders' },
  { href: '#/events', label: 'Public catalogue', icon: Compass, match: (path) => path === '/events' },
  { href: '#/dashboard', label: 'Customer portal', icon: Ticket, match: (path) => path === '/dashboard' },
];

const ADMIN_NAV: NavItem[] = [
  { href: '#/admin', label: 'Console overview', icon: LayoutDashboard, match: (path) => path === '/admin' },
  { href: '#/admin/audit', label: 'Security & audit logs', icon: ShieldCheck, match: (path) => path === '/admin/audit' },
  { href: '#/organizer', label: 'Organizer view', icon: BarChart3, match: (path) => path === '/organizer' },
  { href: '#/events', label: 'Event catalogue', icon: Compass, match: (path) => path === '/events' },
  { href: '#/dashboard', label: 'Customer portal', icon: Ticket, match: (path) => path === '/dashboard' },
];

const CONTROLLER_NAV: NavItem[] = [
  { href: '#/tickets/validate', label: 'Gate validation', icon: ScanLine, match: (path) => path === '/tickets/validate' },
  { href: '#/', label: 'Public landing', icon: Home, match: (path) => path === '/' },
];

const NAV_BY_ROLE: Record<'customer' | 'organizer' | 'admin' | 'controller', NavItem[]> = {
  customer: CUSTOMER_NAV,
  organizer: ORGANIZER_NAV,
  admin: ADMIN_NAV,
  controller: CONTROLLER_NAV,
};

type DashboardShellProps = {
  role: Extract<Role, 'customer' | 'organizer' | 'admin' | 'controller'>;
  user: User;
  title: string;
  subtitle?: string;
  actions?: ReactNode;
  children: ReactNode;
};

export function DashboardShell({ role, user, title, subtitle, actions, children }: DashboardShellProps) {
  const [open, setOpen] = useState(false);
  const route = useHashRoute();
  const items = NAV_BY_ROLE[role];

  const initials =
    user.name
      .split(' ')
      .filter(Boolean)
      .slice(0, 2)
      .map((part) => part[0]?.toUpperCase() ?? '')
      .join('') || 'G';

  return (
    <div className="ws-shell">
      {open && <button type="button" className="ws-backdrop" aria-label="Close navigation" onClick={() => setOpen(false)} />}

      <aside className={`ws-side ${open ? 'is-open' : ''}`} aria-label="Workspace navigation">
        <div className="ws-side-head">
          <img src="/logo-ticket.png" alt="" aria-hidden="true" width={32} height={32} style={{ objectFit: 'contain' }} />
          <div>
            <strong>{ROLE_LABEL[role]} portal</strong>
            <small>TicketFlow Guardian</small>
          </div>
          <button type="button" className="ws-side-close" onClick={() => setOpen(false)} aria-label="Close navigation">
            <X size={18} aria-hidden="true" />
          </button>
        </div>

        <nav className="ws-nav">
          {items.map((item) => {
            const Icon = item.icon;
            const active = item.match ? item.match(route.path, route.raw) : route.path === item.href.replace('#', '');
            return (
              <a
                key={item.href + item.label}
                href={item.href}
                className={active ? 'is-active' : ''}
                aria-current={active ? 'page' : undefined}
                onClick={() => setOpen(false)}
              >
                <Icon size={17} aria-hidden="true" />
                {item.label}
              </a>
            );
          })}
        </nav>

        <div className="ws-side-foot">
          <div className="ws-side-user">
            <span className="ws-avatar">{initials}</span>
            <div>
              <strong>{user.name}</strong>
              <small>{user.email}</small>
            </div>
          </div>
          <p className="ws-side-note">
            <Users size={13} aria-hidden="true" />
            {role === 'admin' ? 'Server-authoritative console · demo data' : 'Portal preview · demo data'}
          </p>
        </div>
      </aside>

      <div className="ws-main">
        <div className="ws-topbar">
          <button type="button" className="ws-menu-btn" onClick={() => setOpen(true)} aria-label="Open navigation">
            <Menu size={20} aria-hidden="true" />
          </button>
          <div className="ws-title">
            <h1>{title}</h1>
            {subtitle && <p>{subtitle}</p>}
          </div>
          {actions && <div className="ws-topbar-actions">{actions}</div>}
        </div>
        <div className="ws-content">{children}</div>
      </div>
    </div>
  );
}
