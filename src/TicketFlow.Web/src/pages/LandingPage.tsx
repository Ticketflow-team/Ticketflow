import { useMemo, useState, type FormEvent } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { formatMoney } from '../api/client';
import { SHOWCASE_EVENTS } from '../data/mockData';
import { Badge, SectionHeading } from '../components/ui';

const CAPABILITIES = [
  { value: '30s', label: 'Rotating Ed25519 QR lifetime' },
  { value: '0', label: 'Card numbers stored on our servers' },
  { value: 'SHA-384', label: 'Subresource integrity on every asset' },
  { value: '100%', label: 'Server-authoritative ticket pricing' },
];

const STEPS = [
  {
    icon: 'search',
    title: 'Discover',
    body: 'Browse verified events with transparent, server-computed pricing — no hidden fees.',
  },
  {
    icon: 'lock',
    title: 'Secure checkout',
    body: 'Pay through Stripe SAQ-A. Card data never touches TicketFlow; totals are authoritative.',
  },
  {
    icon: 'passkey',
    title: 'Passkey wallet',
    body: 'Your tickets land in a passkey-protected wallet, bound to phishing-resistant WebAuthn.',
  },
  {
    icon: 'qr_code_2',
    title: 'Scan & enter',
    body: 'A rotating Ed25519 QR verifies you at the door and defeats screenshot resale.',
  },
];

const CATEGORY_ICONS: Record<string, string> = {
  Concerts: 'library_music',
  Summits: 'groups',
  Exhibitions: 'palette',
  Workshops: 'school',
  Festivals: 'celebration',
  Sports: 'sports_soccer',
};

