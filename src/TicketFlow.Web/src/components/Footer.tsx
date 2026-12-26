import { useState, type FormEvent } from 'react';
import { ArrowRight, CheckCircle2, ShieldCheck } from 'lucide-react';
import { CATEGORIES } from '../data/events';
import { Logo } from './Logo';

type FooterProps = {
  notify: (message: string) => void;
};

const EMAIL_PATTERN = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

export function Footer({ notify }: FooterProps) {
  const [email, setEmail] = useState('');
  const [error, setError] = useState('');

  function handleSubscribe(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const value = email.trim();
    if (!EMAIL_PATTERN.test(value)) {
      setError('Enter a valid email address.');
      return;
    }
    setError('');
    setEmail('');
    notify("You're on the list. Good things are coming.");
  }

  return (
    <footer className="site-footer">
      <div className="container">
        <div className="footer-grid">
          <div className="footer-brand">
            <Logo theme="light" />
            <p>
              From Tangier to Agadir: live events, verified tickets and entry you can trust. We bring
              the best events together in one place.
            </p>
            <span className="footer-badge">
              <ShieldCheck size={15} aria-hidden="true" />
              Built with security in mind
            </span>
          </div>

          <div className="footer-col">
            <h3>Explore</h3>
            <a href="#/events">All events</a>
            {CATEGORIES.map((category) => (
              <a key={category} href={`#/events?category=${encodeURIComponent(category)}`}>
                {category}
              </a>
            ))}
          </div>

          <div className="footer-col">
            <h3>Your account</h3>
            <a href="#/tickets">My tickets</a>
            <a href="#/tickets?tab=saved">Saved events</a>
            <a href="#/organizers">For organizers</a>
            <span className="footer-muted">
              <CheckCircle2 size={14} aria-hidden="true" />
              Demo checkout, no real charges
            </span>
          </div>

          <div className="footer-news">
            <h3>The good stuff, first.</h3>
            <p>New events, early-bird tickets and city picks. One short email, every other week.</p>
            <form className="newsletter-form" onSubmit={handleSubscribe} noValidate>
              <label className="sr-only" htmlFor="newsletter-email">
                Email address
              </label>
              <input
                id="newsletter-email"
                type="email"
                placeholder="you@example.ma"
                value={email}
                onChange={(event) => setEmail(event.target.value)}
                aria-invalid={Boolean(error)}
                aria-describedby={error ? 'newsletter-error' : undefined}
                autoComplete="email"
              />
              <button type="submit" aria-label="Subscribe to the newsletter">
                <ArrowRight size={19} aria-hidden="true" />
              </button>
            </form>
            {error && (
              <span className="newsletter-error" id="newsletter-error" role="alert">
                {error}
              </span>
            )}
          </div>
        </div>

        <div className="footer-bottom">
          <span>© 2027 TicketFlow Guardian. All rights reserved.</span>
          <span className="footer-bottom-status">
            <i aria-hidden="true" />
            Front-end preview · Demo data · Prices in MAD
          </span>
        </div>
      </div>
    </footer>
  );
}
