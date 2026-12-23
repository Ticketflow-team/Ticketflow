import { Elements, PaymentElement, useElements, useStripe } from '@stripe/react-stripe-js';
import { loadStripe } from '@stripe/stripe-js';
import { useMemo, useState, type FormEvent } from 'react';
import { formatMoney } from '../api/client';

/**
 * DEV-31 / PCI-DSS SAQ A :
 * Le numéro de carte (PAN) est saisi exclusivement dans l'iframe Stripe Elements.
 * Le back-end TicketFlow ne reçoit jamais de PAN, uniquement un PaymentIntent opaque (pi_...).
 */
const publishableKey = import.meta.env.VITE_STRIPE_PUBLISHABLE_KEY ?? '';

/**
 * Chargement PARESSEUX + mémoïsé de Stripe.js. Appeler `loadStripe` au niveau module injecterait
 * le script `js.stripe.com` pendant l'évaluation des imports ESM — AVANT que `main.tsx` n'enregistre
 * la politique Trusted Types — ce que la CSP `require-trusted-types-for 'script'` bloque alors
 * définitivement. En différant l'appel au rendu (après `initTrustedTypes`), l'injection passe par la
 * politique et n'a lieu qu'une seule fois.
 */
let stripePromiseSingleton: ReturnType<typeof loadStripe> | null = null;
function getStripePromise(): ReturnType<typeof loadStripe> | null {
  if (!publishableKey) {
    return null;
  }
  stripePromiseSingleton ??= loadStripe(publishableKey);
  return stripePromiseSingleton;
}

interface CheckoutInnerProps {
  amountCents: number;
  currency: string;
  onSuccess: () => void;
}

function CheckoutInner({ amountCents, currency, onSuccess }: CheckoutInnerProps) {
  const stripe = useStripe();
  const elements = useElements();
  const [submitting, setSubmitting] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (!stripe || !elements) return;

    setSubmitting(true);
    setErrorMessage(null);

    const { error } = await stripe.confirmPayment({
      elements,
      confirmParams: {
        return_url: `${window.location.origin}/dashboard`,
      },
      redirect: 'if_required',
    });

    setSubmitting(false);
    if (error) {
      setErrorMessage(error.message ?? 'Payment confirmation failed.');
    } else {
      onSuccess();
    }
  };

  return (
    <form onSubmit={(e) => void handleSubmit(e)} className="flex flex-col gap-4">
      <PaymentElement />
      {errorMessage && (
        <div role="alert" className="p-3 rounded bg-error-container text-on-error-container text-body-sm">
          {errorMessage}
        </div>
      )}
      <button
        type="submit"
        disabled={!stripe || submitting}
        className="w-full py-3 px-4 rounded bg-electric-blue text-light-on-primary font-label text-label-lg hover:opacity-90 disabled:opacity-50 transition-opacity"
      >
        {submitting ? 'Confirming with Stripe...' : `Pay ${formatMoney(amountCents, currency)}`}
      </button>
    </form>
  );
}

export interface StripePaymentFormProps {
  clientSecret: string | null;
  amountCents: number;
  currency: string;
  onSuccess: () => void;
}

export function StripePaymentForm({
  clientSecret,
  amountCents,
  currency,
  onSuccess,
}: StripePaymentFormProps) {
  const stripePromise = useMemo(getStripePromise, []);
  const options = useMemo(
    () => (clientSecret ? { clientSecret } : undefined),
    [clientSecret],
  );

  if (!stripePromise || !clientSecret || !options) {
    return (
      <div className="p-5 rounded-md border border-light-outline-variant bg-light-surface-container-low flex flex-col gap-3">
        <div className="flex items-center gap-2 text-light-secondary font-label text-label-lg">
          <span className="material-symbols-outlined text-[20px]" aria-hidden="true">
            lock
          </span>
          <span>Stripe Elements Iframe (SAQ-A Mode)</span>
        </div>
        <p className="text-body-sm text-light-on-surface-variant">
          Configure <code className="font-mono">VITE_STRIPE_PUBLISHABLE_KEY</code> and connect the API{' '}
          <code className="font-mono">POST /api/orders</code> to mount the live Stripe card iframe. PAN data
          never touches TicketFlow servers.
        </p>
        <button
          type="button"
          onClick={onSuccess}
          className="self-start py-2.5 px-4 rounded bg-electric-blue text-light-on-primary font-label text-label-lg hover:opacity-90"
        >
          Simulate Sandbox Confirmation ({formatMoney(amountCents, currency)})
        </button>
      </div>
    );
  }

  return (
    <Elements stripe={stripePromise} options={options}>
      <CheckoutInner amountCents={amountCents} currency={currency} onSuccess={onSuccess} />
    </Elements>
  );
}
