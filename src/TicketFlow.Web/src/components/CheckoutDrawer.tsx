import { useEffect, useMemo, useRef, useState, type CSSProperties, type FormEvent } from 'react';
import {
  ArrowLeft,
  ArrowRight,
  Check,
  CheckCircle2,
  Lock,
  Loader2,
  Minus,
  Plus,
  ShieldCheck,
  ShoppingBag,
  Sparkles,
  Tag,
  Trash2,
  X,
} from 'lucide-react';
import { apiFetch, createOrder, type EventDto, type EventSummaryDto } from '../api/client';
import { findEventById } from '../data/events';
import {
  MAX_PER_ORDER,
  PROMO_CODE,
  computeTotals,
  getTier,
  money,
  orderId,
  type CartItem,
  type TicketOrder,
} from '../lib/format';
import { getKeycloakAccessToken } from '../lib/keycloak';
import type { User } from '../types';
import { StripePaymentForm, isStripeConfigured } from './StripePaymentForm';

type DrawerStep = 'bag' | 'checkout' | 'success';

type CheckoutDrawerProps = {
  initialStep: 'bag' | 'checkout';
  items: CartItem[];
  promo: string | null;
  user: User | null;
  onClose: () => void;
  onChangeQty: (eventId: string, tierId: string, qty: number) => void;
  onRemove: (eventId: string, tierId: string) => void;
  onApplyPromo: (code: string | null) => void;
  onComplete: (order: TicketOrder) => void;
  onViewTickets: () => void;
  onBrowse: () => void;
  notify: (message: string) => void;
};

const EMAIL_PATTERN = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
const CONFETTI = Array.from({ length: 14 }, (_, index) => index);

