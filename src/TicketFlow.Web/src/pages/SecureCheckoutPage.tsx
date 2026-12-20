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

  return (
    <div className="max-w-4xl w-full mx-auto px-gutter-md lg:px-page-margin py-8 flex flex-col gap-6">
      <div>
        <h1 className="font-headline text-headline-lg-mobile md:text-headline-lg">
          Secure Checkout (Stripe Elements)
        </h1>
        <p className="font-mono text-mono-sm text-light-on-surface-variant">
          Idempotency-Key: {idempotencyKey}
        </p>
      </div>

      <div className="grid grid-cols-1 md:grid-cols-12 gap-6">
        <section className="md:col-span-5 bg-light-surface rounded-md border border-light-outline-variant p-5 flex flex-col gap-3">
          <h2 className="font-title text-title-md">Order Summary</h2>
          <p className="font-label text-label-lg">{state.eventTitle}</p>
          <ul className="flex flex-col gap-2 text-body-md border-y border-light-outline-variant py-3">
            {state.items.map((item) => (
              <li key={item.ticketTypeId} className="flex justify-between">
                <span>
                  {item.quantity} × {item.name}
                </span>
                <span className="font-mono">{formatMoney(item.priceCents * item.quantity, item.currency)}</span>
              </li>
            ))}
          </ul>
          <div className="flex justify-between font-headline text-title-lg">
            <span>Server Total</span>
            <span className="font-mono">{formatMoney(amountCents, currency)}</span>
          </div>
        </section>

        <section className="md:col-span-7 bg-light-surface rounded-md border border-light-outline-variant p-5 flex flex-col gap-4">
          <h2 className="font-title text-title-md">Payment Details</h2>
          <StripePaymentForm
            clientSecret={order?.clientSecret ?? null}
            amountCents={amountCents}
            currency={currency}
            onSuccess={() => navigate('/dashboard')}
          />
        </section>
      </div>
    </div>
  );
}
