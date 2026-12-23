import { useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { formatMoney } from '../api/client';
import { SHOWCASE_EVENTS } from '../data/mockData';
import { Badge } from '../components/ui';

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
    <div className="max-w-5xl w-full mx-auto px-gutter-md lg:px-page-margin py-section-sm flex flex-col gap-6">
      <div className="relative bg-midnight-navy text-light-inverse-on-surface rounded-2xl overflow-hidden border border-white/10 shadow-elevated">
        <img
          src={event.imageUrl}
          alt={event.title}
          className="absolute inset-0 w-full h-full object-cover opacity-40"
        />
        <div className="relative bg-gradient-to-t from-midnight-navy via-midnight-navy/85 to-midnight-navy/55 p-6 md:p-10 flex flex-col gap-3">
          <span className="self-start">
            <Badge tone="secondary" dot>
              {event.badge}
            </Badge>
          </span>
          <h1 className="font-headline text-headline-lg-mobile md:text-headline-lg">{event.title}</h1>
          <p className="inline-flex items-center gap-2 text-body-lg text-dark-on-surface-variant">
            <span className="material-symbols-outlined text-[18px]" aria-hidden="true">
              location_on
            </span>
            {event.venue}, {event.city} · {new Date(event.startsAt).toLocaleString()}
          </p>
          <p className="text-body-md text-light-inverse-on-surface/90 max-w-2xl">{event.description}</p>
        </div>
      </div>

      <div className="bg-light-surface rounded-2xl border border-light-outline-variant shadow-card p-6 md:p-8 flex flex-col gap-4">
        <h2 className="font-title text-title-lg text-light-on-surface">Select tickets</h2>
        {event.ticketTypes.map((tt) => {
          const qty = quantities[tt.id] ?? 0;
          return (
            <div
              key={tt.id}
              className={`flex flex-col sm:flex-row sm:items-center justify-between gap-4 p-4 rounded-xl border bg-light-surface-container-low transition-colors ${
                qty > 0 ? 'border-electric-blue ring-1 ring-electric-blue/30' : 'border-light-outline-variant'
              }`}
            >
              <div>
                <h3 className="font-title text-title-md text-light-on-surface">{tt.name}</h3>
                <p className="text-body-sm text-light-on-surface-variant">
                  {formatMoney(tt.priceCents, tt.currency)} · {tt.availableQuantity} remaining
                </p>
              </div>
              <div className="flex items-center gap-3">
                <button
                  type="button"
                  onClick={() => updateQty(tt.id, -1, tt.availableQuantity)}
                  disabled={qty === 0}
                  className="w-9 h-9 rounded-full border border-light-outline-variant bg-light-surface text-light-on-surface font-label hover:border-light-outline hover:bg-light-surface-container disabled:opacity-40 disabled:pointer-events-none transition-colors"
                  aria-label={`Decrease ${tt.name}`}
                >
                  −
                </button>
                <span className="font-mono text-mono-md w-6 text-center tabular-nums">{qty}</span>
                <button
                  type="button"
                  onClick={() => updateQty(tt.id, 1, tt.availableQuantity)}
                  disabled={qty >= tt.availableQuantity}
                  className="w-9 h-9 rounded-full border border-light-outline-variant bg-light-surface text-light-on-surface font-label hover:border-light-outline hover:bg-light-surface-container disabled:opacity-40 disabled:pointer-events-none transition-colors"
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
            <p className="inline-flex items-center gap-1.5 text-body-sm text-light-on-surface-variant">
              <span className="material-symbols-outlined text-success text-[16px]" aria-hidden="true">
                verified_user
              </span>
              Authoritative total recomputed server-side (T02)
            </p>
            <p className="font-headline text-headline-md text-light-on-surface">
              {formatMoney(estimatedTotalCents)}
            </p>
          </div>
          <button
            type="button"
            disabled={selectedItems.length === 0}
            onClick={proceedToCheckout}
            className="inline-flex items-center justify-center gap-2 px-6 py-3 rounded-lg bg-electric-blue text-light-on-primary font-label text-label-lg shadow-brand hover:brightness-110 disabled:opacity-50 disabled:pointer-events-none transition duration-state-change"
          >
            <span className="material-symbols-outlined text-[20px]" aria-hidden="true">
              lock
            </span>
            Proceed to secure checkout
          </button>
        </div>
      </div>
    </div>
  );
}
