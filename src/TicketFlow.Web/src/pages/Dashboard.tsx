import { useEffect, useMemo, useState } from 'react';
import {
  ArrowRight,
  CalendarDays,
  Clock3,
  Compass,
  Heart,
  MapPin,
  QrCode,
  ReceiptText,
  Send,
  ShieldCheck,
  Ticket,
} from 'lucide-react';
import { EVENTS, findEventById } from '../data/events';
import { money, type TicketOrder } from '../lib/format';
import { formatDateTime } from '../lib/demo';
import { DashboardShell } from '../components/DashboardShell';
import type { User } from '../types';

type DashboardProps = {
  user: User;
  tickets: TicketOrder[];
  savedIds: string[];
  notify: (message: string) => void;
};

type PassLine = {
  passId: string;
  order: TicketOrder | null;
  eventId: string;
  eventTitle: string;
  image: string;
  tierName: string;
  qty: number;
  city: string;
  venue: string;
  dateLabel: string;
  sortDate: string;
  sample?: boolean;
};

const SAMPLE_PASS_ID = 'SAMPLE~layali-gnaoua~standing';

function useCountdown(target: string) {
  const [now, setNow] = useState(() => Date.now());
  useEffect(() => {
    const id = window.setInterval(() => setNow(Date.now()), 1000);
    return () => window.clearInterval(id);
  }, []);
  const diff = Math.max(0, new Date(target).getTime() - now);
  return {
    days: Math.floor(diff / 86_400_000),
    hours: Math.floor((diff / 3_600_000) % 24),
    minutes: Math.floor((diff / 60_000) % 60),
    seconds: Math.floor((diff / 1000) % 60),
  };
}

