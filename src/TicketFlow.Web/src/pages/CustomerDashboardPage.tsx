import { useState, type FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { formatMoney } from '../api/client';
import { useAuth } from '../auth/AuthContext';
import { DashboardShell } from '../components/DashboardShell';
import { SHOWCASE_EVENTS } from '../data/mockData';
import { Badge } from '../components/ui';

export function CustomerDashboardPage() {
  const { userName } = useAuth();
  const [question, setQuestion] = useState('');
  const [aiReply, setAiReply] = useState<string | null>(null);

  const askAssistant = (e: FormEvent) => {
    e.preventDefault();
    if (!question.trim()) return;
    setAiReply(
      'Your ticket pass rotates every 30 seconds using Ed25519 signatures. Open "Open QR pass" on your active ticket at the venue gate.',
    );
    setQuestion('');
  };

  const featured = SHOWCASE_EVENTS[0];

  return (
    <DashboardShell
      portal="customer"
      title={`Welcome back, ${userName}`}
      actions={
        <Link
          to="/events"
          className="inline-flex items-center gap-2 px-3.5 py-2 rounded-lg bg-electric-blue text-light-on-primary font-label text-label-md shadow-brand hover:brightness-110 transition duration-state-change"
        >
          <span className="material-symbols-outlined text-[18px]" aria-hidden="true">explore</span>
          <span>Explore events</span>
        </Link>
      }
    >
      {/* Next Event Countdown Banner */}
      <section
        aria-label="Next upcoming event"
        className="relative bg-midnight-navy text-light-inverse-on-surface rounded-2xl overflow-hidden border border-white/10 shadow-elevated"
      >
        <img
          src="/images/hero-stage.png"
          alt="Live event stage atmosphere"
          className="absolute inset-0 w-full h-full object-cover opacity-55"
        />
        <div className="relative bg-gradient-to-r from-midnight-navy via-midnight-navy/90 to-midnight-navy/55 p-6 grid grid-cols-1 lg:grid-cols-12 gap-6 items-center">
          <div className="lg:col-span-7 flex flex-col gap-2">
            <div className="inline-flex items-center gap-2 self-start px-2.5 py-0.5 rounded-full bg-midnight-navy/90 border border-dark-outline">
              <span className="w-1.5 h-1.5 rounded-full bg-success" aria-hidden="true" />
              <span className="font-label text-label-sm text-light-inverse-on-surface">
                Next event · Gate B opens at 19:30
              </span>
            </div>
            <h2 className="font-headline text-headline-md text-light-inverse-on-surface">{featured.title}</h2>
            <p className="font-body text-body-md text-light-inverse-on-surface/85 tabular-nums">
              {featured.venue}, {featured.city} · 2× General Admission
            </p>
          </div>
          <div className="lg:col-span-5 flex flex-wrap items-center lg:justify-end gap-3">
            <div className="flex items-center gap-2 bg-white/[0.06] border border-white/10 backdrop-blur-md rounded-xl px-3 py-2">
              <div className="flex flex-col items-center px-1.5">
                <span className="font-headline text-title-lg text-light-inverse-on-surface tabular-nums">08</span>
                <span className="font-label text-label-sm text-dark-on-surface-variant">Days</span>
              </div>
              <span className="text-dark-on-surface-variant">:</span>
              <div className="flex flex-col items-center px-1.5">
                <span className="font-headline text-title-lg text-light-inverse-on-surface tabular-nums">05</span>
                <span className="font-label text-label-sm text-dark-on-surface-variant">Hrs</span>
              </div>
              <span className="text-dark-on-surface-variant">:</span>
              <div className="flex flex-col items-center px-1.5">
                <span className="font-headline text-title-lg text-light-inverse-on-surface tabular-nums">12</span>
                <span className="font-label text-label-sm text-dark-on-surface-variant">Min</span>
              </div>
            </div>
            <Link
              to={`/tickets/${featured.id}`}
              className="inline-flex items-center justify-center gap-2 px-4 py-2.5 rounded-lg bg-electric-blue text-light-on-primary font-label text-label-lg shadow-brand hover:brightness-110 transition duration-state-change shrink-0"
            >
              <span className="material-symbols-outlined text-[18px]" aria-hidden="true">qr_code_2</span>
              <span>Open QR pass</span>
            </Link>
          </div>
        </div>
      </section>

      {/* Active Passes & AI Assistant */}
      <div className="grid grid-cols-1 lg:grid-cols-12 gap-6">
        <section className="lg:col-span-8 flex flex-col gap-4">
          <div className="flex items-center justify-between">
            <h2 className="font-title text-title-lg">Available digital tickets</h2>
            <Link to="/security" className="font-label text-label-md text-light-primary hover:underline">
              Manage Passkeys &amp; MFA
            </Link>
          </div>
          {SHOWCASE_EVENTS.slice(0, 2).map((ev, idx) => (
            <div
              key={ev.id}
              className="bg-light-surface rounded-2xl border border-light-outline-variant shadow-card overflow-hidden flex flex-col sm:flex-row sm:items-center justify-between gap-4"
            >
              <div className="flex flex-col sm:flex-row sm:items-center gap-4">
                <img
                  src={ev.imageUrl}
                  alt={ev.title}
                  className="sm:w-36 h-32 sm:h-28 object-cover shrink-0"
                />
                <div className="p-4 sm:py-3 sm:px-0 flex flex-col gap-1.5 items-start">
                  <Badge tone="success" dot>
                    Valid · Ed25519 Signed
                  </Badge>
                  <h3 className="font-title text-title-md text-light-on-surface">{ev.title}</h3>
                  <p className="text-body-sm text-light-on-surface-variant">
                    {ev.venue} · Ticket #TF-2026-00{idx + 1}
                  </p>
                </div>
              </div>
              <div className="px-4 pb-4 sm:p-4">
                <Link
                  to={`/tickets/${ev.id}`}
                  className="block px-4 py-2.5 rounded-lg bg-electric-blue text-light-on-primary font-label text-label-md shadow-brand hover:brightness-110 transition duration-state-change text-center whitespace-nowrap"
                >
                  Open QR Pass
                </Link>
              </div>
            </div>
          ))}
        </section>

        {/* UC10 Read-Only AI Assistant */}
        <aside className="lg:col-span-4 bg-light-surface rounded-2xl border border-light-outline-variant shadow-card p-5 flex flex-col gap-3">
          <div className="flex items-center gap-2 font-title text-title-md text-light-on-surface">
            <span className="w-9 h-9 rounded-lg bg-light-primary-container text-light-on-primary-container flex items-center justify-center shrink-0" aria-hidden="true">
              <span className="material-symbols-outlined text-[20px]">smart_toy</span>
            </span>
            <span>Guardian AI Assistant</span>
          </div>
          <p className="text-body-sm text-light-on-surface-variant">
            Answers questions about your orders &amp; venue rules. PII is redacted before external LLM calls (T27).
          </p>
          <form onSubmit={askAssistant} className="flex flex-col gap-2">
            <input
              type="text"
              value={question}
              onChange={(e) => setQuestion(e.target.value)}
              placeholder="Ask about your ticket or order…"
              className="px-3 py-2.5 rounded-lg border border-light-outline-variant bg-light-surface-container-lowest text-body-md transition-shadow focus:outline-none focus:ring-2 focus:ring-electric-blue focus:border-electric-blue"
            />
            <button
              type="submit"
              className="px-4 py-2.5 rounded-lg bg-midnight-navy text-light-inverse-on-surface font-label text-label-md hover:bg-deep-navy transition-colors"
            >
              Ask Assistant
            </button>
          </form>
          {aiReply && (
            <div className="p-3 rounded-lg bg-light-secondary-container text-light-on-secondary-container text-body-sm animate-fade-in-up">
              {aiReply}
            </div>
          )}
        </aside>
      </div>

      {/* Live & Upcoming Near You */}
      <section aria-label="Live and upcoming events near you" className="flex flex-col gap-4">
        <div className="flex items-center justify-between gap-4">
          <div className="flex items-center gap-2">
            <span className="w-2 h-2 rounded-full bg-success" aria-hidden="true" />
            <h2 className="font-title text-title-lg text-light-on-surface">Live &amp; upcoming near you</h2>
          </div>
          <Link to="/events" className="font-label text-label-md text-light-primary hover:underline">
            Explore all events
          </Link>
        </div>
        <div className="grid grid-cols-1 md:grid-cols-3 gap-5">
          {SHOWCASE_EVENTS.slice(2, 5).map((ev) => {
            const minPrice = Math.min(...ev.ticketTypes.map((t) => t.priceCents));
            return (
              <article
                key={ev.id}
                className="group bg-light-surface border border-light-outline-variant rounded-2xl overflow-hidden flex flex-col justify-between shadow-card hover:shadow-card-hover hover:-translate-y-1 transition duration-surface-enter ease-surface-enter"
              >
                <div className="relative overflow-hidden">
                  <img
                    src={ev.imageUrl}
                    alt={ev.title}
                    className="h-36 w-full object-cover transition-transform duration-500 ease-surface-enter group-hover:scale-105"
                  />
                  <span className="absolute top-2.5 left-2.5 px-2.5 py-0.5 rounded-full bg-midnight-navy/85 backdrop-blur-sm text-light-inverse-on-surface font-label text-label-sm">
                    {ev.city}
                  </span>
                </div>
                <div className="p-4 flex items-center justify-between gap-3">
                  <div className="min-w-0">
                    <h3 className="font-title text-title-md text-light-on-surface truncate">{ev.title}</h3>
                    <p className="font-body text-body-sm text-light-on-surface-variant truncate">
                      {ev.venue} · From {formatMoney(minPrice)}
                    </p>
                  </div>
                  <Link
                    to={`/events/${ev.id}`}
                    className="px-3.5 py-1.5 rounded-lg bg-electric-blue text-light-on-primary font-label text-label-sm shadow-brand hover:brightness-110 transition duration-state-change shrink-0"
                  >
                    Book
                  </Link>
                </div>
              </article>
            );
          })}
        </div>
      </section>
    </DashboardShell>
  );
}
