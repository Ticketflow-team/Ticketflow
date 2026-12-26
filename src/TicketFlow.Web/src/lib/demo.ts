/**
 * Showcase data for the portal pages (customer, organizer, admin).
 * In production these screens read from the TicketFlow Guardian API; when the
 * API is not reachable, the portal falls back to this clearly labelled demo data.
 */

export type OrgEvent = {
  id: string;
  title: string;
  category: string;
  venue: string;
  city: string;
  startAt: string;
  price: number;
  capacity: number;
  sold: number;
  status: 'published' | 'draft';
};

export type PortalOrder = {
  id: string;
  buyer: string;
  email: string;
  eventTitle: string;
  tier: string;
  qty: number;
  amount: number;
  status: 'paid' | 'pending' | 'refunded';
  checkedIn: boolean;
  createdAt: string;
};

export type PendingAction = {
  id: string;
  kind: 'Organizer KYB' | 'Event moderation';
  name: string;
  detail: string;
  submitted: string;
  risk: 'Low' | 'Medium' | 'High';
};

export type AuditEntry = {
  seq: number;
  timestamp: string;
  actor: string;
  action: string;
  entity: string;
};

export const DEMO_ORG_EVENTS: OrgEvent[] = [
  {
    id: 'org-1',
    title: 'Layali Gnaoua: Nights of Essaouira',
    category: 'Concerts',
    venue: 'Place Moulay Hassan',
    city: 'Essaouira',
    startAt: '2027-05-21T20:00:00',
    price: 350,
    capacity: 1500,
    sold: 1284,
    status: 'published',
  },
  {
    id: 'org-2',
    title: 'Casablanca Nights: Afterglow',
    category: 'Concerts',
    venue: 'Studio des Arts Vivants',
    city: 'Casablanca',
    startAt: '2027-02-27T20:00:00',
    price: 250,
    capacity: 900,
    sold: 812,
    status: 'published',
  },
  {
    id: 'org-3',
    title: 'Blue Note Sessions: Jazz in the Medina',
    category: 'Concerts',
    venue: 'Théâtre Mohammed V',
    city: 'Rabat',
    startAt: '2027-03-12T20:30:00',
    price: 300,
    capacity: 420,
    sold: 356,
    status: 'published',
  },
  {
    id: 'org-4',
    title: 'Atlas Sound Festival',
    category: 'Concerts',
    venue: 'Anza Open Air',
    city: 'Agadir',
    startAt: '2027-06-19T17:00:00',
    price: 450,
    capacity: 6000,
    sold: 4310,
    status: 'published',
  },
  {
    id: 'org-5',
    title: 'Chefchaouen Rooftop Sessions',
    category: 'Concerts',
    venue: 'Dar Echchaouen Rooftop',
    city: 'Chefchaouen',
    startAt: '2027-06-05T19:30:00',
    price: 220,
    capacity: 60,
    sold: 60,
    status: 'published',
  },
  {
    id: 'org-6',
    title: 'Essaouira Sunset Sessions (draft)',
    category: 'Concerts',
    venue: 'Skala de la Ville',
    city: 'Essaouira',
    startAt: '2027-08-14T18:30:00',
    price: 300,
    capacity: 500,
    sold: 0,
    status: 'draft',
  },
];

export const DEMO_ORDERS: PortalOrder[] = [
  { id: 'TFG-7K1P', buyer: 'Amina El Fassi', email: 'amina@example.ma', eventTitle: 'Layali Gnaoua: Nights of Essaouira', tier: 'Rampart Terrace', qty: 2, amount: 2014, status: 'paid', checkedIn: false, createdAt: '2026-12-22T10:14:00Z' },
  { id: 'TFG-8F2A', buyer: 'Omar Benali', email: 'omar@example.ma', eventTitle: 'Casablanca Nights: Afterglow', tier: 'Early Entry', qty: 2, amount: 827, status: 'paid', checkedIn: false, createdAt: '2026-12-22T09:02:00Z' },
  { id: 'TFG-6GFC', buyer: 'Salma Idrissi', email: 'salma@example.ma', eventTitle: 'Blue Note Sessions: Jazz in the Medina', tier: 'Orchestra', qty: 1, amount: 508.8, status: 'paid', checkedIn: true, createdAt: '2026-12-21T18:45:00Z' },
  { id: 'TFG-5A9D', buyer: 'Youssef Tahiri', email: 'youssef@example.ma', eventTitle: 'Atlas Sound Festival', tier: 'Golden Circle', qty: 3, amount: 2385, status: 'paid', checkedIn: false, createdAt: '2026-12-21T15:20:00Z' },
  { id: 'TFG-4M2C', buyer: 'Khadija Bennis', email: 'khadija@example.ma', eventTitle: 'Layali Gnaoua: Nights of Essaouira', tier: 'Early Entry', qty: 4, amount: 2332, status: 'pending', checkedIn: false, createdAt: '2026-12-21T11:08:00Z' },
  { id: 'TFG-3R7X', buyer: 'Mehdi Alaoui', email: 'mehdi@example.ma', eventTitle: 'Chefchaouen Rooftop Sessions', tier: 'Seat + Dinner', qty: 2, amount: 742, status: 'paid', checkedIn: true, createdAt: '2026-12-20T20:30:00Z' },
  { id: 'TFG-2W5N', buyer: 'Rita Mansour', email: 'rita@example.ma', eventTitle: 'Atlas Sound Festival', tier: 'Day Pass', qty: 1, amount: 477, status: 'refunded', checkedIn: false, createdAt: '2026-12-20T13:12:00Z' },
  { id: 'TFG-1B8Q', buyer: 'Nour Cherkaoui', email: 'nour@example.ma', eventTitle: 'Casablanca Nights: Afterglow', tier: 'General Admission', qty: 1, amount: 265, status: 'paid', checkedIn: false, createdAt: '2026-12-19T17:42:00Z' },
];

