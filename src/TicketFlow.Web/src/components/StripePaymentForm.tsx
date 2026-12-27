import { Elements, PaymentElement, useElements, useStripe } from '@stripe/react-stripe-js';
import { loadStripe } from '@stripe/stripe-js';
import { Loader2, Lock } from 'lucide-react';
import { useMemo, useState, type FormEvent } from 'react';
import { money } from '../lib/format';

const publishableKey = import.meta.env.VITE_STRIPE_PUBLISHABLE_KEY ?? '';

let stripePromiseSingleton: ReturnType<typeof loadStripe> | null = null;
function getStripePromise(): ReturnType<typeof loadStripe> | null {
  if (!publishableKey) return null;
  stripePromiseSingleton ??= loadStripe(publishableKey);
  return stripePromiseSingleton;
}

export function isStripeConfigured(): boolean {
  return Boolean(publishableKey);
}

type CheckoutInnerProps = {
  amountLabel: string;
  onSuccess: () => void;
};

function CheckoutInner({ amountLabel, onSuccess }: CheckoutInnerProps) {
  const stripe = useStripe();
  const elements = useElements();
  const [submitting, setSubmitting] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!stripe || !elements) return;

    setSubmitting(true);
    setErrorMessage(null);

    const { error } = await stripe.confirmPayment({
      elements,
      confirmParams: {
        return_url: `${window.location.origin}/#/tickets`,
      },
      redirect: 'if_required',
    });

    setSubmitting(false);
    if (error) {
      setErrorMessage(error.message ?? 'Payment confirmation failed.');
    } else {
      onSuccess();
    }
  }

  return (
    <form className="checkout-form" onSubmit={(e) => void handleSubmit(e)}>
      <div className="stripe-placeholder" style={{ padding: 14 }}>
        <PaymentElement />
      </div>
      {errorMessage && (
        <p className="form-error" role="alert">
          {errorMessage}
        </p>
      )}
      <button type="submit" className="btn btn-primary btn-lg btn-block" disabled={!stripe || submitting}>
        {submitting ? (
          <>
            <Loader2 size={19} className="spin" aria-hidden="true" />
            Confirming with Stripe…
          </>
        ) : (
          <>
            <Lock size={17} aria-hidden="true" />
            Pay {amountLabel}
          </>
        )}
      </button>
    </form>
  );
}

type StripePaymentFormProps = {
  clientSecret: string;
  totalAmount: number;
  onSuccess: () => void;
};

export function StripePaymentForm({ clientSecret, totalAmount, onSuccess }: StripePaymentFormProps) {
  const stripePromise = useMemo(getStripePromise, []);
  const options = useMemo(() => ({ clientSecret }), [clientSecret]);

  if (!stripePromise) {
    return null;
  }

  return (
    <Elements stripe={stripePromise} options={options}>
      <CheckoutInner amountLabel={money(totalAmount)} onSuccess={onSuccess} />
    </Elements>
  );
}
