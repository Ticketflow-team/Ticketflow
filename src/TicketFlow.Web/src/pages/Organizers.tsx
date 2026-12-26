import { useState, type FormEvent } from 'react';
import {
  ArrowRight,
  BarChart3,
  Check,
  CheckCircle2,
  ChevronDown,
  Rocket,
  ShieldCheck,
  Sparkles,
  WalletCards,
} from 'lucide-react';
import { Reveal } from '../components/Reveal';

type OrganizersProps = {
  notify: (message: string) => void;
};

const EMAIL_PATTERN = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
const FEATURES = [
  {
    icon: BarChart3,
    title: 'See every sale as it happens',
    text: 'One live view of tickets sold, revenue, check-ins and remaining capacity. No spreadsheets to stitch together.',
    points: ['Live sales feed', 'Tier-by-tier inventory', 'Scan-in progress'],
  },
  {
    icon: ShieldCheck,
    title: 'Fraud checks that work quietly',
    text: 'Duplicate attempts and unusual order patterns are flagged before they reach your door.',
    points: ['Smart order limits', 'Rotating entry codes', 'Clear risk flags'],
  },
  {
    icon: WalletCards,
    title: 'Payouts without the guesswork',
    text: 'Know what you earned and when it lands. Fees are shown up front, with no surprises later.',
    points: ['6% flat fee per ticket', 'Clear payout schedule', 'Downloadable reports'],
  },
];

const STEPS = [
  { number: '01', title: 'Create your event', text: 'Add the essentials: date, venue, story and a few great images.' },
  { number: '02', title: 'Set tiers and prices', text: 'Offer general entry, VIP or a workshop seat. Change availability any time.' },
  { number: '03', title: 'Share and scan', text: 'Share one link. Watch sales roll in. Scan passes at the door in seconds.' },
];

