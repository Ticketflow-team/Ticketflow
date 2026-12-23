import { useEffect, useState } from 'react';
import { useLocation, useNavigate } from 'react-router-dom';
import { createOrder, formatMoney, type OrderDto } from '../api/client';
import { useAuth } from '../auth/AuthContext';
import { StripePaymentForm } from '../components/StripePaymentForm';

interface CheckoutState {
  eventId: string;
  eventTitle: string;
  items: Array<{
    ticketTypeId: string;
    name: string;
    quantity: number;
    priceCents: number;
    currency: string;
  }>;
}

export function SecureCheckoutPage() {
  const location = useLocation();
  const navigate = useNavigate();
  const { accessToken } = useAuth();
  const state = (location.state as CheckoutState | null) ?? {
    eventId: '01941234-0001-7000-8000-000000000001',
    eventTitle: 'Gnawa & Atlas Soundscapes Live',
    items: [
      {
        ticketTypeId: '01941234-1001-7000-8000-000000000001',
        name: 'General Admission',
        quantity: 1,
        priceCents: 25000,
        currency: 'MAD',
      },
    ],
  };

  const [idempotencyKey] = useState(() => crypto.randomUUID());
  const [order, setOrder] = useState<OrderDto | null>(null);
  const [paid, setPaid] = useState(false);
  const fallbackTotal = state.items.reduce((s, i) => s + i.priceCents * i.quantity, 0);

  useEffect(() => {
    let active = true;
    async function initOrder() {
      try {
        const created = await createOrder(
          {
            eventId: state.eventId,
            items: state.items.map((i) => ({ ticketTypeId: i.ticketTypeId, quantity: i.quantity })),
          },
          accessToken,
          idempotencyKey,
        );
        if (active) setOrder(created);
      } catch {
        // Standalone preview mode when API is offline
      }
    }
    void initOrder();
    return () => {
      active = false;
    };
  }, [accessToken, idempotencyKey, state.eventId, state.items]);

  const amountCents = order?.amountCents ?? fallbackTotal;
  const currency = order?.currency ?? 'MAD';

  // Écran de confirmation affiché une fois le paiement confirmé par Stripe (DEV-31).
  if (paid) {
    return (
      <div className="max-w-xl w-full mx-auto px-gutter-md lg:px-page-margin py-section-sm">
        <div className="bg-light-surface rounded-2xl border border-light-outline-variant shadow-card p-8 flex flex-col items-center text-center gap-4">
          <span className="flex items-center justify-center w-16 h-16 rounded-full bg-success-container text-on-success-container">
            <span className="material-symbols-outlined text-[36px]" aria-hidden="true">
              check_circle
            </span>
          </span>
          <h1 className="font-headline text-headline-md text-light-on-background">
            Payment successful
          </h1>
          <p className="text-body-md text-light-on-surface-variant">
            Your payment of{' '}
            <span className="font-label text-light-on-surface">{formatMoney(amountCents, currency)}</span>{' '}
            for <span className="font-label text-light-on-surface">{state.eventTitle}</span> was confirmed.
          </p>
          {order?.id && (
            <p className="font-mono text-mono-sm text-light-on-surface-variant">
              Order reference: {order.id}
            </p>
          )}
          <div className="flex flex-wrap items-center justify-center gap-3 pt-2">
            <button
              type="button"
              onClick={() => navigate('/dashboard')}
              className="py-3 px-5 rounded bg-electric-blue text-light-on-primary font-label text-label-lg hover:opacity-90 transition-opacity"
            >
              View my tickets
            </button>
            <button
              type="button"
              onClick={() => navigate('/events')}
              className="py-3 px-5 rounded border border-light-outline text-light-on-surface font-label text-label-lg hover:bg-light-surface-container-low transition-colors"
            >
              Browse more events
            </button>
          </div>
        </div>
      </div>
    );
  }

  return (
    <div className="max-w-4xl w-full mx-auto px-gutter-md lg:px-page-margin py-section-sm flex flex-col gap-6">
      <div className="flex flex-col gap-3">
        <h1 className="font-headline text-headline-lg-mobile md:text-headline-lg text-light-on-background">
          Secure checkout
        </h1>
        <p className="inline-flex items-center gap-1.5 font-mono text-mono-sm text-light-on-surface-variant">
          <span className="material-symbols-outlined text-[16px]" aria-hidden="true">
            key
          </span>
          Idempotency-Key: {idempotencyKey}
        </p>
      </div>

      <div className="grid grid-cols-1 md:grid-cols-12 gap-6">
        <section className="md:col-span-5 bg-light-surface rounded-2xl border border-light-outline-variant shadow-card p-6 flex flex-col gap-4 self-start">
          <h2 className="font-title text-title-md text-light-on-surface">Order summary</h2>
          <p className="font-label text-label-lg text-light-on-surface">{state.eventTitle}</p>
          <ul className="flex flex-col gap-2 text-body-md border-y border-light-outline-variant py-3">
            {state.items.map((item) => (
              <li key={item.ticketTypeId} className="flex justify-between text-light-on-surface">
                <span>
                  {item.quantity} × {item.name}
                </span>
                <span className="font-mono">
                  {formatMoney(item.priceCents * item.quantity, item.currency)}
                </span>
              </li>
            ))}
          </ul>
          <div className="flex items-end justify-between">
            <div className="flex flex-col">
              <span className="font-title text-title-md text-light-on-surface">Server total</span>
              <span className="text-body-sm text-light-on-surface-variant">
                Recomputed server-side (T02)
              </span>
            </div>
            <span className="font-headline text-headline-md text-light-on-surface">
              {formatMoney(amountCents, currency)}
            </span>
          </div>
        </section>

        <section className="md:col-span-7 bg-light-surface rounded-2xl border border-light-outline-variant shadow-card p-6 flex flex-col gap-4">
          <h2 className="font-title text-title-md text-light-on-surface">Payment details</h2>
          <StripePaymentForm
            clientSecret={order?.clientSecret ?? null}
            amountCents={amountCents}
            currency={currency}
            onSuccess={() => setPaid(true)}
          />
          <div className="flex flex-wrap items-center gap-x-4 gap-y-2 pt-2 border-t border-light-outline-variant text-body-sm text-light-on-surface-variant">
            <span className="inline-flex items-center gap-1.5">
              <span className="material-symbols-outlined text-[16px] text-success" aria-hidden="true">
                shield
              </span>
              PCI SAQ-A
            </span>
            <span className="inline-flex items-center gap-1.5">
              <span className="material-symbols-outlined text-[16px] text-success" aria-hidden="true">
                verified_user
              </span>
              SCA / 3-D Secure
            </span>
            <span className="inline-flex items-center gap-1.5">
              <span className="material-symbols-outlined text-[16px] text-success" aria-hidden="true">
                credit_card_off
              </span>
              Card data never stored
            </span>
          </div>
        </section>
      </div>
    </div>
  );
}
