import { useEffect, useMemo, useState, type CSSProperties } from 'react';
import {
  ArrowRight,
  ArrowUpRight,
  BadgeDollarSign,
  Check,
  CreditCard,
  QrCode,
  ShieldCheck,
  Star,
  Timer,
  TrendingUp,
} from 'lucide-react';
import { CATEGORIES, EVENTS, countByCategory, type Category } from '../data/events';
import { CATEGORY_META } from '../lib/categories';
import { money } from '../lib/format';
import { EventCard } from '../components/EventCard';
import { QrArt } from '../components/QrArt';
import { Reveal } from '../components/Reveal';
import { SearchBar } from '../components/SearchBar';

type HomeProps = {
  savedIds: string[];
  onToggleSave: (eventId: string) => void;
  onSearch: (query: string, category: string) => void;
};

const MARQUEE_ITEMS = ['Live concerts', 'Tech summits', 'Art exhibitions', 'Hands-on workshops', 'Festival nights', 'Coast to coast'];
const DASH_BARS = [34, 48, 42, 60, 52, 68, 62, 80, 72, 88, 78, 96];
const AVATARS = [
  { initials: 'SR', tone: 'blue' },
  { initials: 'YB', tone: 'lime' },
  { initials: 'LM', tone: 'peach' },
  { initials: 'AK', tone: 'violet' },
];