export function LandingPage() {
  const [query, setQuery] = useState('');
  const navigate = useNavigate();

  const categories = useMemo(() => {
    const counts = new Map<string, number>();
    for (const ev of SHOWCASE_EVENTS) {
      counts.set(ev.category, (counts.get(ev.category) ?? 0) + 1);
    }
    return [...counts.entries()].map(([name, count]) => ({ name, count }));
  }, []);

  const handleSearch = (e: FormEvent) => {
    e.preventDefault();
    navigate(`/events?q=${encodeURIComponent(query)}`);
  };

  return (
    <div className="flex flex-col">
      {/* Hero Section (Screen 1) */}
      <section className="relative bg-midnight-navy text-light-inverse-on-surface overflow-hidden">
        <img
          src="/images/hero-stage.png"
          alt="Live concert hall illuminated in deep midnight blue"
          className="absolute inset-0 w-full h-full object-cover opacity-45"
        />
        <div className="absolute inset-0 bg-gradient-to-r from-midnight-navy via-midnight-navy/90 to-deep-navy/75" />
        <div className="relative max-w-7xl mx-auto px-gutter-md lg:px-page-margin py-section-sm lg:py-section-lg flex flex-col gap-8">
          <div className="max-w-2xl flex flex-col gap-4">
            <div className="inline-flex items-center gap-2 self-start px-3 py-1 rounded-full bg-midnight-navy/90 border border-dark-outline">
              <span className="w-2 h-2 rounded-full bg-success" aria-hidden="true" />
              <span className="font-label text-label-md text-light-inverse-on-surface">
                Live tonight · Verified events on sale
              </span>
            </div>
            <h1 className="font-display text-display-lg-mobile md:text-display-lg text-light-inverse-on-surface">
              Ticketing built on verified trust
            </h1>
            <p className="font-body text-body-lg text-light-inverse-on-surface/90 max-w-prose">
              Discover live concerts, summits, and cultural gatherings with server-authoritative pricing,
              Stripe SAQ-A checkout, and passkey-secured rotating QR tickets.
            </p>
          </div>

          <form
            onSubmit={handleSearch}
            className="bg-light-surface text-light-on-surface rounded-md p-3 border border-light-outline-variant grid grid-cols-1 md:grid-cols-12 gap-3 items-center shadow-lg"
            role="search"
            aria-label="Discover events"
          >
            <div className="md:col-span-9 relative flex items-center">
              <span
                className="material-symbols-outlined text-light-on-surface-variant text-[20px] absolute left-3 pointer-events-none"
                aria-hidden="true"
              >
                search
              </span>
              <input
                type="search"
                value={query}
                onChange={(e) => setQuery(e.target.value)}
                placeholder="Search artists, conferences, or venues"
                className="w-full pl-10 pr-4 py-2.5 rounded border border-light-outline-variant bg-light-surface-container-lowest text-body-md focus:outline-none focus:ring-2 focus:ring-electric-blue"
              />
            </div>
            <button
              type="submit"
              className="md:col-span-3 py-2.5 px-5 rounded bg-electric-blue text-light-on-primary font-label text-label-lg hover:opacity-90 transition-opacity"
            >
              Find events
            </button>
          </form>
        </div>
      </section>

      {/* Featured Events */}
      <section className="max-w-7xl w-full mx-auto px-gutter-md lg:px-page-margin py-section-sm flex flex-col gap-6">
        <div className="flex items-center justify-between">
          <h2 className="font-headline text-headline-md text-light-on-background">Featured Events</h2>
          <Link to="/events" className="font-label text-label-lg text-electric-blue hover:underline">
            View all events →
          </Link>
        </div>

        <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
          {SHOWCASE_EVENTS.slice(0, 6).map((ev) => {
            const minPrice = Math.min(...ev.ticketTypes.map((t) => t.priceCents));
            return (
              <article
                key={ev.id}
                className="bg-light-surface rounded-md border border-light-outline-variant overflow-hidden flex flex-col justify-between hover:shadow-md transition-shadow"
              >
                <div>
                  <div className="relative h-48 w-full overflow-hidden bg-midnight-navy">
                    <img
                      src={ev.imageUrl}
                      alt={ev.title}
                      className="w-full h-full object-cover"
                    />
                    <span className="absolute top-3 left-3 px-2.5 py-0.5 rounded-full bg-midnight-navy/85 text-light-inverse-on-surface font-label text-label-sm border border-white/15">
                      {ev.badge}
                    </span>
                  </div>
                  <div className="p-5 flex flex-col gap-2">
                    <div className="flex items-center justify-between">
                      <span className="px-2.5 py-0.5 rounded-full bg-light-secondary-container text-light-on-secondary-container font-label text-label-md">
                        {ev.category}
                      </span>
                      <span className="font-mono text-mono-sm text-light-on-surface-variant">{ev.city}</span>
                    </div>
                    <h3 className="font-title text-title-lg text-light-on-surface">{ev.title}</h3>
                    <p className="text-body-md text-light-on-surface-variant">
                      {ev.venue} · {new Date(ev.startsAt).toLocaleDateString()}
                    </p>
                  </div>
                </div>

                <div className="px-5 pb-5 flex items-center justify-between pt-3 border-t border-light-outline-variant">
                  <span className="font-mono text-mono-md text-light-on-surface">
                    From {formatMoney(minPrice)}
                  </span>
                  <Link
                    to={`/events/${ev.id}`}
                    className="px-3.5 py-1.5 rounded bg-midnight-navy text-light-inverse-on-surface font-label text-label-md hover:opacity-90"
                  >
                    Select tickets
                  </Link>
                </div>
              </article>
            );
          })}
        </div>
      </section>

      {/* Guardian Security Pillars */}
      <section id="trust-security" className="bg-light-surface-container-low border-t border-light-outline-variant py-section-sm">
        <div className="max-w-7xl mx-auto px-gutter-md lg:px-page-margin grid grid-cols-1 md:grid-cols-3 gap-6">
          <div className="bg-light-surface p-5 rounded-md border border-light-outline-variant flex flex-col gap-2">
            <span className="material-symbols-outlined text-electric-blue text-[28px]" aria-hidden="true">
              qr_code_2
            </span>
            <h3 className="font-title text-title-md">30s Rotating Ed25519 QR</h3>
            <p className="text-body-md text-light-on-surface-variant">
              Dynamic cryptographic passes expire every 30 seconds to defeat screenshot resale fraud (T25).
            </p>
          </div>
          <div className="bg-light-surface p-5 rounded-md border border-light-outline-variant flex flex-col gap-2">
            <span className="material-symbols-outlined text-violet-accent text-[28px]" aria-hidden="true">
              credit_card_off
            </span>
            <h3 className="font-title text-title-md">SAQ-A Stripe Checkout</h3>
            <p className="text-body-md text-light-on-surface-variant">
              Card numbers never touch TicketFlow servers; totals are strictly computed server-side (T01/T02).
            </p>
          </div>
          <div className="bg-light-surface p-5 rounded-md border border-light-outline-variant flex flex-col gap-2">
            <span className="material-symbols-outlined text-success text-[28px]" aria-hidden="true">
              passkey
            </span>
            <h3 className="font-title text-title-md">OIDC PKCE + WebAuthn</h3>
            <p className="text-body-md text-light-on-surface-variant">
              Phishing-resistant passkey login via Keycloak with strict CSP, SRI SHA-384, and Trusted Types.
            </p>
          </div>
        </div>
      </section>
    </div>
  );
}