export function CheckoutDrawer({
  initialStep,
  items,
  promo,
  user,
  onClose,
  onChangeQty,
  onRemove,
  onApplyPromo,
  onComplete,
  onViewTickets,
  onBrowse,
  notify,
}: CheckoutDrawerProps) {
  const [step, setStep] = useState<DrawerStep>(items.length === 0 ? 'bag' : initialStep);
  const [promoInput, setPromoInput] = useState('');
  const [promoError, setPromoError] = useState('');
  const [attendeeName, setAttendeeName] = useState(user?.name ?? '');
  const [attendeeEmail, setAttendeeEmail] = useState(user?.email ?? '');
  const [formError, setFormError] = useState('');
  const [processing, setProcessing] = useState(false);
  const [order, setOrder] = useState<TicketOrder | null>(null);
  const [clientSecret, setClientSecret] = useState<string | null>(null);
  const [pendingOrder, setPendingOrder] = useState<TicketOrder | null>(null);
  const [stripeError, setStripeError] = useState<string | null>(null);
  const closeRef = useRef<HTMLButtonElement>(null);
  const bodyRef = useRef<HTMLDivElement>(null);
  const timerRef = useRef<number | null>(null);
  const processingRef = useRef(false);

  const lines = useMemo(
    () =>
      items.flatMap((item) => {
        const event = findEventById(item.eventId);
        const tier = getTier(item.eventId, item.tierId);
        if (!event || !tier) return [];
        return [{ item, event, tier }];
      }),
    [items],
  );

  const totals = useMemo(() => computeTotals(items, promo), [items, promo]);
  const shownStep: DrawerStep = step === 'checkout' && lines.length === 0 ? 'bag' : step;

  useEffect(() => {
    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';
    closeRef.current?.focus();

    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape' && !processingRef.current) onClose();
    };
    window.addEventListener('keydown', onKeyDown);

    return () => {
      document.body.style.overflow = previousOverflow;
      window.removeEventListener('keydown', onKeyDown);
    };
  }, [onClose]);

  useEffect(() => {
    processingRef.current = processing;
  }, [processing]);

  useEffect(
    () => () => {
      if (timerRef.current !== null) window.clearTimeout(timerRef.current);
    },
    [],
  );

  useEffect(() => {
    if (bodyRef.current) bodyRef.current.scrollTop = 0;
  }, [shownStep]);

  function handlePromoSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const code = promoInput.trim().toUpperCase();
    if (code !== PROMO_CODE) {
      setPromoError('That code does not work. Check the spelling and try again.');
      return;
    }
    setPromoError('');
    setPromoInput('');
    onApplyPromo(code);
    notify('Promo applied: 10% off your tickets.');
  }

  const UUID_PATTERN = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

  function completeDemoOrder(name: string, email: string) {
    setProcessing(true);
    const newOrder: TicketOrder = {
      id: orderId(),
      items: items.map((item) => ({ ...item })),
      total: totals.total,
      attendeeName: name,
      attendeeEmail: email,
      purchasedAt: new Date().toISOString(),
    };

    timerRef.current = window.setTimeout(() => {
      onComplete(newOrder);
      setOrder(newOrder);
      setProcessing(false);
      setStep('success');
    }, 650);
  }

  async function handleCheckoutSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const name = attendeeName.trim();
    const email = attendeeEmail.trim();
    if (name.length < 2) {
      setFormError('Please enter the name for your tickets.');
      return;
    }
    if (!EMAIL_PATTERN.test(email)) {
      setFormError('Please enter a valid email address.');
      return;
    }
    if (lines.length === 0) {
      setFormError('Your bag is empty. Add a ticket first.');
      return;
    }

    setFormError('');
    setStripeError(null);

    const accessToken = getKeycloakAccessToken();
    if (isStripeConfigured() && accessToken) {
      setProcessing(true);
      try {
        const firstLine = lines[0];
        let targetEventId = firstLine.item.eventId;
        let targetTicketTypeId = firstLine.item.tierId;
        let quantity = firstLine.item.qty;

        if (!UUID_PATTERN.test(targetEventId) || !UUID_PATTERN.test(targetTicketTypeId)) {
          const catalog = await apiFetch<EventSummaryDto[]>('/api/events');
          if (catalog.length > 0) {
            const detail = await apiFetch<EventDto>(`/api/events/${catalog[0].id}`);
            if (detail.ticketTypes.length > 0) {
              targetEventId = detail.id;
              targetTicketTypeId = detail.ticketTypes[0].id;
              quantity = Math.max(1, lines.reduce((sum, l) => sum + l.item.qty, 0));
            }
          }
        }

        const apiOrder = await createOrder(
          {
            eventId: targetEventId,
            items: [{ ticketTypeId: targetTicketTypeId, quantity }],
          },
          accessToken,
        );

        if (apiOrder.clientSecret) {
          setPendingOrder({
            id: apiOrder.id,
            items: items.map((item) => ({ ...item })),
            total: totals.total,
            attendeeName: name,
            attendeeEmail: email,
            purchasedAt: apiOrder.createdAt,
          });
          setClientSecret(apiOrder.clientSecret);
          setProcessing(false);
          return;
        }
      } catch (err) {
        const msg = err instanceof Error ? err.message : 'Unable to reach payment API';
        setStripeError(`${msg}. You can still confirm a local demo order below.`);
        setProcessing(false);
        return;
      }
      setProcessing(false);
    }

    completeDemoOrder(name, email);
  }

  const successLines = useMemo(
    () =>
      (order?.items ?? []).flatMap((item) => {
        const event = findEventById(item.eventId);
        const tier = getTier(item.eventId, item.tierId);
        if (!event || !tier) return [];
        return [{ item, event, tier }];
      }),
    [order],
  );

  const heading =
    shownStep === 'bag' ? 'Your bag' : shownStep === 'checkout' ? 'Secure checkout' : 'Order confirmed';

  return (
    <div
      className="drawer-overlay"
      role="presentation"
      onMouseDown={(event) => {
        if (event.target === event.currentTarget && !processing) onClose();
      }}
    >
      <aside className="drawer" role="dialog" aria-modal="true" aria-labelledby="drawer-title">
        <header className="drawer-head">
          <div>
            <span className="drawer-eyebrow">
              {shownStep === 'bag' && `${totals.count} ${totals.count === 1 ? 'ticket' : 'tickets'}`}
              {shownStep === 'checkout' && 'Final step'}
              {shownStep === 'success' && 'You are going'}
            </span>
            <h2 id="drawer-title">{heading}</h2>
          </div>
          <button
            ref={closeRef}
            type="button"
            className="drawer-close"
            onClick={onClose}
            aria-label="Close bag"
            disabled={processing}
          >
            <X size={21} aria-hidden="true" />
          </button>
        </header>

        <div className="drawer-body" ref={bodyRef}>
          {shownStep === 'bag' && (
            <>
              {lines.length === 0 ? (
                <div className="drawer-empty">
                  <span className="empty-icon">
                    <ShoppingBag size={28} aria-hidden="true" />
                  </span>
                  <h3>Your next great night is waiting.</h3>
                  <p>Your bag is empty. Find something worth going out for.</p>
                  <button type="button" className="btn btn-primary" onClick={onBrowse}>
                    Browse events
                  </button>
                </div>
              ) : (
                <>
                  <ul className="bag-list">
                    {lines.map(({ item, event, tier }) => {
                      const maxQty = Math.min(MAX_PER_ORDER, tier.capacityLeft);
                      return (
                        <li className="bag-item" key={`${item.eventId}:${item.tierId}`}>
                          <a href={`#/events/${event.slug}`} className="bag-thumb" onClick={onClose} tabIndex={-1}>
                            <img src={event.image} alt="" />
                          </a>
                          <div className="bag-info">
                            <h3>
                              <a href={`#/events/${event.slug}`} onClick={onClose}>
                                {event.title}
                              </a>
                            </h3>
                            <p className="bag-meta">
                              {event.dateLabel} · {event.city}
                            </p>
                            <span className="bag-tier">{tier.name}</span>
                            <div className="bag-controls">
                              <div className="qty-control qty-control--small" aria-label={`Quantity for ${event.title}`}>
                                <button
                                  type="button"
                                  onClick={() => onChangeQty(item.eventId, item.tierId, item.qty - 1)}
                                  disabled={item.qty <= 1}
                                  aria-label="Decrease quantity"
                                >
                                  <Minus size={14} aria-hidden="true" />
                                </button>
                                <span aria-live="polite">{item.qty}</span>
                                <button
                                  type="button"
                                  onClick={() => onChangeQty(item.eventId, item.tierId, item.qty + 1)}
                                  disabled={item.qty >= maxQty}
                                  aria-label="Increase quantity"
                                >
                                  <Plus size={14} aria-hidden="true" />
                                </button>
                              </div>
                              <button
                                type="button"
                                className="bag-remove"
                                onClick={() => onRemove(item.eventId, item.tierId)}
                                aria-label={`Remove ${event.title} from bag`}
                              >
                                <Trash2 size={15} aria-hidden="true" />
                                Remove
                              </button>
                            </div>
                          </div>
                          <span className="bag-line-price">{money(tier.price * item.qty)}</span>
                        </li>
                      );
                    })}
                  </ul>

                  <div className="promo-box">
                    {promo ? (
                      <div className="promo-applied">
                        <span>
                          <Tag size={15} aria-hidden="true" />
                          <strong>{promo}</strong> applied
                        </span>
                        <button
                          type="button"
                          onClick={() => {
                            onApplyPromo(null);
                            notify('Promo code removed.');
                          }}
                        >
                          Remove
                        </button>
                      </div>
                    ) : (
                      <form onSubmit={handlePromoSubmit} noValidate>
                        <label htmlFor="promo-code">Promo code</label>
                        <div className="promo-row">
                          <input
                            id="promo-code"
                            type="text"
                            value={promoInput}
                            onChange={(event) => setPromoInput(event.target.value)}
                            placeholder="Enter code"
                            autoComplete="off"
                          />
                          <button type="submit" className="btn btn-soft">
                            Apply
                          </button>
                        </div>
                        {promoError && (
                          <p className="form-error" role="alert">
                            {promoError}
                          </p>
                        )}
                        <p className="promo-hint">
                          Preview code:{' '}
                          <button type="button" onClick={() => setPromoInput(PROMO_CODE)}>
                            {PROMO_CODE}
                          </button>{' '}
                          for 10% off
                        </p>
                      </form>
                    )}
                  </div>

                  <dl className="totals">
                    <div>
                      <dt>Subtotal</dt>
                      <dd>{money(totals.subtotal)}</dd>
                    </div>
                    {totals.discount > 0 && (
                      <div className="totals-discount">
                        <dt>Promo discount</dt>
                        <dd>−{money(totals.discount)}</dd>
                      </div>
                    )}
                    <div>
                      <dt>Service fee</dt>
                      <dd>{money(totals.serviceFee)}</dd>
                    </div>
                    <div className="totals-total">
                      <dt>Total</dt>
                      <dd>{money(totals.total)}</dd>
                    </div>
                  </dl>
                </>
              )}
            </>
          )}

          {shownStep === 'checkout' && (
            <>
              <button
                type="button"
                className="drawer-back"
                onClick={() => setStep('bag')}
                disabled={processing}
              >
                <ArrowLeft size={16} aria-hidden="true" />
                Back to bag
              </button>

              <div className="checkout-summary">
                <div className="checkout-summary-head">
                  <span>
                    {totals.count} {totals.count === 1 ? 'ticket' : 'tickets'}
                  </span>
                  <strong>{money(totals.total)}</strong>
                </div>
                <ul>
                  {lines.map(({ item, event, tier }) => (
                    <li key={`${item.eventId}:${item.tierId}`}>
                      <img src={event.image} alt="" />
                      <div>
                        <strong>{event.title}</strong>
                        <small>
                          {tier.name} × {item.qty}
                        </small>
                      </div>
                      <span>{money(tier.price * item.qty)}</span>
                    </li>
                  ))}
                </ul>
              </div>

              {clientSecret && pendingOrder ? (
                <div className="checkout-form">
                  <div className="checkout-section-title">
                    <span>2</span>
                    <h3>Card payment (Stripe Test Mode)</h3>
                  </div>
                  <StripePaymentForm
                    clientSecret={clientSecret}
                    totalAmount={pendingOrder.total}
                    onSuccess={() => {
                      onComplete(pendingOrder);
                      setOrder(pendingOrder);
                      setClientSecret(null);
                      setPendingOrder(null);
                      setStep('success');
                    }}
                  />
                  <p className="checkout-secure-note">
                    <ShieldCheck size={15} aria-hidden="true" />
                    Card details are entered directly in Stripe Elements (PCI-DSS SAQ A).
                  </p>
                </div>
              ) : (
                <form className="checkout-form" onSubmit={(e) => void handleCheckoutSubmit(e)} noValidate>
                  <div className="checkout-section-title">
                    <span>1</span>
                    <h3>Who is going?</h3>
                  </div>
                  <label className="field">
                    <span>Full name</span>
                    <input
                      type="text"
                      value={attendeeName}
                      onChange={(event) => setAttendeeName(event.target.value)}
                      placeholder="Name on the tickets"
                      autoComplete="name"
                      disabled={processing}
                      required
                    />
                  </label>
                  <label className="field">
                    <span>Email for your passes</span>
                    <input
                      type="email"
                      value={attendeeEmail}
                      onChange={(event) => setAttendeeEmail(event.target.value)}
                      placeholder="you@example.com"
                      autoComplete="email"
                      disabled={processing}
                      required
                    />
                  </label>

                  <div className="checkout-section-title">
                    <span>2</span>
                    <h3>Payment</h3>
                  </div>
                  <div className="stripe-placeholder">
                    <div className="stripe-placeholder-top">
                      <span className="stripe-icon">
                        <Lock size={18} aria-hidden="true" />
                      </span>
                      <div>
                        <strong>
                          {isStripeConfigured() && getKeycloakAccessToken()
                            ? 'Stripe Elements checkout'
                            : 'Stripe sandbox checkout'}
                        </strong>
                        <small>
                          {isStripeConfigured() && getKeycloakAccessToken()
                            ? 'Live test-mode PaymentIntent'
                            : 'Payment provider preview'}
                        </small>
                      </div>
                      <div className="card-brands" aria-label="Cards accepted in the live checkout">
                        <span>VISA</span>
                        <span>MC</span>
                        <span>AMEX</span>
                      </div>
                    </div>
                    <p>
                      {isStripeConfigured() && getKeycloakAccessToken()
                        ? 'Continue below to create your order and open the Stripe test card form.'
                        : isStripeConfigured()
                          ? 'Sign in as a customer to open the live Stripe test card form, or confirm below for local demo passes.'
                          : 'This front-end preview does not connect to a payment server. Confirm below to create demo passes on this device. No card is charged.'}
                    </p>
                  </div>

                  {formError && (
                    <p className="form-error" role="alert">
                      {formError}
                    </p>
                  )}

                  {stripeError && (
                    <div className="form-error" role="alert">
                      <p>{stripeError}</p>
                      <button
                        type="button"
                        className="btn btn-soft"
                        style={{ marginTop: 8 }}
                        onClick={() => completeDemoOrder(attendeeName.trim(), attendeeEmail.trim())}
                      >
                        Confirm demo order instead · {money(totals.total)}
                      </button>
                    </div>
                  )}

                  <button type="submit" className="btn btn-primary btn-lg btn-block" disabled={processing}>
                    {processing ? (
                      <>
                        <Loader2 size={19} className="spin" aria-hidden="true" />
                        {isStripeConfigured() && getKeycloakAccessToken()
                          ? 'Creating Stripe PaymentIntent…'
                          : 'Reserving your tickets…'}
                      </>
                    ) : (
                      <>
                        <Lock size={17} aria-hidden="true" />
                        {isStripeConfigured() && getKeycloakAccessToken()
                          ? `Continue to Stripe · ${money(totals.total)}`
                          : `Confirm demo order · ${money(totals.total)}`}
                      </>
                    )}
                  </button>
                  <p className="checkout-secure-note">
                    <ShieldCheck size={15} aria-hidden="true" />
                    {isStripeConfigured() && getKeycloakAccessToken()
                      ? 'Prices are locked server-side before Stripe payment.'
                      : 'Prices are locked before payment. No card details are collected in this preview.'}
                  </p>
                </form>
              )}
            </>
          )}

          {shownStep === 'success' && order && (
            <div className="success">
              <div className="success-burst" aria-hidden="true">
                {CONFETTI.map((index) => (
                  <i key={index} style={{ '--i': index } as CSSProperties} />
                ))}
              </div>
              <span className="success-icon">
                <Check size={34} strokeWidth={2.6} aria-hidden="true" />
              </span>
              <span className="success-kicker">Order {order.id}</span>
              <h3>You&apos;re in!</h3>
              <p>
                {order.items.reduce((sum, item) => sum + item.qty, 0)} demo{' '}
                {order.items.reduce((sum, item) => sum + item.qty, 0) === 1 ? 'pass is' : 'passes are'} ready
                for <strong>{order.attendeeName}</strong>.
              </p>

              <div className="success-ticket">
                <div className="success-ticket-top">
                  <span>Admit {order.items.reduce((sum, item) => sum + item.qty, 0)}</span>
                  <CheckCircle2 size={16} aria-hidden="true" />
                </div>
                {successLines.map(({ item, event, tier }) => (
                  <div className="success-ticket-event" key={`${item.eventId}:${item.tierId}`}>
                    <img src={event.image} alt="" />
                    <div>
                      <strong>{event.title}</strong>
                      <small>
                        {event.dateLabel} · {event.city}
                      </small>
                      <span>
                        {tier.name} × {item.qty}
                      </span>
                    </div>
                  </div>
                ))}
                <div className="success-ticket-foot">
                  <span>Total · demo order</span>
                  <strong>{money(order.total)}</strong>
                </div>
              </div>

              <p className="success-confirm">
                Demo passes were added to your wallet on this device. A real booking would also send them by
                email.
              </p>

              <button type="button" className="btn btn-primary btn-lg btn-block" onClick={onViewTickets}>
                <Sparkles size={18} aria-hidden="true" />
                View my tickets
              </button>
              <button type="button" className="btn btn-ghost btn-block" onClick={onBrowse}>
                Keep exploring
                <ArrowRight size={16} aria-hidden="true" />
              </button>
            </div>
          )}
        </div>

        {shownStep === 'bag' && lines.length > 0 && (
          <footer className="drawer-foot">
            <button type="button" className="btn btn-primary btn-lg btn-block" onClick={() => setStep('checkout')}>
              Continue to checkout
              <span className="btn-price">{money(totals.total)}</span>
            </button>
            <p className="drawer-foot-note">
              <Lock size={13} aria-hidden="true" />
              Secure checkout preview · No real charge
            </p>
          </footer>
        )}
      </aside>
    </div>
  );
}
