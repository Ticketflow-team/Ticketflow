import { useMemo, useState } from 'react';
import {
  ArrowRight,
  BarChart3,
  CalendarPlus,
  CheckCircle2,
  Link2,
  ReceiptText,
  Ticket,
  TrendingUp,
  Wallet,
} from 'lucide-react';
import { useStoredState } from '../lib/storage';
import { money, type TicketOrder } from '../lib/format';
import { DEMO_ORG_EVENTS, formatShortDate, type OrgEvent } from '../lib/demo';
import { usePortalOrders } from '../lib/usePortalOrders';
import { DashboardShell } from '../components/DashboardShell';
import type { User } from '../types';

type OrganizerWorkspaceProps = {
  user: User;
  tickets: TicketOrder[];
  notify: (message: string) => void;
};

type RangeKey = '7D' | '30D' | 'Season';

const RANGES: Record<RangeKey, { bars: number[]; labels: string[] }> = {
  '7D': { bars: [42, 55, 48, 66, 61, 78, 88], labels: ['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun'] },
  '30D': { bars: [30, 44, 38, 56, 49, 63, 58, 72, 68, 81, 76, 92], labels: ['W1', '', '', 'W2', '', '', 'W3', '', '', 'W4', '', 'Now'] },
  Season: { bars: [24, 38, 52, 61, 70, 84], labels: ['Oct', 'Nov', 'Dec', 'Jan', 'Feb', 'Now'] },
};