export function Dashboard({ user, tickets, savedIds, notify }: DashboardProps) {
  const lines = useMemo<PassLine[]>(
    () =>
      tickets.flatMap((order) =>
        order.items.flatMap((item) => {
          const event = findEventById(item.eventId);
          if (!event) return [];
          const tier = event.tiers.find((entry) => entry.id === item.tierId);
          return [
            {
              passId: `${order.id}~${item.eventId}~${item.tierId}`,
              order,
              eventId: event.id,
              eventTitle: event.title,
              image: event.image,
              tierName: tier?.name ?? 'Ticket',
              qty: item.qty,
              city: event.city,
              venue: event.venue,
              dateLabel: event.dateLabel,
              sortDate: event.sortDate,
            },
          ];
        }),
      ),
    [tickets],
  );

  const sampleEvent = EVENTS[0];
  const sampleTier = sampleEvent.tiers[0];

  const next = useMemo(() => {
    if (lines.length > 0) {
      return [...lines].sort((a, b) => a.sortDate.localeCompare(b.sortDate))[0];
    }
    return {
      passId: SAMPLE_PASS_ID,
      order: null,
      eventId: sampleEvent.id,
      eventTitle: sampleEvent.title,
      image: sampleEvent.image,
      tierName: sampleTier.name,
      qty: 1,
      city: sampleEvent.city,
      venue: sampleEvent.venue,
      dateLabel: sampleEvent.dateLabel,
      sortDate: sampleEvent.sortDate,
      sample: true,
    };
  }, [lines, sampleEvent, sampleTier]);

  const countdown = useCountdown(next.sortDate);
  const savedEvents = EVENTS.filter((event) => savedIds.includes(event.id));
  const upcoming = lines;

  return (
    <DashboardShell
      role="customer"
      user={user}
      title={`Welcome back, ${user.name.split(' ')[0]}`}
      subtitle="Your passes, orders and saved events in one place."
      actions={
        <a href="#/events" className="ws-btn ws-btn--primary">
          <Compass size={15} aria-hidden="true" />
          Explore events
        </a>
      }
    >
      <section className="next-event" aria-label="Next event">
        <div className="next-event-copy">
          <span className="pill pill--glass">
            {next.sample ? 'Sample pass' : 'Your next event'}
          </span>
          <h2>{next.eventTitle}</h2>
          <div className="next-event-meta">
            <span>
              <CalendarDays size={15} aria-hidden="true" />
              {next.dateLabel}
            </span>
            <span>
              <MapPin size={15} aria-hidden="true" />
              {next.venue}, {next.city}
            </span>
            <span>
              <Ticket size={15} aria-hidden="true" />
              {next.tierName} × {next.qty}
            </span>
          </div>
        </div>
        <div className="countdown" aria-label="Time until the event">
          <div>
            <strong>{String(countdown.days).padStart(2, '0')}</strong>
            <span>Days</span>
          </div>
          <div>
            <strong>{String(countdown.hours).padStart(2, '0')}</strong>
            <span>Hours</span>
          </div>
          <div>
            <strong>{String(countdown.minutes).padStart(2, '0')}</strong>
            <span>Min</span>
          </div>
          <div>
            <strong>{String(countdown.seconds).padStart(2, '0')}</strong>
            <span>Sec</span>
          </div>
        </div>
      </section>

      {next.sample && (
        <p className="ws-note">
          <ShieldCheck size={16} aria-hidden="true" />
          You have no passes yet, so this sample event shows how the countdown and passes look. Book any
          event and your real demo passes appear here right away.
        </p>
      )}

      <div className="ws-grid ws-grid--main">
        <div className="ws-grid">
          <section className="ws-card">
            <div className="ws-card-head">
              <h2>Active passes</h2>
              <small>{upcoming.length > 0 ? `${upcoming.length} pass${upcoming.length === 1 ? '' : 'es'}` : 'Sample pass'}</small>
            </div>

            {upcoming.length > 0 ? (
              <div className="ws-list">
                {upcoming.map((line) => (
                  <article className="ws-list-item" key={line.passId}>
                    <img src={line.image} alt="" loading="lazy" />
                    <div className="ws-list-item-info">
                      <strong>{line.eventTitle}</strong>
                      <small>
                        {line.dateLabel} · {line.venue}, {line.city}
                      </small>
                      <small>
                        {line.tierName} × {line.qty} · Order {line.order?.id}
                      </small>
                    </div>
                    <div className="ws-list-item-actions">
                      <a className="ws-btn ws-btn--primary" href={`#/tickets/${encodeURIComponent(line.passId)}`}>
                        <QrCode size={14} aria-hidden="true" />
                        Open QR pass
                      </a>
                      <button
                        type="button"
                        className="ws-btn"
                        onClick={() => notify('Preview: a transfer link would be sent to the new holder.')}
                      >
                        <Send size={14} aria-hidden="true" />
                        Transfer
                      </button>
                    </div>
                  </article>
                ))}
              </div>
            ) : (
              <div className="ws-list">
                <article className="ws-list-item">
                  <img src={next.image} alt="" loading="lazy" />
                  <div className="ws-list-item-info">
                    <strong>{next.eventTitle}</strong>
                    <small>
                      {next.dateLabel} · {next.venue}, {next.city}
                    </small>
                    <small>Sample pass · {next.tierName} × 1</small>
                  </div>
                  <div className="ws-list-item-actions">
                    <a className="ws-btn ws-btn--primary" href={`#/tickets/${encodeURIComponent(next.passId)}`}>
                      <QrCode size={14} aria-hidden="true" />
                      Preview QR pass
                    </a>
                  </div>
                </article>
                <a href="#/events" className="btn btn-primary btn-block">
                  Find your first event
                  <ArrowRight size={17} aria-hidden="true" />
                </a>
              </div>
            )}
          </section>

          <section className="ws-card ws-card--flush">
            <div className="ws-table-card">
              <div className="ws-card-head">
                <h2>Recent orders</h2>
                <a href="#/tickets" className="text-link">
                  Full wallet
                  <ArrowRight size={15} aria-hidden="true" />
                </a>
              </div>
              {tickets.length > 0 ? (
                <div className="ws-table-wrap">
                  <table className="ws-table">
                    <thead>
                      <tr>
                        <th>Order</th>
                        <th>Placed</th>
                        <th>Items</th>
                        <th className="num">Total</th>
                        <th>Status</th>
                      </tr>
                    </thead>
                    <tbody>
                      {tickets.map((order) => (
                        <tr key={order.id}>
                          <td className="mono">{order.id}</td>
                          <td>{formatDateTime(order.purchasedAt)}</td>
                          <td>{order.items.reduce((sum, item) => sum + item.qty, 0)} tickets</td>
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
                  <ReceiptText size={24} aria-hidden="true" />
                  <p>No orders yet. Your demo orders appear here after checkout.</p>
                </div>
              )}
            </div>
          </section>
        </div>

        <div className="ws-grid">
          <section className="ws-card">
            <div className="ws-card-head">
              <h2>Saved events</h2>
              <small>{savedEvents.length} saved</small>
            </div>
            {savedEvents.length > 0 ? (
              <div className="ws-list">
                {savedEvents.slice(0, 3).map((event) => (
                  <a className="ws-list-item" key={event.id} href={`#/events/${event.slug}`}>
                    <img src={event.image} alt="" loading="lazy" />
                    <div className="ws-list-item-info">
                      <strong>{event.title}</strong>
                      <small>
                        {event.dateLabel} · {event.city}
                      </small>
                    </div>
                    <ArrowRight size={16} aria-hidden="true" />
                  </a>
                ))}
                <a href="#/tickets?tab=saved" className="ws-btn ws-btn--ghost">
                  <Heart size={14} aria-hidden="true" />
                  See all saved events
                </a>
              </div>
            ) : (
              <div className="ws-empty">
                <Heart size={22} aria-hidden="true" />
                <p>Nothing saved yet. Tap the heart on an event to keep it here.</p>
                <a href="#/events" className="ws-btn">
                  Browse events
                </a>
              </div>
            )}
          </section>

          <section className="ws-card">
            <div className="ws-card-head">
              <h2>Before you go</h2>
            </div>
            <div className="ws-list">
              <div className="ws-list-item">
                <span className="ws-kpi-icon">
                  <QrCode size={18} aria-hidden="true" />
                </span>
                <div className="ws-list-item-info">
                  <strong>Live entry code</strong>
                  <small>Refreshes every 30 seconds at the gate.</small>
                </div>
              </div>
              <div className="ws-list-item">
                <span className="ws-kpi-icon ws-kpi-icon--teal">
                  <Clock3 size={18} aria-hidden="true" />
                </span>
                <div className="ws-list-item-info">
                  <strong>Arrive early</strong>
                  <small>Doors open before the start time on every event page.</small>
                </div>
              </div>
              <div className="ws-list-item">
                <span className="ws-kpi-icon ws-kpi-icon--violet">
                  <ShieldCheck size={18} aria-hidden="true" />
                </span>
                <div className="ws-list-item-info">
                  <strong>Need help?</strong>
                  <small>Open the Guardian assistant at the bottom right.</small>
                </div>
              </div>
            </div>
          </section>
        </div>
      </div>
    </DashboardShell>
  );
}
