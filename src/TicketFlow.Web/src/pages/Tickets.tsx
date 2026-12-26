import { useState } from 'react';
import { ArrowRight, CalendarDays, Heart, MapPin, ShieldCheck, Ticket } from 'lucide-react';
import { EVENTS, findEventById } from '../data/events';
import { getTier, money, type CartItem, type TicketOrder } from '../lib/format';
import { EventCard } from '../components/EventCard';
import { QrArt } from '../components/QrArt';
import { Reveal } from '../components/Reveal';

type TicketsProps = {
  tickets: TicketOrder[];
  savedIds: string[];
  initialTab: 'upcoming' | 'saved';
  onToggleSave: (eventId: string) => void;
};

type WalletTab = 'upcoming' | 'saved';

function PassCard({ order, item }: { order: TicketOrder; item: CartItem }) {
  const event = findEventById(item.eventId);
  const tier = getTier(item.eventId, item.tierId);
  if (!event || !tier) return null;

  return (
    <article className="pass-card">
      <div className="pass-main">
        <a href={`#/events/${event.slug}`} className="pass-media" aria-label={`View ${event.title}`}>
          <img src={event.image} alt="" />
          <span className="pill pill--glass">Entry pass</span>
        </a>
        <div className="pass-info">
          <span className="pass-date">
            <CalendarDays size={15} aria-hidden="true" />
            {event.dateLabel} · {event.timeLabel}
          </span>
          <h3>
            <a href={`#/events/${event.slug}`}>{event.title}</a>
          </h3>
          <p className="pass-venue">
            <MapPin size={15} aria-hidden="true" />
            {event.venue}, {event.city}
          </p>
          <div className="pass-tags">
            <span>{tier.name}</span>
            <span>Qty {item.qty}</span>
            <span>Order {order.id}</span>
          </div>
          <p className="pass-holder">
            Issued to <strong>{order.attendeeName}</strong>
          </p>
        </div>
      </div>
      <div className="pass-stub">
        <div className="pass-qr-wrap">
          <QrArt
            seed={`${order.id}:${item.eventId}:${item.tierId}:${order.attendeeEmail}`}
            className="pass-qr"
            label={`Demo QR pass for ${event.title}`}
          />
        </div>
        <strong>Scan at the gate</strong>
        <small>Demo pass · not valid for entry</small>
      </div>
    </article>
  );
}

function formatOrderDate(value: string): string {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return 'Today';
  return new Intl.DateTimeFormat('en-US', { month: 'short', day: 'numeric', year: 'numeric' }).format(date);
}

export function Tickets({ tickets, savedIds, initialTab, onToggleSave }: TicketsProps) {
  const [tab, setTab] = useState<WalletTab>(initialTab);
  const savedEvents = EVENTS.filter((event) => savedIds.includes(event.id));
  const passCount = tickets.reduce(
    (sum, order) => sum + order.items.reduce((inner, item) => inner + item.qty, 0),
    0,
  );

  return (
    <>
      <section className="page-head page-head--wallet">
        <div className="page-head-orb page-head-orb--right" aria-hidden="true" />
        <div className="container page-head-inner">
          <nav className="breadcrumb breadcrumb--light" aria-label="Breadcrumb">
            <a href="#/">Home</a>
            <span aria-hidden="true">/</span>
            <span>My tickets</span>
          </nav>
          <div className="page-head-row">
            <div>
              <span className="eyebrow eyebrow--light">Your wallet</span>
              <h1>
                Your tickets, <em>ready when you are.</em>
              </h1>
              <p>Every pass, every plan and every saved idea in one calm, tidy place.</p>
            </div>
            <div className="wallet-head-badge">
              <span className="wallet-head-icon">
                <ShieldCheck size={22} aria-hidden="true" />
              </span>
              <div>
                <strong>Demo wallet</strong>
                <small>Passes stay in this browser only</small>
              </div>
            </div>
          </div>
        </div>
      </section>

      <section className="wallet-section">
        <div className="container">
          <div className="wallet-card">
            <div className="wallet-tabs" role="tablist" aria-label="Your wallet">
              <button
                type="button"
                role="tab"
                aria-selected={tab === 'upcoming'}
                className={tab === 'upcoming' ? 'is-active' : ''}
                onClick={() => setTab('upcoming')}
              >
                <Ticket size={18} aria-hidden="true" />
                Upcoming passes
                <span>{passCount}</span>
              </button>
              <button
                type="button"
                role="tab"
                aria-selected={tab === 'saved'}
                className={tab === 'saved' ? 'is-active' : ''}
                onClick={() => setTab('saved')}
              >
                <Heart size={18} aria-hidden="true" />
                Saved events
                <span>{savedEvents.length}</span>
              </button>
            </div>

            {tab === 'upcoming' ? (
              tickets.length > 0 ? (
                <div className="wallet-content">
                  <div className="wallet-note">
                    <ShieldCheck size={17} aria-hidden="true" />
                    <p>
                      These demo passes live in this browser. In the full app, each code rotates every
                      30 seconds and works offline at the gate.
                    </p>
                  </div>
                  {tickets.map((order) => (
                    <div className="order-group" key={order.id}>
                      <div className="order-group-head">
                        <div>
                          <strong>Order {order.id}</strong>
                          <span>Placed {formatOrderDate(order.purchasedAt)}</span>
                        </div>
                        <div>
                          <span>{order.attendeeEmail}</span>
                          <strong>{money(order.total)}</strong>
                        </div>
                      </div>
                      <div className="pass-list">
                        {order.items.map((item) => (
                          <PassCard key={`${order.id}:${item.eventId}:${item.tierId}`} order={order} item={item} />
                        ))}
                      </div>
                    </div>
                  ))}
                </div>
              ) : (
                <div className="empty-state empty-state--wallet">
                  <span className="empty-icon">
                    <Ticket size={30} aria-hidden="true" />
                  </span>
                  <h2>No passes yet. Your next night out starts here.</h2>
                  <p>
                    When you book an event, your passes land in this wallet. Pick something from the
                    line-up and try the demo checkout.
                  </p>
                  <a href="#/events" className="btn btn-primary btn-lg">
                    Discover events
                    <ArrowRight size={18} aria-hidden="true" />
                  </a>
                </div>
              )
            ) : savedEvents.length > 0 ? (
              <div className="wallet-content">
                <div className="events-grid events-grid--discover">
                  {savedEvents.map((event, index) => (
                    <Reveal key={event.id} className="event-cell" delay={index * 60}>
                      <EventCard event={event} saved onToggleSave={onToggleSave} />
                    </Reveal>
                  ))}
                </div>
              </div>
            ) : (
              <div className="empty-state empty-state--wallet">
                <span className="empty-icon empty-icon--heart">
                  <Heart size={30} aria-hidden="true" />
                </span>
                <h2>Nothing saved yet. Go find something good.</h2>
                <p>
                  Tap the heart on any event to keep it here while you decide. Your shortlist stays in
                  this browser.
                </p>
                <a href="#/events" className="btn btn-primary btn-lg">
                  Browse all events
                  <ArrowRight size={18} aria-hidden="true" />
                </a>
              </div>
            )}
          </div>
        </div>
      </section>
    </>
  );
}
