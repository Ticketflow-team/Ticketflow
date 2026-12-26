import { useState, type FormEvent } from 'react';
import { ArrowRight, CalendarPlus, Check, ShieldCheck } from 'lucide-react';
import { CATEGORIES } from '../data/events';
import { useStoredState } from '../lib/storage';
import { DEMO_ORG_EVENTS, formatDateTime, type OrgEvent } from '../lib/demo';
import { money } from '../lib/format';
import { DashboardShell } from '../components/DashboardShell';
import type { User } from '../types';

type OrganizerEventNewProps = {
  user: User;
  notify: (message: string) => void;
};

const CITIES = [
  'Casablanca',
  'Rabat',
  'Marrakech',
  'Fès',
  'Tangier',
  'Agadir',
  'Essaouira',
  'Chefchaouen',
  'Imlil',
  'Oujda',
];

export function OrganizerEventNew({ user, notify }: OrganizerEventNewProps) {
  const [events, setEvents] = useStoredState<OrgEvent[]>('tfg_org_events_v1', DEMO_ORG_EVENTS);
  const [title, setTitle] = useState('');
  const [category, setCategory] = useState<string>('Concerts');
  const [venue, setVenue] = useState('');
  const [city, setCity] = useState('Casablanca');
  const [startAt, setStartAt] = useState('2027-09-18T19:00');
  const [price, setPrice] = useState('300');
  const [capacity, setCapacity] = useState('300');
  const [error, setError] = useState('');
  const [created, setCreated] = useState<OrgEvent | null>(null);

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const trimmedTitle = title.trim();
    const trimmedVenue = venue.trim();
    const priceValue = Number(price);
    const capacityValue = Number(capacity);

    if (trimmedTitle.length < 3) {
      setError('Please enter an event title with at least 3 characters.');
      return;
    }
    if (trimmedVenue.length < 2) {
      setError('Please enter the venue name.');
      return;
    }
    if (!startAt || Number.isNaN(new Date(startAt).getTime())) {
      setError('Please choose a valid start date and time.');
      return;
    }
    if (!Number.isFinite(priceValue) || priceValue < 1 || priceValue > 50000) {
      setError('Ticket price must be a whole number between 1 and 50,000 MAD.');
      return;
    }
    if (!Number.isFinite(capacityValue) || capacityValue < 1 || capacityValue > 100000) {
      setError('Capacity must be a whole number between 1 and 100,000.');
      return;
    }

    setError('');
    const next: OrgEvent = {
      id: `org-${Date.now().toString(36)}`,
      title: trimmedTitle,
      category,
      venue: trimmedVenue,
      city,
      startAt,
      price: Math.round(priceValue),
      capacity: Math.round(capacityValue),
      sold: 0,
      status: 'published',
    };
    setEvents([next, ...events]);
    setCreated(next);
    notify('Preview event published to your organizer list.');
  }

  function resetForm() {
    setCreated(null);
    setTitle('');
    setVenue('');
    setPrice('300');
    setCapacity('300');
    setStartAt('2027-09-18T19:00');
    setError('');
  }

  return (
    <DashboardShell
      role="organizer"
      user={user}
      title="Create event"
      subtitle="Add the details your audience needs. Preview mode saves to this browser."
    >
      <div className="ws-grid ws-grid--main">
        <section className="ws-card">
          {created ? (
            <div className="ws-empty" style={{ paddingTop: 18 }}>
              <span className="success-icon" style={{ display: 'grid', placeItems: 'center', width: 58, height: 58, borderRadius: '50%', background: '#e7f8ef', color: '#027a48' }}>
                <Check size={28} aria-hidden="true" />
              </span>
              <h2 style={{ margin: '6px 0 0', fontFamily: 'var(--font-display)', fontSize: '1.4rem', fontWeight: 700, color: 'var(--ink)' }}>
                {created.title} is live in your list.
              </h2>
              <p style={{ maxWidth: 460 }}>
                {formatDateTime(created.startAt)} · {created.venue}, {created.city}. Tickets from{' '}
                {money(created.price)} · {created.capacity.toLocaleString('en-US')} seats.
              </p>
              <div className="ws-toolbar-group" style={{ justifyContent: 'center', marginTop: 8 }}>
                <a href="#/organizer" className="ws-btn ws-btn--primary">
                  View overview
                  <ArrowRight size={15} aria-hidden="true" />
                </a>
                <button type="button" className="ws-btn" onClick={resetForm}>
                  Create another
                </button>
              </div>
            </div>
          ) : (
            <form onSubmit={handleSubmit} noValidate>
              <div className="ws-card-head">
                <h2>Event details</h2>
                <small>T29 · price bounds are checked on the server in production</small>
              </div>

              <div className="ws-form-grid">
                <label className="field field--full">
                  <span>Event title</span>
                  <input
                    type="text"
                    value={title}
                    onChange={(event) => setTitle(event.target.value)}
                    placeholder="e.g. Rabat Rooftop Jazz Night"
                    maxLength={90}
                    required
                  />
                </label>

                <label className="field">
                  <span>Category</span>
                  <select value={category} onChange={(event) => setCategory(event.target.value)}>
                    {CATEGORIES.map((item) => (
                      <option key={item}>{item}</option>
                    ))}
                  </select>
                </label>

                <label className="field">
                  <span>City</span>
                  <select value={city} onChange={(event) => setCity(event.target.value)}>
                    {CITIES.map((item) => (
                      <option key={item}>{item}</option>
                    ))}
                  </select>
                </label>

                <label className="field field--full">
                  <span>Venue</span>
                  <input
                    type="text"
                    value={venue}
                    onChange={(event) => setVenue(event.target.value)}
                    placeholder="e.g. Théâtre Mohammed V"
                    maxLength={90}
                    required
                  />
                </label>

                <label className="field">
                  <span>Start date and time</span>
                  <input type="datetime-local" value={startAt} onChange={(event) => setStartAt(event.target.value)} required />
                </label>

                <label className="field">
                  <span>Ticket price (MAD)</span>
                  <input
                    type="number"
                    min={1}
                    max={50000}
                    step={1}
                    value={price}
                    onChange={(event) => setPrice(event.target.value)}
                    inputMode="numeric"
                    required
                  />
                </label>

                <label className="field">
                  <span>Ticket capacity</span>
                  <input
                    type="number"
                    min={1}
                    max={100000}
                    step={1}
                    value={capacity}
                    onChange={(event) => setCapacity(event.target.value)}
                    inputMode="numeric"
                    required
                  />
                </label>

                <div className="field">
                  <span>Status</span>
                  <p className="ws-note" style={{ margin: 0 }}>
                    <ShieldCheck size={15} aria-hidden="true" />
                    Published to your organizer list
                  </p>
                </div>
              </div>

              {error && (
                <p className="form-error" role="alert" style={{ marginTop: 14 }}>
                  {error}
                </p>
              )}

              <div className="ws-toolbar" style={{ marginTop: 18, marginBottom: 0 }}>
                <small style={{ color: 'var(--muted)', fontSize: '.76rem' }}>
                  The public catalogue is a curated demo list. New events appear in the organizer workspace.
                </small>
                <button type="submit" className="ws-btn ws-btn--primary">
                  <CalendarPlus size={15} aria-hidden="true" />
                  Publish event
                </button>
              </div>
            </form>
          )}
        </section>

        <aside className="ws-grid">
          <section className="ws-card">
            <div className="ws-card-head">
              <h2>What happens next</h2>
            </div>
            <div className="ws-list">
              <div className="ws-list-item">
                <span className="ws-kpi-icon">
                  <span className="mono" style={{ fontSize: '.74rem', fontWeight: 700 }}>01</span>
                </span>
                <div className="ws-list-item-info">
                  <strong>Publish</strong>
                  <small>Your event appears in the organizer overview and order tools.</small>
                </div>
              </div>
              <div className="ws-list-item">
                <span className="ws-kpi-icon ws-kpi-icon--violet">
                  <span className="mono" style={{ fontSize: '.74rem', fontWeight: 700 }}>02</span>
                </span>
                <div className="ws-list-item-info">
                  <strong>Share</strong>
                  <small>Send your public catalogue link. Prices stay server-authoritative.</small>
                </div>
              </div>
              <div className="ws-list-item">
                <span className="ws-kpi-icon ws-kpi-icon--teal">
                  <span className="mono" style={{ fontSize: '.74rem', fontWeight: 700 }}>03</span>
                </span>
                <div className="ws-list-item-info">
                  <strong>Scan and settle</strong>
                  <small>Passes rotate every 30 seconds. Payouts follow the flat 6% fee.</small>
                </div>
              </div>
            </div>
            <p className="ws-note" style={{ marginTop: 16 }}>
              <ShieldCheck size={15} aria-hidden="true" />
              In production this form calls an organizer-only API. The browser sends the event fields only —
              never prices, totals or roles.
            </p>
          </section>
        </aside>
      </div>
    </DashboardShell>
  );
}
