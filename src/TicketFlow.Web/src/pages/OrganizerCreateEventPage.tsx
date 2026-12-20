import { useState, type FormEvent } from 'react';
import { formatMoney } from '../api/client';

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
    <div className="max-w-3xl w-full mx-auto px-gutter-md lg:px-page-margin py-8 flex flex-col gap-6">
      <div>
        <h1 className="font-headline text-headline-lg-mobile md:text-headline-lg">
          Create Event &amp; Ticket Tiers
        </h1>
        <p className="text-body-md text-light-on-surface-variant">
          Smart Pricing suggestions are bounded server-side ({formatMoney(minBoundCents)} – {formatMoney(maxBoundCents)}, T29).
        </p>
      </div>

      <form
        onSubmit={handleSubmit}
        className="bg-light-surface rounded-md border border-light-outline-variant p-6 flex flex-col gap-4"
      >
        <label className="flex flex-col gap-1 text-label-md">
          Event Title
          <input
            type="text"
            required
            value={title}
            onChange={(e) => setTitle(e.target.value)}
            placeholder="e.g. Marrakech Security & Jazz Night"
            className="px-3 py-2 rounded border border-light-outline-variant bg-light-surface-container-lowest text-body-md"
          />
        </label>

        <label className="flex flex-col gap-1 text-label-md">
          Start Date &amp; Time (UTC)
          <input
            type="datetime-local"
            required
            value={startsAt}
            onChange={(e) => setStartsAt(e.target.value)}
            className="px-3 py-2 rounded border border-light-outline-variant bg-light-surface-container-lowest text-body-md"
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
              className="px-3 py-2 rounded border border-light-outline-variant bg-light-surface-container-lowest font-mono text-body-md"
            />
          </label>
          <label className="flex flex-col gap-1 text-label-md">
            Ticket Quantity
            <input
              type="number"
              min={1}
              value={quantity}
              onChange={(e) => setQuantity(Number(e.target.value))}
              className="px-3 py-2 rounded border border-light-outline-variant bg-light-surface-container-lowest font-mono text-body-md"
            />
          </label>
        </div>

        <button
          type="submit"
          className="self-start px-6 py-2.5 rounded bg-electric-blue text-light-on-primary font-label text-label-lg hover:opacity-90"
        >
          Publish Draft Event
        </button>

        {submitted && (
          <div className="p-3 rounded bg-success-container text-on-success-container text-body-sm">
            Draft prepared for <strong>{title}</strong> ({formatMoney(priceCents)} × {quantity} tickets).
          </div>
        )}
      </form>
    </div>
  );
}
