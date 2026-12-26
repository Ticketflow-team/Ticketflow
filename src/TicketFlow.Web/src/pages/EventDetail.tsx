import { useState } from 'react';
import {
  ArrowRight,
  CalendarDays,
  Clock3,
  Heart,
  LockKeyhole,
  MapPin,
  Minus,
  Plus,
  RotateCw,
  Share2,
  ShieldCheck,
  ShoppingBag,
  Sparkles,
  Star,
  Users,
} from 'lucide-react';
import { EVENTS, type EventItem } from '../data/events';
import { CATEGORY_META } from '../lib/categories';
import { MAX_PER_ORDER, clamp, money } from '../lib/format';
import { EventCard } from '../components/EventCard';
import { Reveal } from '../components/Reveal';

type EventDetailProps = {
  event: EventItem;
  savedIds: string[];
  onToggleSave: (eventId: string) => void;
  onAddToBag: (eventId: string, tierId: string, qty: number, goToCheckout: boolean) => void;
  notify: (message: string) => void;
};

function initialsOf(name: string): string {
  return name
    .split(' ')
    .filter(Boolean)
    .slice(0, 2)
    .map((part) => part[0]?.toUpperCase() ?? '')
    .join('');
}

function buildFaqs(event: EventItem) {
  return [
    { question: 'When should I arrive?', answer: event.doorsNote },
    {
      question: 'Can I transfer my ticket?',
      answer:
        'Yes. Once your order is confirmed, you can send a pass to a friend from your wallet. Each pass has its own entry code.',
    },
    {
      question: 'How are prices set?',
      answer:
        'The server sets every price and checks availability before checkout. The price you see is the price you pay, plus a 6% service fee shown before you confirm.',
    },
    {
      question: 'What if my plans change?',
      answer:
        'You can request a refund up to 48 hours before the event starts, unless your ticket is marked as final sale at checkout.',
    },
  ];
}

