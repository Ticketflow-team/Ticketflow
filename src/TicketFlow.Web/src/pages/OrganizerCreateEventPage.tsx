import { useState, type FormEvent } from 'react';
import { formatMoney } from '../api/client';
import { DashboardShell } from '../components/DashboardShell';

export function OrganizerCreateEventPage() {
  const [title, setTitle] = useState('');
  const [startsAt, setStartsAt] = useState('');
  const [priceCents, setPriceCents] = useState(25000);
  const [quantity, setQuantity] = useState(100);
  const [submitted, setSubmitted] = useState(false);

  // UC12 Smart Pricing server-enforced bounds
  const minBoundCents = 5000;
  const maxBoundCents = 150000;

  const handleSubmit = (e: FormEvent) => {
    e.preventDefault();
    setSubmitted(true);
  };

  return (
    <DashboardShell portal="organizer" title="Create Event & Ticket Tiers">
      <div className="max-w-3xl w-full flex flex-col gap-6">
        <p className="text-body-md text-light-on-surface-variant">
          Smart Pricing suggestions are bounded server-side ({formatMoney(minBoundCents)} – {formatMoney(maxBoundCents)}, T29).
        </p>

      <form
        onSubmit={handleSubmit}
        className="bg-light-surface rounded-2xl border border-light-outline-variant shadow-card p-6 flex flex-col gap-4"
      >
        <label className="flex flex-col gap-1 text-label-md">
          Event Title
          <input
            type="text"
            required
            value={title}
            onChange={(e) => setTitle(e.target.value)}
            placeholder="e.g. Marrakech Security & Jazz Night"
            className="px-3 py-2.5 rounded-lg border border-light-outline-variant bg-light-surface-container-lowest text-body-md transition-shadow focus:outline-none focus:ring-2 focus:ring-electric-blue focus:border-electric-blue"
          />
        </label>

        <label className="flex flex-col gap-1 text-label-md">
          Start Date &amp; Time (UTC)
          <input
            type="datetime-local"
            required
            value={startsAt}
            onChange={(e) => setStartsAt(e.target.value)}
            className="px-3 py-2.5 rounded-lg border border-light-outline-variant bg-light-surface-container-lowest text-body-md transition-shadow focus:outline-none focus:ring-2 focus:ring-electric-blue focus:border-electric-blue"
          />
        </label>

        <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
          <label className="flex flex-col gap-1 text-label-md">
            Price (Integer Cents, MAD)
            <input
              type="number"
              min={minBoundCents}
              max={maxBoundCents}
              value={priceCents}
              onChange={(e) => setPriceCents(Number(e.target.value))}
              className="px-3 py-2.5 rounded-lg border border-light-outline-variant bg-light-surface-container-lowest font-mono text-body-md transition-shadow focus:outline-none focus:ring-2 focus:ring-electric-blue focus:border-electric-blue"
            />
          </label>
          <label className="flex flex-col gap-1 text-label-md">
            Ticket Quantity
            <input
              type="number"
              min={1}
              value={quantity}
              onChange={(e) => setQuantity(Number(e.target.value))}
              className="px-3 py-2.5 rounded-lg border border-light-outline-variant bg-light-surface-container-lowest font-mono text-body-md transition-shadow focus:outline-none focus:ring-2 focus:ring-electric-blue focus:border-electric-blue"
            />
          </label>
        </div>

        <button
          type="submit"
          className="self-start inline-flex items-center gap-2 px-6 py-2.5 rounded-lg bg-electric-blue text-light-on-primary font-label text-label-lg shadow-brand hover:brightness-110 transition duration-state-change"
        >
          <span className="material-symbols-outlined text-[20px]" aria-hidden="true">
            publish
          </span>
          Publish draft event
        </button>

        {submitted && (
          <div className="inline-flex items-start gap-2 p-3.5 rounded-lg bg-success-container text-on-success-container text-body-sm animate-fade-in-up">
            <span className="material-symbols-outlined text-[18px] shrink-0" aria-hidden="true">
              check_circle
            </span>
            <span>
              Draft prepared for <strong>{title}</strong> ({formatMoney(priceCents)} × {quantity} tickets).
            </span>
          </div>
        )}
      </form>
      </div>
    </DashboardShell>
  );
}
