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
      {/* Hero */}
      <section className="relative bg-midnight-navy text-light-inverse-on-surface overflow-hidden">
        <img
          src="/images/hero-stage.png"
          alt="Live concert hall illuminated in deep midnight blue"
          className="absolute inset-0 w-full h-full object-cover opacity-40"
        />
        <div className="absolute inset-0 bg-gradient-to-r from-midnight-navy via-midnight-navy/92 to-deep-navy/70" />
        <div
          className="absolute -top-32 -right-24 w-[32rem] h-[32rem] rounded-full bg-electric-blue/20 blur-3xl pointer-events-none"
          aria-hidden="true"
        />
        <div className="relative max-w-7xl mx-auto px-gutter-md lg:px-page-margin py-section-sm lg:py-section-lg flex flex-col gap-8">
          <div className="max-w-2xl flex flex-col gap-5 animate-fade-in-up">
            <h1 className="font-display text-display-lg-mobile md:text-display-lg text-light-inverse-on-surface">
              Ticketing built on <span className="text-gradient-brand">verified trust</span>
            </h1>
            <p className="font-body text-body-lg text-light-inverse-on-surface/80 max-w-prose">
              Discover live concerts, summits, and cultural gatherings with server-authoritative pricing,
              Stripe SAQ-A checkout, and passkey-secured rotating QR tickets.
            </p>
          </div>

          <form
            onSubmit={handleSearch}
            className="bg-light-surface text-light-on-surface rounded-xl p-2.5 border border-white/10 grid grid-cols-1 md:grid-cols-12 gap-2.5 items-center shadow-elevated"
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
                className="w-full pl-10 pr-4 py-2.5 rounded-lg border border-light-outline-variant bg-light-surface-container-lowest text-body-md transition-shadow focus:outline-none focus:ring-2 focus:ring-electric-blue focus:border-electric-blue"
              />
            </div>
            <button
              type="submit"
              className="md:col-span-3 py-2.5 px-5 rounded-lg bg-electric-blue text-light-on-primary font-label text-label-lg shadow-brand hover:brightness-110 transition duration-state-change"
            >
              Find events
            </button>
          </form>

          {/* Capabilities band */}
          <dl className="grid grid-cols-2 lg:grid-cols-4 gap-px rounded-xl overflow-hidden border border-white/10 bg-white/[0.04]">
            {CAPABILITIES.map((cap) => (
              <div key={cap.label} className="bg-midnight-navy/40 px-5 py-4 flex flex-col gap-1">
                <dt className="font-display text-headline-md text-gradient-brand">{cap.value}</dt>
                <dd className="font-body text-body-sm text-light-inverse-on-surface/70">{cap.label}</dd>
              </div>
            ))}
          </dl>
        </div>
      </section>

      {/* Featured Events */}
      <section className="max-w-7xl w-full mx-auto px-gutter-md lg:px-page-margin py-section-sm flex flex-col gap-8">
        <SectionHeading
          eyebrow="On sale now"
          title="Featured events"
          description="Hand-picked events with verified organizers and fraud-resistant tickets."
          action={
            <Link to="/events" className="font-label text-label-lg text-light-primary hover:underline self-start">
              View all events →
            </Link>
          }
        />

        <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
          {SHOWCASE_EVENTS.slice(0, 6).map((ev) => {
            const minPrice = Math.min(...ev.ticketTypes.map((t) => t.priceCents));
            return (
              <article
                key={ev.id}
                className="group bg-light-surface rounded-2xl border border-light-outline-variant overflow-hidden flex flex-col justify-between shadow-card hover:shadow-card-hover hover:-translate-y-1 transition duration-surface-enter ease-surface-enter"
              >
                <div>
                  <div className="relative h-48 w-full overflow-hidden bg-midnight-navy">
                    <img
                      src={ev.imageUrl}
                      alt={ev.title}
                      className="w-full h-full object-cover transition-transform duration-500 ease-surface-enter group-hover:scale-105"
                    />
                    <span className="absolute top-3 left-3">
                      <Badge tone="neutral">
                        <span className="text-light-inverse-on-surface">{ev.badge}</span>
                      </Badge>
                    </span>
                  </div>
                  <div className="p-5 flex flex-col gap-2">
                    <div className="flex items-center justify-between">
                      <Badge tone="secondary">{ev.category}</Badge>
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
                    className="px-3.5 py-1.5 rounded-lg bg-midnight-navy text-light-inverse-on-surface font-label text-label-md hover:bg-deep-navy transition-colors"
                  >
                    Select tickets
                  </Link>
                </div>
              </article>
            );
          })}
        </div>
      </section>

      {/* Categories */}
      <section className="bg-light-surface-container-low border-y border-light-outline-variant py-section-sm">
        <div className="max-w-7xl mx-auto px-gutter-md lg:px-page-margin flex flex-col gap-8">
          <SectionHeading eyebrow="Browse by interest" title="Explore categories" />
          <div className="grid grid-cols-2 md:grid-cols-3 lg:grid-cols-6 gap-4">
            {categories.map((cat) => (
              <Link
                key={cat.name}
                to={`/events?category=${encodeURIComponent(cat.name)}`}
                className="group bg-light-surface rounded-2xl border border-light-outline-variant p-5 flex flex-col items-center text-center gap-3 shadow-card hover:shadow-card-hover hover:-translate-y-1 transition duration-surface-enter ease-surface-enter"
              >
                <span className="w-12 h-12 rounded-xl bg-light-primary-container text-light-on-primary-container flex items-center justify-center transition-colors group-hover:bg-electric-blue group-hover:text-light-on-primary">
                  <span className="material-symbols-outlined text-[24px]" aria-hidden="true">
                    {CATEGORY_ICONS[cat.name] ?? 'event'}
                  </span>
                </span>
                <div className="flex flex-col">
                  <span className="font-title text-title-md text-light-on-surface">{cat.name}</span>
                  <span className="font-body text-body-sm text-light-on-surface-variant">
                    {cat.count} event{cat.count > 1 ? 's' : ''}
                  </span>
                </div>
              </Link>
            ))}
          </div>
        </div>
      </section>

      {/* How it works */}
      <section className="max-w-7xl w-full mx-auto px-gutter-md lg:px-page-margin py-section-sm flex flex-col gap-8">
        <SectionHeading
          eyebrow="From discovery to the door"
          title="How TicketFlow works"
          description="Four steps, each backed by a server-side control — not a client-side promise."
        />
        <ol className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-6">
          {STEPS.map((step, i) => (
            <li
              key={step.title}
              className="relative bg-light-surface rounded-2xl border border-light-outline-variant p-6 shadow-card flex flex-col gap-4"
            >
              <div className="flex items-center justify-between">
                <span className="w-12 h-12 rounded-xl bg-light-primary-container text-light-on-primary-container flex items-center justify-center">
                  <span className="material-symbols-outlined text-[26px]" aria-hidden="true">
                    {step.icon}
                  </span>
                </span>
                <span className="font-display text-headline-lg text-light-outline-variant">
                  {String(i + 1).padStart(2, '0')}
                </span>
              </div>
              <div className="flex flex-col gap-2">
                <h3 className="font-title text-title-md text-light-on-surface">{step.title}</h3>
                <p className="text-body-md text-light-on-surface-variant">{step.body}</p>
              </div>
            </li>
          ))}
        </ol>
      </section>

      {/* Guardian Security Pillars */}
      <section
        id="trust-security"
        className="scroll-mt-20 bg-light-surface-container-low border-t border-light-outline-variant py-section-sm"
      >
        <div className="max-w-7xl mx-auto px-gutter-md lg:px-page-margin flex flex-col gap-8">
          <SectionHeading
            eyebrow="Guardian security model"
            title="Security engineered into every transaction"
            description="The AI proposes, a server-side rule or a human decides. Each control below maps to a tracked STRIDE threat reference."
          />
          <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
            {[
              {
                icon: 'qr_code_2',
                title: '30s Rotating Ed25519 QR',
                body: 'Dynamic cryptographic passes expire every 30 seconds to defeat screenshot resale fraud (T25).',
                tile: 'bg-light-primary-container text-light-on-primary-container',
              },
              {
                icon: 'credit_card_off',
                title: 'SAQ-A Stripe Checkout',
                body: 'Card numbers never touch TicketFlow servers; totals are strictly computed server-side (T01/T02).',
                tile: 'bg-light-secondary-container text-light-on-secondary-container',
              },
              {
                icon: 'passkey',
                title: 'OIDC PKCE + WebAuthn',
                body: 'Phishing-resistant passkey login via Keycloak with strict CSP, SRI SHA-384, and Trusted Types.',
                tile: 'bg-success-container text-on-success-container',
              },
            ].map((pillar) => (
              <div
                key={pillar.title}
                className="group bg-light-surface p-6 rounded-2xl border border-light-outline-variant shadow-card hover:shadow-card-hover hover:-translate-y-1 transition duration-surface-enter ease-surface-enter flex flex-col gap-4"
              >
                <span
                  className={`w-12 h-12 rounded-xl flex items-center justify-center ${pillar.tile}`}
                  aria-hidden="true"
                >
                  <span className="material-symbols-outlined text-[26px]">{pillar.icon}</span>
                </span>
                <div className="flex flex-col gap-2">
                  <h3 className="font-title text-title-md text-light-on-surface">{pillar.title}</h3>
                  <p className="text-body-md text-light-on-surface-variant">{pillar.body}</p>
                </div>
              </div>
            ))}
          </div>
        </div>
      </section>

      {/* CTA band */}
      <section className="px-gutter-md lg:px-page-margin py-section-sm">
        <div className="relative max-w-7xl mx-auto overflow-hidden rounded-3xl bg-brand-gradient px-8 py-12 lg:px-16 lg:py-16">
          <div
            className="absolute -top-20 -right-10 w-80 h-80 rounded-full bg-white/10 blur-3xl pointer-events-none"
            aria-hidden="true"
          />
          <div className="relative flex flex-col lg:flex-row lg:items-center lg:justify-between gap-6">
            <div className="max-w-xl flex flex-col gap-3 text-light-on-primary">
              <h2 className="font-display text-headline-lg-mobile md:text-headline-lg">
                Host your next event on Guardian
              </h2>
              <p className="font-body text-body-lg text-light-on-primary/85">
                Server-authoritative pricing, fraud-resistant tickets, and a DevSecOps pipeline built in from
                day one.
              </p>
            </div>
            <Link
              to="/organizer"
              className="inline-flex items-center justify-center gap-2 self-start lg:self-auto px-6 py-3 rounded-lg bg-light-surface text-light-on-surface font-label text-label-lg shadow-elevated hover:bg-light-surface-container-low transition-colors"
            >
              <span className="material-symbols-outlined text-[20px]" aria-hidden="true">
                storefront
              </span>
              For organizers
            </Link>
          </div>
        </div>
      </section>
    </div>
  );
}