export function EventDetail({ event, savedIds, onToggleSave, onAddToBag, notify }: EventDetailProps) {
  const [selectedTierId, setSelectedTierId] = useState(event.tiers[0].id);
  const [qty, setQty] = useState(1);
  const saved = savedIds.includes(event.id);

  const meta = CATEGORY_META[event.category];
  const Icon = meta.icon;
  const selectedTier = event.tiers.find((tier) => tier.id === selectedTierId) ?? event.tiers[0];
  const maxQty = Math.max(1, Math.min(MAX_PER_ORDER, selectedTier.capacityLeft));
  const faqs = buildFaqs(event);

  const related = [
    ...EVENTS.filter((item) => item.id !== event.id && item.category === event.category),
    ...EVENTS.filter((item) => item.id !== event.id && item.category !== event.category && item.featured),
    ...EVENTS.filter((item) => item.id !== event.id),
  ]
    .filter((item, index, list) => list.findIndex((entry) => entry.id === item.id) === index)
    .slice(0, 3);

  function selectTier(tierId: string) {
    const nextTier = event.tiers.find((tier) => tier.id === tierId);
    if (!nextTier) return;
    setSelectedTierId(tierId);
    setQty((value) => clamp(value, 1, Math.max(1, Math.min(MAX_PER_ORDER, nextTier.capacityLeft))));
  }

  function handleAdd(goToCheckout: boolean) {
    onAddToBag(event.id, selectedTier.id, qty, goToCheckout);
    if (!goToCheckout) {
      notify(`${qty} × ${selectedTier.name} added to your bag.`);
    }
  }

  async function handleShare() {
    const url = window.location.href;
    try {
      if (navigator.clipboard?.writeText) {
        await navigator.clipboard.writeText(url);
        notify('Event link copied to your clipboard.');
        return;
      }
    } catch {
      // Clipboard access can be blocked in some browsers. Show a fallback message below.
    }
    notify('Copy the address bar link to share this event.');
  }

  return (
    <div className="detail-page">
      <section className="detail-hero">
        <div className="detail-glow" aria-hidden="true" />
        <div className="container">
          <nav className="breadcrumb breadcrumb--light" aria-label="Breadcrumb">
            <a href="#/">Home</a>
            <span aria-hidden="true">/</span>
            <a href={`#/events?category=${encodeURIComponent(event.category)}`}>{event.category}</a>
            <span aria-hidden="true">/</span>
            <span>{event.title}</span>
          </nav>

          <div className="detail-grid">
            <div className="detail-media">
              <img src={event.image} alt={event.imageAlt} />
              <div className="detail-media-shade" aria-hidden="true" />
              <span className={`event-category event-category--${meta.slug} detail-media-category`}>
                <Icon size={14} aria-hidden="true" />
                {event.category}
              </span>
              <div className="detail-media-actions">
                <button
                  type="button"
                  className={`media-btn ${saved ? 'is-saved' : ''}`}
                  onClick={() => onToggleSave(event.id)}
                  aria-pressed={saved}
                  aria-label={saved ? 'Remove from saved events' : 'Save this event'}
                >
                  <Heart size={19} fill={saved ? 'currentColor' : 'none'} aria-hidden="true" />
                </button>
                <button type="button" className="media-btn" onClick={handleShare} aria-label="Copy link to this event">
                  <Share2 size={19} aria-hidden="true" />
                </button>
              </div>
              <div className="detail-media-foot">
                <span className="glass-pill">
                  <ShieldCheck size={15} aria-hidden="true" />
                  Guardian-verified event
                </span>
                {event.badge && <span className="glass-pill">{event.badge}</span>}
              </div>
            </div>

            <div className="detail-panel">
              <div className="detail-tags">
                <span className={`event-category event-category--${meta.slug} event-category--static`}>
                  <Icon size={13} aria-hidden="true" />
                  {event.category}
                </span>
                <span className="verified-pill">
                  <ShieldCheck size={14} aria-hidden="true" />
                  Verified event
                </span>
              </div>

              <h1>{event.title}</h1>
              <p className="detail-tagline">{event.tagline}</p>

              <div className="detail-rating">
                <span className="stars" aria-label={`Rated ${event.rating} out of 5`}>
                  {[0, 1, 2, 3, 4].map((star) => (
                    <Star key={star} size={14} fill="currentColor" aria-hidden="true" />
                  ))}
                </span>
                <strong>{event.rating}</strong>
                <span>({event.reviews} reviews)</span>
                <i aria-hidden="true" />
                <span>{event.attendeesLabel}</span>
              </div>

              <div className="detail-facts">
                <div>
                  <span className="fact-icon">
                    <CalendarDays size={20} aria-hidden="true" />
                  </span>
                  <div>
                    <small>Date &amp; time</small>
                    <strong>{event.dateLabel}</strong>
                    <span>{event.timeLabel}</span>
                  </div>
                </div>
                <div>
                  <span className="fact-icon">
                    <MapPin size={20} aria-hidden="true" />
                  </span>
                  <div>
                    <small>Venue</small>
                    <strong>{event.venue}</strong>
                    <span>{event.city}</span>
                  </div>
                </div>
              </div>

              <div className="tier-section">
                <div className="tier-head">
                  <h2>Choose your ticket</h2>
                  <span>Price per person</span>
                </div>

                <div className="tier-list" role="radiogroup" aria-label="Ticket type">
                  {event.tiers.map((tier) => {
                    const isSelected = tier.id === selectedTier.id;
                    return (
                      <button
                        key={tier.id}
                        type="button"
                        role="radio"
                        aria-checked={isSelected}
                        className={`tier-option ${isSelected ? 'is-selected' : ''}`}
                        onClick={() => selectTier(tier.id)}
                      >
                        <span className="tier-radio" aria-hidden="true">
                          <i />
                        </span>
                        <span className="tier-info">
                          <strong>{tier.name}</strong>
                          <small>{tier.description}</small>
                          <span className="tier-perks">
                            {tier.perks.slice(0, 2).map((perk) => (
                              <span key={perk}>{perk}</span>
                            ))}
                          </span>
                        </span>
                        <span className="tier-price">
                          <strong>{money(tier.price)}</strong>
                          {tier.capacityLeft <= 10 ? (
                            <small className="low-stock">Only {tier.capacityLeft} left</small>
                          ) : (
                            <small>{tier.capacityLeft} available</small>
                          )}
                        </span>
                      </button>
                    );
                  })}
                </div>
              </div>

              <div className="detail-buy-row">
                <div className="qty-control" aria-label="Number of tickets">
                  <button
                    type="button"
                    onClick={() => setQty((value) => clamp(value - 1, 1, maxQty))}
                    disabled={qty <= 1}
                    aria-label="Decrease ticket quantity"
                  >
                    <Minus size={17} aria-hidden="true" />
                  </button>
                  <span aria-live="polite">{qty}</span>
                  <button
                    type="button"
                    onClick={() => setQty((value) => clamp(value + 1, 1, maxQty))}
                    disabled={qty >= maxQty}
                    aria-label="Increase ticket quantity"
                  >
                    <Plus size={17} aria-hidden="true" />
                  </button>
                </div>
                <button
                  type="button"
                  className="btn btn-primary btn-lg detail-bag-btn"
                  onClick={() => handleAdd(false)}
                >
                  <ShoppingBag size={18} aria-hidden="true" />
                  Add to bag · {money(selectedTier.price * qty)}
                </button>
              </div>

              <button type="button" className="btn btn-ink btn-lg btn-block" onClick={() => handleAdd(true)}>
                Buy now
                <ArrowRight size={18} aria-hidden="true" />
              </button>

              <div className="detail-assurances">
                <span>
                  <ShieldCheck size={15} aria-hidden="true" />
                  Verified pass
                </span>
                <span>
                  <LockKeyhole size={15} aria-hidden="true" />
                  Secure checkout
                </span>
                <span>
                  <RotateCw size={15} aria-hidden="true" />
                  Instant confirmation
                </span>
              </div>
            </div>
          </div>
        </div>
      </section>

      <section className="detail-main">
        <div className="container detail-main-grid">
          <div className="detail-content">
            <Reveal>
              <div className="detail-block">
                <span className="eyebrow">The experience</span>
                <h2>
                  About this <em>event</em>
                </h2>
                {event.about.map((paragraph) => (
                  <p key={paragraph.slice(0, 32)}>{paragraph}</p>
                ))}
                <div className="highlight-chips">
                  {event.highlights.map((highlight) => (
                    <span key={highlight}>
                      <Sparkles size={15} aria-hidden="true" />
                      {highlight}
                    </span>
                  ))}
                </div>
              </div>
            </Reveal>

            <Reveal>
              <div className="detail-block">
                <span className="eyebrow">The people behind it</span>
                <h2>
                  Meet the <em>makers</em>
                </h2>
                <div className="lineup-grid">
                  {event.lineup.map((member, index) => (
                    <div className="lineup-card" key={member.name}>
                      <span className={`lineup-avatar lineup-avatar--${(index % 3) + 1}`} aria-hidden="true">
                        {initialsOf(member.name)}
                      </span>
                      <div>
                        <strong>{member.name}</strong>
                        <small>{member.role}</small>
                      </div>
                    </div>
                  ))}
                </div>
              </div>
            </Reveal>

            <Reveal>
              <div className="detail-block">
                <span className="eyebrow">Good to know</span>
                <h2>
                  Questions, <em>answered.</em>
                </h2>
                <div className="faq-list">
                  {faqs.map((faq, index) => (
                    <details className="faq-item" key={faq.question} open={index === 0}>
                      <summary>
                        <span>{faq.question}</span>
                        <i aria-hidden="true">
                          <Plus size={18} />
                        </i>
                      </summary>
                      <p>{faq.answer}</p>
                    </details>
                  ))}
                </div>
              </div>
            </Reveal>
          </div>

          <aside className="detail-aside">
            <div className="venue-card">
              <div className="venue-map" aria-hidden="true">
                <span className="map-block map-block--one" />
                <span className="map-block map-block--two" />
                <span className="map-road map-road--one" />
                <span className="map-road map-road--two" />
                <span className="map-road map-road--three" />
                <span className="map-pin">
                  <MapPin size={20} />
                </span>
                <span className="map-label">{event.city}</span>
              </div>
              <div className="venue-body">
                <span className="eyebrow">The venue</span>
                <h3>{event.venue}</h3>
                <p className="venue-address">{event.address}</p>
                <div className="venue-facts">
                  <span>
                    <Clock3 size={16} aria-hidden="true" />
                    {event.doorsNote}
                  </span>
                  <span>
                    <Users size={16} aria-hidden="true" />
                    {event.ageNote}
                  </span>
                </div>
              </div>
            </div>

            <div className="assurance-card">
              <span className="assurance-icon">
                <ShieldCheck size={21} aria-hidden="true" />
              </span>
              <div>
                <strong>Guardian-protected booking</strong>
                <p>
                  Your pass has a rotating entry code and can only be used by the person who holds it.
                </p>
              </div>
            </div>
          </aside>
        </div>
      </section>

      <section className="section related-section">
        <div className="container">
          <Reveal>
            <div className="section-head">
              <div>
                <span className="eyebrow">Keep the streak going</span>
                <h2>
                  You might also <em>love these.</em>
                </h2>
              </div>
              <div className="section-head-side">
                <a href="#/events" className="text-link">
                  See all events
                  <ArrowRight size={17} aria-hidden="true" />
                </a>
              </div>
            </div>
          </Reveal>
          <div className="events-grid">
            {related.map((item, index) => (
              <Reveal key={item.id} className="event-cell" delay={index * 70}>
                <EventCard event={item} saved={savedIds.includes(item.id)} onToggleSave={onToggleSave} />
              </Reveal>
            ))}
          </div>
        </div>
      </section>

      <div className="mobile-buy-bar">
        <div>
          <small>{selectedTier.name} · {qty} {qty === 1 ? 'ticket' : 'tickets'}</small>
          <strong>{money(selectedTier.price * qty)}</strong>
        </div>
        <button type="button" className="btn btn-primary" onClick={() => handleAdd(false)}>
          <ShoppingBag size={17} aria-hidden="true" />
          Add to bag
        </button>
      </div>
    </div>
  );
}
