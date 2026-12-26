import { findEventById, type EventItem } from '../data/events';

export type CartItem = {
  eventId: string;
  tierId: string;
  qty: number;
};

export type TicketOrder = {
  id: string;
  items: CartItem[];
  total: number;
  attendeeName: string;
  attendeeEmail: string;
  purchasedAt: string;
};

export const MAX_PER_ORDER = 8;
export const SERVICE_FEE_RATE = 0.06;
export const PROMO_CODE = 'GUARDIAN10';
export const PROMO_RATE = 0.1;

/** Prices are shown in Moroccan dirham (MAD), the currency used at checkout. */
export function money(value: number): string {
  const hasCents = !Number.isInteger(value);
  const amount = new Intl.NumberFormat('en-US', {
    minimumFractionDigits: hasCents ? 2 : 0,
    maximumFractionDigits: hasCents ? 2 : 0,
  }).format(value);
  return `${amount} MAD`;
}

export function roundMoney(value: number): number {
  return Math.round(value * 100) / 100;
}

export function cartCount(items: CartItem[]): number {
  return items.reduce((total, item) => total + item.qty, 0);
}

export function getTier(eventId: string, tierId: string) {
  return findEventById(eventId)?.tiers.find((tier) => tier.id === tierId);
}

export function computeTotals(items: CartItem[], promo: string | null) {
  const subtotal = items.reduce((sum, item) => {
    const tier = getTier(item.eventId, item.tierId);
    return sum + (tier ? tier.price * item.qty : 0);
  }, 0);
  const discount = promo === PROMO_CODE ? roundMoney(subtotal * PROMO_RATE) : 0;
  const serviceFee = roundMoney((subtotal - discount) * SERVICE_FEE_RATE);
  const total = roundMoney(subtotal - discount + serviceFee);

  return {
    subtotal: roundMoney(subtotal),
    discount,
    serviceFee,
    total,
    count: cartCount(items),
  };
}

export function orderId(): string {
  const bytes = new Uint8Array(4);
  crypto.getRandomValues(bytes);
  const code = Array.from(bytes, (byte) => (byte % 36).toString(36))
    .join('')
    .toUpperCase();
  return `TFG-${code}`;
}

export function lineTitle(event: EventItem | undefined, tierId: string): string {
  const tier = event?.tiers.find((entry) => entry.id === tierId);
  return tier ? tier.name : 'Ticket';
}

export function friendlyName(email: string): string {
  const raw = email.split('@')[0] ?? '';
  const parts = raw.split(/[._-]+/).filter(Boolean);
  if (parts.length === 0) return 'Guest';
  return parts
    .slice(0, 2)
    .map((part) => part.charAt(0).toUpperCase() + part.slice(1))
    .join(' ');
}

export function clamp(value: number, min: number, max: number): number {
  return Math.min(Math.max(value, min), max);
}
