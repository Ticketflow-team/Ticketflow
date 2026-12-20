import { useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { formatMoney } from '../api/client';
import { SHOWCASE_EVENTS } from '../data/mockData';

export function EventDetailsPage() {
  const { id } = useParams();
  const navigate = useNavigate();
  const event = SHOWCASE_EVENTS.find((e) => e.id === id) ?? SHOWCASE_EVENTS[0];

  const [quantities, setQuantities] = useState<Record<string, number>>(() => ({
    [event.ticketTypes[0].id]: 1,
  }));

  const updateQty = (ticketTypeId: string, delta: number, max: number) => {
    setQuantities((prev) => {
      const next = Math.max(0, Math.min(max, (prev[ticketTypeId] ?? 0) + delta));
      return { ...prev, [ticketTypeId]: next };
    });
  };

  const selectedItems = event.ticketTypes
    .map((t) => ({ type: t, quantity: quantities[t.id] ?? 0 }))
    .filter((x) => x.quantity > 0);

  const estimatedTotalCents = selectedItems.reduce(
    (sum, item) => sum + item.type.priceCents * item.quantity,
    0,
  );

  const proceedToCheckout = () => {
    navigate('/checkout', {
      state: {
        eventId: event.id,
        eventTitle: event.title,
        items: selectedItems.map((i) => ({
          ticketTypeId: i.type.id,
          name: i.type.name,
          quantity: i.quantity,
          priceCents: i.type.priceCents,
          currency: i.type.currency,
        })),
      },
    });
  };

  return (
    <div className="max-w-5xl w-full mx-auto px-gutter-md lg:px-page-margin py-8 flex flex-col gap-6">
      <div className="relative bg-midnight-navy text-light-inverse-on-surface rounded-md overflow-hidden border border-dark-outline-variant">
        <img
          src={event.imageUrl}
          alt={event.title}
          className="absolute inset-0 w-full h-full object-cover opacity-40"
        />
        <div className="relative bg-gradient-to-t from-midnight-navy via-midnight-navy/85 to-midnight-navy/60 p-6 md:p-8 flex flex-col gap-3">
          <span className="self-start px-2.5 py-0.5 rounded-full bg-violet-accent text-light-on-secondary font-label text-label-md">
            {event.badge}
          </span>
          <h1 className="font-headline text-headline-lg-mobile md:text-headline-lg">{event.title}</h1>
          <p className="text-body-lg text-dark-on-surface-variant">
            {event.venue}, {event.city} · {new Date(event.startsAt).toLocaleString()}
          </p>
          <p className="text-body-md text-light-inverse-on-surface/90 max-w-2xl">{event.description}</p>
        </div>
      </div>

      <div className="bg-light-surface rounded-md border border-light-outline-variant p-6 flex flex-col gap-4">
        <h2 className="font-title text-title-lg">Select Tickets</h2>
        {event.ticketTypes.map((tt) => {
          const qty = quantities[tt.id] ?? 0;
          return (
            <div
              key={tt.id}
              className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 p-4 rounded border border-light-outline-variant bg-light-surface-container-low"
            >
              <div>
                <h3 className="font-title text-title-md">{tt.name}</h3>
                <p className="text-body-sm text-light-on-surface-variant">
                  {formatMoney(tt.priceCents, tt.currency)} · {tt.availableQuantity} remaining
                </p>
              </div>
              <div className="flex items-center gap-3">
                <button
                  type="button"
                  onClick={() => updateQty(tt.id, -1, tt.availableQuantity)}
                  className="w-8 h-8 rounded border border-light-outline-variant bg-light-surface font-label"
                  aria-label={`Decrease ${tt.name}`}
                >
                  -
                </button>
                <span className="font-mono text-mono-md w-6 text-center">{qty}</span>
                <button
                  type="button"
                  onClick={() => updateQty(tt.id, 1, tt.availableQuantity)}
                  className="w-8 h-8 rounded border border-light-outline-variant bg-light-surface font-label"
                  aria-label={`Increase ${tt.name}`}
                >
                  +
                </button>
              </div>
            </div>
          );
        })}

        <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 pt-4 border-t border-light-outline-variant">
          <div>
            <p className="text-body-sm text-light-on-surface-variant">
              Authoritative total will be recomputed server-side (T02)
            </p>
            <p className="font-headline text-headline-md">{formatMoney(estimatedTotalCents)}</p>
          </div>
          <button
            type="button"
            disabled={selectedItems.length === 0}
            onClick={proceedToCheckout}
            className="px-6 py-3 rounded bg-electric-blue text-light-on-primary font-label text-label-lg hover:opacity-90 disabled:opacity-50"
          >
            Proceed to Secure Checkout
          </button>
        </div>
      </div>
    </div>
  );
}
