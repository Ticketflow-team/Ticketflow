export interface TicketTypeDto {
  id: string;
  name: string;
  priceCents: number;
  currency: string;
  availableQuantity: number;
}

export interface EventSummaryDto {
  id: string;
  title: string;
  startsAt: string;
  status: string;
}

export interface EventDto {
  id: string;
  organizerId: string;
  title: string;
  startsAt: string;
  status: string;
  ticketTypes: TicketTypeDto[];
}

export interface CreateOrderDto {
  eventId: string;
  items: Array<{ ticketTypeId: string; quantity: number }>;
}

export interface OrderDto {
  id: string;
  status: string;
  amountCents: number;
  currency: string;
  clientSecret: string | null;
  createdAt: string;
}

export interface QrTokenDto {
  token: string;
  expiresInSeconds: number;
}

export interface AuditDto {
  seq: number;
  timestamp: string;
  actor: string;
  action: string;
  entityType: string;
  entityId: string;
  hash: string;
}

const API_BASE = import.meta.env.VITE_API_BASE_URL ?? '';

export async function apiFetch<T>(
  path: string,
  options: RequestInit & { accessToken?: string | null; idempotencyKey?: string } = {},
): Promise<T> {
  const headers = new Headers(options.headers);
  headers.set('Accept', 'application/json');

  if (options.body && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json');
  }
  if (options.accessToken) {
    headers.set('Authorization', `Bearer ${options.accessToken}`);
  }
  if (options.idempotencyKey) {
    headers.set('Idempotency-Key', options.idempotencyKey);
  }

  const response = await fetch(`${API_BASE}${path}`, {
    ...options,
    headers,
  });

  if (!response.ok) {
    throw new Error(`API error ${response.status}`);
  }

  return (await response.json()) as T;
}

/**
 * DEV-31 / T01 / T02 / T03 :
 * Crée une commande côté serveur (aucun montant envoyé par le client) avec Idempotency-Key obligatoire.
 */
export async function createOrder(
  payload: CreateOrderDto,
  accessToken: string | null,
  idempotencyKey: string = crypto.randomUUID(),
): Promise<OrderDto> {
  return apiFetch<OrderDto>('/api/orders', {
    method: 'POST',
    body: JSON.stringify(payload),
    accessToken,
    idempotencyKey,
  });
}

export function formatMoney(cents: number, currency = 'MAD'): string {
  return `${(cents / 100).toFixed(2)} ${currency}`;
}