export const PENDING_ACTIONS: PendingAction[] = [
  { id: 'pa-1', kind: 'Organizer KYB', name: 'Sawt Essaouira SARL', detail: 'RC 441209 · IF 30218412 · Bank statement verified', submitted: '2026-12-24', risk: 'Low' },
  { id: 'pa-2', kind: 'Event moderation', name: 'Atlas Sound Festival · Main stage update', detail: 'Line-up change and capacity increase to 6,500', submitted: '2026-12-23', risk: 'Medium' },
  { id: 'pa-3', kind: 'Organizer KYB', name: 'Riad Nights Events', detail: 'New organizer · 0 events published · First payout pending', submitted: '2026-12-23', risk: 'Medium' },
  { id: 'pa-4', kind: 'Event moderation', name: 'Late Night Souk Party', detail: 'Flagged: venue not licensed for 02:00 close', submitted: '2026-12-22', risk: 'High' },
];

export const DEMO_AUDIT: AuditEntry[] = [
  { seq: 1042, timestamp: '2026-12-26T09:12:41Z', actor: 'system', action: 'TICKET_SCAN_ACCEPTED', entity: 'ticket:8f2a-91c4' },
  { seq: 1041, timestamp: '2026-12-26T09:10:07Z', actor: 'admin:salma.idrissi', action: 'FRAUD_ASSESSMENT_RUN', entity: 'order:TFG-4M2C' },
  { seq: 1040, timestamp: '2026-12-26T08:55:33Z', actor: 'system', action: 'ORDER_PAYMENT_SUCCEEDED', entity: 'order:TFG-7K1P' },
  { seq: 1039, timestamp: '2026-12-26T08:41:19Z', actor: 'organizer:yassine.benali', action: 'EVENT_PUBLISHED', entity: 'event:casablanca-nights' },
  { seq: 1038, timestamp: '2026-12-25T22:18:52Z', actor: 'system', action: 'REFUND_ISSUED', entity: 'order:TFG-2W5N' },
  { seq: 1037, timestamp: '2026-12-25T21:03:10Z', actor: 'admin:salma.idrissi', action: 'KYB_APPROVED', entity: 'organizer:sawt-essaouira' },
  { seq: 1036, timestamp: '2026-12-25T19:44:28Z', actor: 'customer:amina.el.fassi', action: 'PROFILE_UPDATED', entity: 'user:amina.el.fassi' },
  { seq: 1035, timestamp: '2026-12-25T18:30:01Z', actor: 'system', action: 'TOKEN_JTI_REVOKED', entity: 'session:gate-controller' },
  { seq: 1034, timestamp: '2026-12-25T16:12:44Z', actor: 'system', action: 'ORDER_PAYMENT_SUCCEEDED', entity: 'order:TFG-8F2A' },
  { seq: 1033, timestamp: '2026-12-25T15:48:09Z', actor: 'organizer:yassine.benali', action: 'EVENT_UPDATED', entity: 'event:atlas-sound-festival' },
];

/** Deterministic demo fraud score (0–100). Replace with POST /api/admin/fraud/assess. */
export function demoFraudScore(input: { amount: number; email: string; velocity: number; newAccount: boolean }): {
  score: number;
  level: 'Low' | 'Medium' | 'High';
  signals: string[];
} {
  const signals: string[] = [];
  let score = 8;
  if (input.amount >= 3000) {
    score += 30;
    signals.push('Order value is far above the typical basket (3,000+ MAD).');
  } else if (input.amount >= 1500) {
    score += 14;
    signals.push('Order value is above average.');
  }
  if (input.velocity >= 5) {
    score += 28;
    signals.push(`${input.velocity} orders from the same buyer in the last hour.`);
  } else if (input.velocity >= 3) {
    score += 12;
    signals.push('Elevated purchase velocity.');
  }
  if (input.newAccount) {
    score += 16;
    signals.push('Account is less than 24 hours old.');
  }
  if (/\+.*@|@(mailinator|tempmail|guerrilla)\./i.test(input.email)) {
    score += 22;
    signals.push('Disposable or aliased e-mail pattern.');
  }
  score = Math.min(100, score);
  const level: 'Low' | 'Medium' | 'High' = score >= 65 ? 'High' : score >= 35 ? 'Medium' : 'Low';
  if (signals.length === 0) signals.push('No risk signals found.');
  return { score, level, signals };
}

export function formatShortDate(value: string): string {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return '—';
  return new Intl.DateTimeFormat('en-GB', { day: '2-digit', month: 'short', year: 'numeric' }).format(date);
}

export function formatDateTime(value: string): string {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return '—';
  return new Intl.DateTimeFormat('en-GB', {
    day: '2-digit',
    month: 'short',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
  }).format(date);
}