export function Organizers({ notify }: OrganizersProps) {
  const [name, setName] = useState('');
  const [email, setEmail] = useState('');
  const [eventType, setEventType] = useState('Concert');
  const [guests, setGuests] = useState('100 – 300');
  const [error, setError] = useState('');
  const [submitted, setSubmitted] = useState(false);

  function scrollToForm() {
    document.getElementById('host-form')?.scrollIntoView({ behavior: 'smooth', block: 'start' });
  }

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const trimmedName = name.trim();
    const trimmedEmail = email.trim();

    if (trimmedName.length < 2) {
      setError('Please tell us your name or organization.');
      return;
    }
    if (!EMAIL_PATTERN.test(trimmedEmail)) {
      setError('Please enter a valid email address.');
      return;
    }

    setError('');
    setSubmitted(true);
    notify('Preview request saved. Nothing was sent to a server.');
  }

  function resetForm() {
    setName('');
    setEmail('');
    setEventType('Concert');
    setGuests('100 – 300');
    setError('');
    setSubmitted(false);
  }

  return (
    <div className="organizers-page">
      <section className="organizer-hero">
        <div className="organizer-hero-glow" aria-hidden="true" />
        <div className="container">
          <nav className="breadcrumb breadcrumb--light" aria-label="Breadcrumb">
            <a href="#/">Home</a>
            <span aria-hidden="true">/</span>
            <span>For organizers</span>
          </nav>
          <div className="organizer-hero-grid">
            <div className="organizer-hero-copy">
              <span className="pill pill--glass">
                <Sparkles size={14} aria-hidden="true" />
                Ticketing for the people who make Morocco happen
              </span>
              <h1>
                Sell out the room. <em>Keep your peace of mind.</em>
              </h1>
              <p>
                TicketFlow Guardian gives Moroccan organizers one simple place to sell tickets, understand
                their sales and welcome every guest with a pass they can trust.
              </p>
              <div className="organizer-hero-actions">
                <button type="button" className="btn btn-primary btn-lg" onClick={scrollToForm}>
                  Apply to host
                  <ArrowRight size={18} aria-hidden="true" />
                </button>
                <a href="#/events" className="btn btn-outline-light btn-lg">
                  See what&apos;s on
                </a>
              </div>
              <div className="organizer-hero-points">
                <span>
                  <Check size={15} aria-hidden="true" />
                  No setup fee
                </span>
                <span>
                  <Check size={15} aria-hidden="true" />
                  6% per ticket sold
                </span>
                <span>
                  <Check size={15} aria-hidden="true" />
                  Live in under 10 minutes
                </span>
              </div>
            </div>

            <div className="organizer-hero-visual" aria-hidden="true">
              <div className="host-dash-main">
                <div className="host-dash-top">
                  <div>
                    <small>Live overview</small>
                    <strong>Layali Gnaoua · Nights of Essaouira</strong>
                  </div>
                  <span className="host-live">
                    <i />
                    Live
                  </span>
                </div>
                <div className="host-dash-stats">
                  <div>
                    <small>Tickets sold</small>
                    <strong>1,284</strong>
                    <span>of 1,500</span>
                  </div>
                  <div>
                    <small>Revenue</small>
                    <strong>248,500 MAD</strong>
                    <span className="is-up">+24.8%</span>
                  </div>
                </div>
                <div className="host-progress">
                  <div className="host-progress-head">
                    <span>Capacity filled</span>
                    <strong>86%</strong>
                  </div>
                  <div className="host-progress-bar">
                    <span />
                  </div>
                </div>
                <div className="host-orders">
                  <div>
                    <span className="host-order-dot" />
                    <div>
                      <strong>2 × Rampart Terrace</strong>
                      <small>Order TFG-8F2A · just now</small>
                    </div>
                    <strong>1,900 MAD</strong>
                  </div>
                  <div>
                    <span className="host-order-dot host-order-dot--lime" />
                    <div>
                      <strong>1 × Early Entry</strong>
                      <small>Order TFG-7K1P · 1 min ago</small>
                    </div>
                    <strong>550 MAD</strong>
                  </div>
                </div>
              </div>
              <div className="host-float host-float--scan">
                <span>
                  <CheckCircle2 size={18} />
                </span>
                <div>
                  <strong>Guest checked in</strong>
                  <small>Gate B · pass verified</small>
                </div>
              </div>
              <div className="host-float host-float--payout">
                <small>Next payout</small>
                <strong>36,400 MAD</strong>
                <span>Lands Friday</span>
              </div>
            </div>
          </div>
        </div>
      </section>

      <section className="section host-features">
        <div className="container">
          <Reveal>
            <div className="section-head">
              <div>
                <span className="eyebrow">Less admin, more roar</span>
                <h2>
                  Everything you need. <em>Nothing you don&apos;t.</em>
                </h2>
              </div>
              <div className="section-head-side">
                <p>Clear tools for the parts of event day that should be simple.</p>
              </div>
            </div>
          </Reveal>
          <div className="host-feature-grid">
            {FEATURES.map((feature, index) => {
              const Icon = feature.icon;
              return (
                <Reveal key={feature.title} delay={index * 80}>
                  <article className="host-feature-card">
                    <span className="host-feature-icon">
                      <Icon size={24} aria-hidden="true" />
                    </span>
                    <h3>{feature.title}</h3>
                    <p>{feature.text}</p>
                    <ul>
                      {feature.points.map((point) => (
                        <li key={point}>
                          <Check size={14} aria-hidden="true" />
                          {point}
                        </li>
                      ))}
                    </ul>
                  </article>
                </Reveal>
              );
            })}
          </div>
        </div>
      </section>

      <section className="section host-steps-section">
        <div className="container">
          <Reveal>
            <div className="host-steps-card">
              <div className="host-steps-copy">
                <span className="eyebrow eyebrow--light">How it works</span>
                <h2>
                  From idea to doors open in <em>three steps.</em>
                </h2>
                <p>
                  You focus on the room. We handle the tickets, the checks and the numbers behind them.
                </p>
              </div>
              <div className="host-steps-list">
                {STEPS.map((step) => (
                  <div className="host-step" key={step.number}>
                    <span>{step.number}</span>
                    <div>
                      <h3>{step.title}</h3>
                      <p>{step.text}</p>
                    </div>
                  </div>
                ))}
              </div>
            </div>
          </Reveal>
        </div>
      </section>

      <section className="section host-form-section" id="host-form">
        <div className="container">
          <Reveal>
            <div className="host-form-card">
              <div className="host-form-copy">
                <span className="eyebrow">Your turn</span>
                <h2>
                  Have an event in mind? <em>Let&apos;s hear it.</em>
                </h2>
                <p>
                  Tell us a little about what you want to host. In the full product, our team in
                  Casablanca reviews each request and helps you get set up.
                </p>
                <ul className="check-list">
                  <li>
                    <span>
                      <Check size={14} aria-hidden="true" />
                    </span>
                    A real person reads every application
                  </li>
                  <li>
                    <span>
                      <Check size={14} aria-hidden="true" />
                    </span>
                    Most organizers hear back within two working days
                  </li>
                  <li>
                    <span>
                      <Check size={14} aria-hidden="true" />
                    </span>
                    No commitment until your first event goes live
                  </li>
                </ul>
                <div className="host-form-quote">
                  <Rocket size={20} aria-hidden="true" />
                  <p>
                                          "We sold 1,200 tickets in nine days. The best part was not worrying about the door."
                    <span>— Yasmine, Atlas Tech Collective</span>
                  </p>
                </div>
              </div>

              <div className="host-form-panel">
                {submitted ? (
                  <div className="host-form-success" role="status">
                    <span className="success-icon">
                      <Check size={30} aria-hidden="true" />
                    </span>
                    <span className="success-kicker">Preview request saved</span>
                    <h3>Thanks, {name.trim().split(' ')[0]}.</h3>
                    <p>
                      This is a preview form, so nothing left your browser. In the full product, your
                      request for a <strong>{eventType.toLowerCase()}</strong> with about{' '}
                      <strong>{guests}</strong> guests would now be with our organizer team.
                    </p>
                    <button type="button" className="btn btn-primary btn-block" onClick={resetForm}>
                      Send another request
                    </button>
                  </div>
                ) : (
                  <form className="host-form" onSubmit={handleSubmit} noValidate>
                    <div className="host-form-head">
                      <h3>Tell us about your event</h3>
                      <span>Preview form · no data is sent</span>
                    </div>

                    <label className="field">
                      <span>Your name or organization</span>
                      <input
                        type="text"
                        value={name}
                        onChange={(event) => setName(event.target.value)}
                        placeholder="e.g. Atelier 28"
                        autoComplete="name"
                        required
                      />
                    </label>

                    <label className="field">
                      <span>Email address</span>
                      <input
                        type="email"
                        value={email}
                        onChange={(event) => setEmail(event.target.value)}
                        placeholder="you@example.com"
                        autoComplete="email"
                        required
                      />
                    </label>

                    <div className="host-form-row">
                      <label className="field">
                        <span>Event type</span>
                        <div className="field-select">
                          <select value={eventType} onChange={(event) => setEventType(event.target.value)}>
                            <option>Concert</option>
                            <option>Summit</option>
                            <option>Exhibition</option>
                            <option>Workshop</option>
                            <option>Something else</option>
                          </select>
                          <ChevronDown size={16} aria-hidden="true" />
                        </div>
                      </label>

                      <label className="field">
                        <span>Expected guests</span>
                        <div className="field-select">
                          <select value={guests} onChange={(event) => setGuests(event.target.value)}>
                            <option>Up to 100</option>
                            <option>100 – 300</option>
                            <option>300 – 1,000</option>
                            <option>1,000+</option>
                          </select>
                          <ChevronDown size={16} aria-hidden="true" />
                        </div>
                      </label>
                    </div>

                    {error && (
                      <p className="form-error" role="alert">
                        {error}
                      </p>
                    )}

                    <button type="submit" className="btn btn-primary btn-lg btn-block">
                      Save my preview request
                      <ArrowRight size={18} aria-hidden="true" />
                    </button>
                    <p className="host-form-note">
                      <ShieldCheck size={14} aria-hidden="true" />
                      Nothing is sent or stored on a server. Your details stay on this page.
                    </p>
                  </form>
                )}
              </div>
            </div>
          </Reveal>
        </div>
      </section>
    </div>
  );
}
