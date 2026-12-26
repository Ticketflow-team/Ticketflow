import { ArrowUpRight, Clock3, MapPin } from 'lucide-react';
import type { EventItem } from '../data/events';
import { CATEGORY_META } from '../lib/categories';
import { money } from '../lib/format';

type EventCardProps = {
  event: EventItem;
  saved: boolean;
  onToggleSave: (eventId: string) => void;
  featured?: boolean;
};

export function EventCard({ event, saved: _saved, onToggleSave: _onToggleSave, featured = false }: EventCardProps) {
  const meta = CATEGORY_META[event.category];
  const Icon = meta.icon;
  const href = `#/events/${event.slug}`;
  const fromPrice = Math.min(...event.tiers.map((tier) => tier.price));

  return (
    <article className={`event-card ${featured ? 'event-card--featured' : ''}`}>
      <div className="event-media">
        <a className="event-media-link" href={href} aria-label={`View ${event.title}`} tabIndex={-1}>
          <img src={event.image} alt={event.imageAlt} loading="lazy" />
        </a>
        <span className={`event-category event-category--${meta.slug}`}>
          <Icon size={13} aria-hidden="true" />
          {event.category}
        </span>
        <div className="event-date" aria-hidden="true">
          <strong>{event.day}</strong>
          <span>{event.month}</span>
        </div>
        {event.badge && <span className="event-badge">{event.badge}</span>}
      </div>

      <div className="event-body">
        <div className="event-meta">
          <span>
            <MapPin size={14} aria-hidden="true" />
            {event.city}
          </span>
          <span className="meta-dot" aria-hidden="true" />
          <span>
            <Clock3 size={14} aria-hidden="true" />
            {event.timeLabel}
          </span>
        </div>
        <h3 className="event-title">
          <a href={href}>{event.title}</a>
        </h3>
        {featured && <p className="event-tagline">{event.tagline}</p>}
        <div className="event-footer">
          <div className="event-price">
            <small>From</small>
            <strong>{money(fromPrice)}</strong>
          </div>
          <a href={href} className="event-arrow" aria-label={`View details for ${event.title}`}>
            <ArrowUpRight size={20} aria-hidden="true" />
          </a>
        </div>
      </div>
    </article>
  );
}