export function Home({ savedIds, onToggleSave, onSearch }: HomeProps) {
  const [featuredCategory, setFeaturedCategory] = useState<'All' | Category>('All');
  const [heroIndex, setHeroIndex] = useState(0);

  useEffect(() => {
    const timer = window.setInterval(() => {
      setHeroIndex((prev) => (prev + 1) % EVENTS.length);
    }, 5000);
    return () => window.clearInterval(timer);
  }, []);

  const heroEvent = EVENTS[heroIndex];

  const featuredEvents = useMemo(() => {
    const pool = featuredCategory === 'All' ? EVENTS : EVENTS.filter((event) => event.category === featuredCategory);
    return pool.slice(0, 6);
  }, [featuredCategory]);

  const featureFirst = featuredCategory === 'All' && featuredEvents.length > 1;
  const heroPrice = Math.min(...heroEvent.tiers.map((tier) => tier.price));

  return (
    <>
      <section className="hero">
        <div className="hero-glow" aria-hidden="true" />
        <div className="hero-grid-lines" aria-hidden="true" />
        <div className="container hero-inner">
          <div className="hero-grid">
            <div className="hero-copy">
              <span className="pill pill--glass hero-pill">
                <i className="live-dot" aria-hidden="true" />
Verified event ticketing · Morocco 2027 season
              </span>
              <h1>
                Be there when <em>it happens.</em>
              </h1>
              <p className="hero-lead">
                From Gnawa nights in Essaouira to rooftop jazz in Rabat. Concerts, summits, exhibitions
                and workshops across Morocco — every ticket verified, every price locked in dirham.
              </p>

              <SearchBar onSearch={onSearch} />

              <div className="hero-trending">
                <span>Trending now</span>
                <button type="button" onClick={() => onSearch('Gnaoua', 'All')}>
                  Gnaoua
                </button>
                <button type="button" onClick={() => onSearch('Tech Summit', 'All')}>
                  Tech Summit
                </button>
                <button type="button" onClick={() => onSearch('Zellige', 'All')}>
                  Zellige
                </button>
              </div>

              <div className="hero-proof">
                <div className="avatar-stack" aria-hidden="true">
                  {AVATARS.map((avatar) => (
                    <span key={avatar.initials} className={`avatar avatar--${avatar.tone}`}>
                      {avatar.initials}
                    </span>
                  ))}
                  <span className="avatar avatar--more">+</span>
                </div>
                <div>
                  <div className="stars" aria-label="Rated 4.9 out of 5">
                    {[0, 1, 2, 3, 4].map((star) => (
                      <Star key={star} size={13} fill="currentColor" aria-hidden="true" />
                    ))}
                    <strong>4.9</strong>
                  </div>
                  <p>Loved by 12,000+ event-goers across Morocco</p>
                </div>
              </div>
            </div>

            <div className="hero-visual">
              <div className="hero-art">
                <img
                  src={heroEvent.image}
                  alt={heroEvent.imageAlt}
                />
                <div className="hero-art-shade" aria-hidden="true" />
                <span className="glass-pill hero-art-pill">
                  <i className="live-dot" aria-hidden="true" />
                  Featured · {heroEvent.category} ({heroIndex + 1}/{EVENTS.length})
                </span>
                <div className="hero-art-caption">
                  <span>{heroEvent.day} · {heroEvent.month} · {heroEvent.city.toUpperCase()}</span>
                  <p>
                    {heroEvent.title.split(':')[0]}
                  </p>
                </div>
              </div>

              <div className="hero-float">
                <span className="hero-float-icon">
                  <ShieldCheck size={19} aria-hidden="true" />
                </span>
                <div>
                  <strong>Entry verified</strong>
                  <small>Rotating pass · refreshes every 30s</small>
                </div>
              </div>

              <a className="hero-ticket" href={`#/events/${heroEvent.slug}`}>
                <span className="hero-ticket-date" aria-hidden="true">
                  <strong>{heroEvent.day}</strong>
                  <span>{heroEvent.month}</span>
                </span>
                <span className="hero-ticket-info">
                  <small>Featured in {heroEvent.city}</small>
                  <strong>{heroEvent.title.split(':')[0]}</strong>
                  <span>
                    {heroEvent.venue} · From {money(heroPrice)}
                  </span>
                </span>
                <span className="hero-ticket-go" aria-hidden="true">
                  <ArrowUpRight size={20} />
                </span>
              </a>
            </div>
          </div>

          <div className="hero-trust">
            <div>
              <strong>30s</strong>
              <span>Rotating QR entry</span>
            </div>
            <div>
              <strong>0</strong>
              <span>Card numbers stored</span>
            </div>
            <div>
              <strong>SHA-384</strong>
              <span>Integrity on every asset</span>
            </div>
            <div>
              <strong>100%</strong>
              <span>Server-locked pricing</span>
            </div>
          </div>
        </div>
      </section>

      <section className="section featured-section">
        <div className="container">
          <Reveal>
            <div className="section-head">
              <div>
                <span className="eyebrow">Curated for the curious</span>
                <h2>
                  Don&apos;t just go out. <em>Go somewhere unforgettable.</em>
                </h2>
              </div>
              <div className="section-head-side">
                <p>Hand-picked events with verified tickets and a little extra spark.</p>
                <a href="#/events" className="text-link">
                  Explore all events
                  <ArrowRight size={17} aria-hidden="true" />
                </a>
              </div>
            </div>
          </Reveal>

          <div className="filter-pills" role="group" aria-label="Filter featured events by category">
            <button
              type="button"
              className={`filter-pill ${featuredCategory === 'All' ? 'is-active' : ''}`}
              aria-pressed={featuredCategory === 'All'}
              onClick={() => setFeaturedCategory('All')}
            >
              All events
            </button>
            {CATEGORIES.map((category) => (
              <button
                key={category}
                type="button"
                className={`filter-pill ${featuredCategory === category ? 'is-active' : ''}`}
                aria-pressed={featuredCategory === category}
                onClick={() => setFeaturedCategory(category)}
              >
                {category}
              </button>
            ))}
          </div>

          <div className="events-grid">
            {featuredEvents.map((event, index) => (
              <Reveal
                key={event.id}
                className={`event-cell ${featureFirst && index === 0 ? 'event-cell--featured' : ''}`}
                delay={Math.min(index, 4) * 70}
              >
                <EventCard
                  event={event}
                  saved={savedIds.includes(event.id)}
                  onToggleSave={onToggleSave}
                  featured={featureFirst && index === 0}
                />
              </Reveal>
            ))}
          </div>
        </div>
      </section>

      <div className="marquee" aria-hidden="true">
        <div className="marquee-track">
          {[0, 1].map((copy) => (
            <div className="marquee-group" key={copy}>
              {MARQUEE_ITEMS.map((item) => (
                <span key={`${copy}-${item}`}>
                  {item}
                  <i>✦</i>
                </span>
              ))}
            </div>
          ))}
        </div>
      </div>

      <section className="section categories-section" id="categories">
        <div className="container">
          <Reveal>
            <div className="section-head">
              <div>
                <span className="eyebrow">Pick your kind of evening</span>
                <h2>
                  Find your kind of <em>electric.</em>
                </h2>
              </div>
              <div className="section-head-side">
                <p>Four ways to spend a day or a night in Morocco. One place to find them all.</p>
              </div>
            </div>
          </Reveal>

          <div className="category-grid">
            {CATEGORIES.map((category, index) => {
              const meta = CATEGORY_META[category];
              const Icon = meta.icon;
              return (
                <Reveal key={category} delay={index * 80}>
                  <a href={`#/events?category=${encodeURIComponent(category)}`} className={`category-tile category-tile--${meta.slug}`}>
                    <div className="category-tile-top">
                      <span className="category-icon">
                        <Icon size={24} aria-hidden="true" />
                      </span>
                      <span className="category-count">
                        {countByCategory(category)} {countByCategory(category) === 1 ? 'event' : 'events'}
                      </span>
                    </div>
                    <div className="category-tile-copy">
                      <h3>{category}</h3>
                      <p>{meta.blurb}</p>
                    </div>
                    <span className="category-arrow" aria-hidden="true">
                      <ArrowUpRight size={20} />
                    </span>
                  </a>
                </Reveal>
              );
            })}
          </div>
        </div>
      </section>

      <section className="section trust-section">
        <div className="trust-glow" aria-hidden="true" />
        <div className="container trust-grid">
          <Reveal>
            <div className="trust-copy">
              <span className="eyebrow eyebrow--light">The Guardian standard</span>
              <h2>
                A night to remember. <em>Zero</em> what-ifs.
              </h2>
              <p className="trust-lead">
                Great events should feel effortless. From Essaouira to Agadir, we make every ticket,
                price and entry check harder to break.
              </p>

              <ul className="trust-list">
                <li>
                  <span className="trust-icon">
                    <QrCode size={21} aria-hidden="true" />
                  </span>
                  <div>
                    <strong>Passes that stay ahead of fraud</strong>
                    <p>Your entry code changes every 30 seconds. A screenshot is not a ticket.</p>
                  </div>
                </li>
                <li>
                  <span className="trust-icon">
                    <BadgeDollarSign size={21} aria-hidden="true" />
                  </span>
                  <div>
                    <strong>One clear price, locked in</strong>
                    <p>The server sets every price and checks availability. What you see is what you pay.</p>
                  </div>
                </li>
                <li>
                  <span className="trust-icon">
                    <CreditCard size={21} aria-hidden="true" />
                  </span>
                  <div>
                    <strong>Payments without the worry</strong>
                    <p>Card details go straight to the payment provider. They never touch our servers.</p>
                  </div>
                </li>
              </ul>
            </div>
          </Reveal>

          <Reveal delay={120}>
            <div className="phone-stage">
              <div className="phone-orbit phone-orbit--one" aria-hidden="true" />
              <div className="phone-orbit phone-orbit--two" aria-hidden="true" />

              <div className="phone">
                <span className="phone-notch" aria-hidden="true" />
                <div className="phone-screen">
                  <div className="phone-pass-media">
                    <img src="/images/event-gnaoua.jpg" alt="" />
                    <span className="pill pill--glass">Entry pass</span>
                  </div>
                  <div className="phone-pass-body">
                    <small>{heroEvent.dateLabel} · {heroEvent.timeLabel}</small>
                    <h3>{heroEvent.title}</h3>
                    <p>
                      {heroEvent.venue} · {heroEvent.city}
                    </p>
                    <div className="phone-pass-row">
                      <span>{heroEvent.tiers[0].name}</span>
                      <span>× 1</span>
                    </div>
                    <div className="phone-cut" aria-hidden="true">
                      <i />
                      <span />
                      <i />
                    </div>
                    <div className="phone-qr">
                      <QrArt seed="TFG-LAYALI-GNAOUA-2027-DEMO" />
                    </div>
                    <span className="phone-code">TFG · MA-8F2A</span>
                  </div>
                </div>
              </div>

              <div className="float-chip float-chip--verified">
                <span className="chip-icon chip-icon--lime">
                  <ShieldCheck size={19} aria-hidden="true" />
                </span>
                <div>
                  <strong>Entry verified</strong>
                  <small>Gate B · 20:14</small>
                </div>
              </div>

              <div className="float-chip float-chip--timer">
                <span className="chip-icon chip-icon--blue">
                  <Timer size={19} aria-hidden="true" />
                </span>
                <div>
                  <strong>New code in 24s</strong>
                  <small>Refreshes every 30s</small>
                </div>
              </div>
            </div>
          </Reveal>
        </div>
      </section>

      <section className="section organizer-section" id="organizers">
        <div className="container">
          <Reveal>
            <div className="organizer-card">
              <div className="organizer-copy">
                <span className="eyebrow">For organizers</span>
                <h2>
                  You bring the moment. <em>We&apos;ll bring the crowd.</em>
                </h2>
                <p>
                  From the first ticket to the final scan at your door, get one clear view of your event.
                  Sell smarter, spot fraud earlier and get paid without the guesswork.
                </p>
                <ul className="check-list">
                  <li>
                    <span>
                      <Check size={14} aria-hidden="true" />
                    </span>
                    Live sales and check-in dashboard
                  </li>
                  <li>
                    <span>
                      <Check size={14} aria-hidden="true" />
                    </span>
                    Simple, transparent payouts
                  </li>
                  <li>
                    <span>
                      <Check size={14} aria-hidden="true" />
                    </span>
                    Built-in anti-fraud checks
                  </li>
                </ul>
                <div className="organizer-actions">
                  <a href="#/organizers" className="btn btn-primary btn-lg">
                    Explore organizer tools
                    <ArrowRight size={18} aria-hidden="true" />
                  </a>
                  <span className="organizer-note">No setup fee · 6% per ticket</span>
                </div>
              </div>

              <div className="organizer-visual" aria-hidden="true">
                <div className="dash-card">
                  <div className="dash-head">
                    <span>Ticket sales</span>
                    <small>Last 14 days</small>
                  </div>
                  <div className="dash-value">
                    <strong>248,500 MAD</strong>
                    <span>
                      <TrendingUp size={14} aria-hidden="true" />
                      +24.8%
                    </span>
                  </div>
                  <div className="dash-chart">
                    {DASH_BARS.map((height, index) => (
                      <span
                        key={index}
                        className={index === DASH_BARS.length - 1 ? 'is-current' : ''}
                        style={{ '--h': `${height}%` } as CSSProperties}
                      />
                    ))}
                  </div>
                  <div className="dash-foot">
                    <div className="avatar-stack avatar-stack--small">
                      <span className="avatar avatar--blue">S</span>
                      <span className="avatar avatar--peach">M</span>
                      <span className="avatar avatar--lime">Y</span>
                    </div>
                    <span>
                      <strong>1,284</strong> tickets sold
                    </span>
                  </div>
                </div>

                <div className="dash-float-card">
                  <span className="dash-float-dot" />
                  <div>
                    <small>New order · just now</small>
                    <strong>2 × Rampart Terrace</strong>
                  </div>
                  <span className="dash-float-price">1,900 MAD</span>
                </div>

                <div className="dash-mini-card">
                  <span className="dash-mini-icon">
                    <ShieldCheck size={18} aria-hidden="true" />
                  </span>
                  <div>
                    <strong>All clear</strong>
                    <small>0 suspicious orders</small>
                  </div>
                </div>
              </div>
            </div>
          </Reveal>
        </div>
      </section>

      <section className="voices-section">
        <div className="container voices-grid">
          <Reveal>
            <div className="voices-quote">
              <span className="quote-mark" aria-hidden="true">
                “
              </span>
              <blockquote>
                I had my ticket in my wallet in under a minute, and the scan at the door in Essaouira was
                instant. <em>It just felt easy.</em>
              </blockquote>
              <div className="voices-author">
                <span className="avatar avatar--blue">SR</span>
                <div>
                  <strong>Salma R.</strong>
                  <small>Layali Gnaoua attendee</small>
                </div>
              </div>
            </div>
          </Reveal>
          <Reveal delay={120}>
            <div className="voices-side">
              <div className="rating-card">
                <div className="rating-num">
                  4.9<span>/5</span>
                </div>
                <div>
                  <div className="stars" aria-label="Rated 4.9 out of 5">
                    {[0, 1, 2, 3, 4].map((star) => (
                      <Star key={star} size={15} fill="currentColor" aria-hidden="true" />
                    ))}
                  </div>
                  <p>from 2,400+ event-goers</p>
                </div>
              </div>
              <div className="voices-stat">
                <strong>98%</strong>
                <span>find something worth going out for in under two minutes</span>
              </div>
            </div>
          </Reveal>
        </div>
      </section>
    </>
  );
}
