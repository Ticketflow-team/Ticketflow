import type { AuditDto, EventDto } from '../api/client';

export interface ShowcaseEvent extends EventDto {
  category: string;
  venue: string;
  city: string;
  badge: string;
}

export const SHOWCASE_EVENTS: ShowcaseEvent[] = [
  {
    id: '01941234-0001-7000-8000-000000000001',
    organizerId: 'org-marrakech-arts',
    title: 'Gnawa & Atlas Soundscapes Live',
    startsAt: '2026-12-28T20:30:00Z',
    status: 'Published',
    category: 'Concerts',
    venue: 'Palais El Badi',
    city: 'Marrakech',
    badge: 'Ed25519 QR Verified',
    ticketTypes: [
      { id: '01941234-1001-7000-8000-000000000001', name: 'General Admission', priceCents: 25000, currency: 'MAD', availableQuantity: 180 },
      { id: '01941234-1002-7000-8000-000000000002', name: 'VIP Courtyard', priceCents: 65000, currency: 'MAD', availableQuantity: 24 },
    ],
  },
  {
    id: '01941234-0002-7000-8000-000000000002',
    organizerId: 'org-sec-summit',
    title: 'Maghreb DevSecOps & Cloud Summit 2026',
    startsAt: '2027-01-14T09:00:00Z',
    status: 'Published',
    category: 'Summits',
    venue: 'FST Marrakech Amphitheater',
    city: 'Marrakech',
    badge: 'SLSA L3 Verified',
    ticketTypes: [
      { id: '01941234-2001-7000-8000-000000000001', name: 'Student / Researcher', priceCents: 12000, currency: 'MAD', availableQuantity: 320 },
      { id: '01941234-2002-7000-8000-000000000002', name: 'Enterprise Security Pass', priceCents: 89000, currency: 'MAD', availableQuantity: 45 },
    ],
  },
  {
    id: '01941234-0003-7000-8000-000000000003',
    organizerId: 'org-casa-jazz',
    title: 'Casablanca Midnight Jazz Sessions',
    startsAt: '2027-01-22T21:00:00Z',
    status: 'Published',
    category: 'Concerts',
    venue: 'Teatro Cervantes',
    city: 'Casablanca',
    badge: 'Passkey Protected',
    ticketTypes: [
      { id: '01941234-3001-7000-8000-000000000001', name: 'Balcony Seat', priceCents: 18000, currency: 'MAD', availableQuantity: 92 },
      { id: '01941234-3002-7000-8000-000000000002', name: 'Front Stage Table', priceCents: 45000, currency: 'MAD', availableQuantity: 12 },
    ],
  },
];

export const MOCK_AUDIT_LOG: AuditDto[] = [
  {
    seq: 1042,
    timestamp: '2026-12-20T12:14:02Z',
    actor: 'stripe-webhook-verifier',
    action: 'ORDER_PAID_RECONCILED',
    entityType: 'Order',
    entityId: '01941234-9001-7000-8000-000000000011',
    hash: 'sha256:9f86d081884c7d659a2feaa0c55ad015a3bf4f1b2b0b822cd15d6c15b0f00a08',
  },
  {
    seq: 1041,
    timestamp: '2026-12-20T12:11:45Z',
    actor: 'user:sub-88412',
    action: 'TICKET_QR_VALIDATED',
    entityType: 'Ticket',
    entityId: '01941234-8001-7000-8000-000000000004',
    hash: 'sha256:4b227777d4dd1fc61c6f884f48641d02b4d121d3fd328cb08b5531fcacdabf8a',
  },
  {
    seq: 1040,
    timestamp: '2026-12-20T11:58:19Z',
    actor: 'fraud-engine',
    action: 'FRAUD_SCORE_EVALUATED',
    entityType: 'Order',
    entityId: '01941234-9001-7000-8000-000000000010',
    hash: 'sha256:ef2d127de37b942baad06145e54b0c619a1f22327b2ebbcfbec78f5564afe39d',
  },
];