export function OrganizerWorkspace({ user, tickets, notify }: OrganizerWorkspaceProps) {
  const [events] = useStoredState<OrgEvent[]>('tfg_org_events_v1', DEMO_ORG_EVENTS);
  const orders = usePortalOrders(tickets);
  const [range, setRange] = useState<RangeKey>('30D');

  const published = useMemo(() => events.filter((event) => event.status === 'published'), [events]);
  const paidOrders = useMemo(() => orders.filter((order) => order.status === 'paid'), [orders]);

  const revenue = paidOrders.reduce((sum, order) => sum + order.amount, 0);
  const ticketsSold = published.reduce((sum, event) => sum + event.sold, 0);
  const capacity = published.reduce((sum, event) => sum + event.capacity, 0);
  const conversion = capacity > 0 ? Math.round((ticketsSold / capacity) * 1000) / 10 : 0;
  const topEvent = [...published].sort((a, b) => b.sold * b.price - a.sold * a.price)[0];

  async function copyPromo() {
    const link = `${window.location.origin}${window.location.pathname}#/events`;
    try {
      if (navigator.clipboard?.writeText) {
        await navigator.clipboard.writeText(link);
        notify('Public event link copied.');
        return;
      }
    } catch {
      // Clipboard can be blocked; show the link hint below.
    }
    notify('Copy the address bar link to share your catalogue.');
  }

  return (
    <DashboardShell
      role="organizer"
      user={user}
      title="Organizer overview"
      subtitle="Live box office pulse for your events (demo data)."
      actions={
        <>
          <button type="button" className="ws-btn" onClick={copyPromo}>
            <Link2 size={15} aria-hidden="true" />
            Copy promo link
          </button>
          <a href="#/organizer/events/new" className="ws-btn ws-btn--primary">
            <CalendarPlus size={15} aria-hidden="true" />
            Create event
          </a>
        </>
      }
    >
      <div className="ws-grid ws-grid--4">
        <article className="ws-kpi">
          <div className="ws-kpi-top">
            <span className="ws-kpi-label">Gross ticket revenue</span>
            <span className="ws-kpi-icon ws-kpi-icon--teal">
              <Wallet size={18} aria-hidden="true" />
            </span>
          </div>
          <strong className="ws-kpi-value">{money(revenue)}</strong>
          <span className="ws-kpi-foot">
            <span className="ws-delta">
              <TrendingUp size={12} aria-hidden="true" />
              +24.8%
            </span>
            vs last period
          </span>
        </article>

        <article className="ws-kpi">
          <div className="ws-kpi-top">
            <span className="ws-kpi-label">Paid orders</span>
            <span className="ws-kpi-icon">
              <ReceiptText size={18} aria-hidden="true" />
            </span>
          </div>
          <strong className="ws-kpi-value">{paidOrders.length}</strong>
          <span className="ws-kpi-foot">Server-verified payments</span>
        </article>

        <article className="ws-kpi">
          <div className="ws-kpi-top">
            <span className="ws-kpi-label">Active events</span>
            <span className="ws-kpi-icon ws-kpi-icon--violet">
              <Ticket size={18} aria-hidden="true" />
            </span>
          </div>
          <strong className="ws-kpi-value">{published.length}</strong>
          <span className="ws-kpi-foot">{events.length - published.length} draft waiting</span>
        </article>

        <article className="ws-kpi">
          <div className="ws-kpi-top">
            <span className="ws-kpi-label">Checkout conversion</span>
            <span className="ws-kpi-icon ws-kpi-icon--amber">
              <BarChart3 size={18} aria-hidden="true" />
            </span>
          </div>
          <strong className="ws-kpi-value">{conversion}%</strong>
          <span className="ws-kpi-foot">
            {ticketsSold.toLocaleString('en-US')} of {capacity.toLocaleString('en-US')} seats sold
          </span>
        </article>
      </div>

      <div className="ws-grid ws-grid--main">
        <div className="ws-grid">
          <section className="ws-card">
            <div className="ws-card-head">
              <div>
                <h2>Revenue trend</h2>
                <small>{range === 'Season' ? 'Season to date' : range === '7D' ? 'Last 7 days' : 'Last 30 days'} · demo series</small>
              </div>
              <div className="ws-chips" role="group" aria-label="Chart range">
                {(Object.keys(RANGES) as RangeKey[]).map((key) => (
                  <button
                    key={key}
                    type="button"
                    className={`ws-btn ${range === key ? 'ws-btn--primary' : ''}`}
                    aria-pressed={range === key}
                    onClick={() => setRange(key)}
                  >
                    {key}
                  </button>
                ))}
              </div>
            </div>

            <div className="ws-chart" aria-label="Ticket sales chart">
              {RANGES[range].bars.map((height, index) => (
                <span
                  key={index}
                  className={index === RANGES[range].bars.length - 1 ? 'is-current' : ''}
                  style={{ ['--h' as string]: `${height}%` }}
                />
              ))}
            </div>
            <div className="ws-chart-labels" aria-hidden="true">
              {RANGES[range].labels.map((label, index) => (
                <span key={index}>{label}</span>
              ))}
            </div>
            {topEvent && (
              <p className="ws-note" style={{ marginTop: 16 }}>
                <TrendingUp size={15} aria-hidden="true" />
                Best seller: <strong>{topEvent.title}</strong> · {topEvent.sold.toLocaleString('en-US')} of{' '}
                {topEvent.capacity.toLocaleString('en-US')} sold ({Math.round((topEvent.sold / topEvent.capacity) * 100)}%).
              </p>
            )}
          </section>

          <section className="ws-card ws-card--flush">
            <div className="ws-table-card">
              <div className="ws-card-head">
                <h2>Your events</h2>
                <a href="#/organizer/orders" className="text-link">
                  Orders &amp; attendees
                  <ArrowRight size={15} aria-hidden="true" />
                </a>
              </div>
              <div className="ws-table-wrap">
                <table className="ws-table">
                  <thead>
                    <tr>
                      <th>Event</th>
                      <th>Date</th>
                      <th>City</th>
                      <th className="num">From</th>
                      <th className="num">Sold</th>
                      <th>Status</th>
                    </tr>
                  </thead>
                  <tbody>
                    {events.map((event) => (
                      <tr key={event.id}>
                        <td>
                          <strong>{event.title}</strong>
                        </td>
                        <td>{formatShortDate(event.startAt)}</td>
                        <td>{event.city}</td>
                        <td className="num">{money(event.price)}</td>
                        <td className="num">
                          {event.sold.toLocaleString('en-US')} / {event.capacity.toLocaleString('en-US')}
                        </td>
                        <td>
                          <span className={`pill-status ${event.status === 'published' ? 'pill-status--paid' : 'pill-status--neutral'}`}>
                            {event.status === 'published' ? 'Published' : 'Draft'}
                          </span>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
          </section>
        </div>

        <aside className="ws-grid">
          <section className="ws-card">
            <div className="ws-card-head">
              <h2>Event performance</h2>
              <small>Capacity filled</small>
            </div>
            <div className="ws-progress-list">
              {published.slice(0, 5).map((event) => {
                const pct = Math.min(100, Math.round((event.sold / event.capacity) * 100));
                return (
                  <div className="ws-progress-row" key={event.id}>
                    <div className="ws-progress-row-head">
                      <strong>{event.title}</strong>
                      <span>{pct}%</span>
                    </div>
                    <div className="ws-progress">
                      <span style={{ width: `${pct}%` }} />
                    </div>
                    <small style={{ color: 'var(--muted)', fontSize: '.72rem' }}>
                      {event.sold.toLocaleString('en-US')} sold · est. {money(event.sold * event.price)}
                    </small>
                  </div>
                );
              })}
            </div>
          </section>

          <section className="ws-card">
            <div className="ws-card-head">
              <h2>Next steps</h2>
            </div>
            <div className="ws-list">
              <a className="ws-list-item" href="#/organizer/events/new">
                <span className="ws-kpi-icon">
                  <CalendarPlus size={18} aria-hidden="true" />
                </span>
                <div className="ws-list-item-info">
                  <strong>Publish a new event</strong>
                  <small>Add tiers, venue and start time in under two minutes.</small>
                </div>
                <ArrowRight size={16} aria-hidden="true" />
              </a>
              <a className="ws-list-item" href="#/organizer/orders">
                <span className="ws-kpi-icon ws-kpi-icon--teal">
                  <CheckCircle2 size={18} aria-hidden="true" />
                </span>
                <div className="ws-list-item-info">
                  <strong>Reconcile orders</strong>
                  <small>Search attendees, check status and export CSV.</small>
                </div>
                <ArrowRight size={16} aria-hidden="true" />
              </a>
            </div>
          </section>
        </aside>
      </div>
    </DashboardShell>
  );
}
