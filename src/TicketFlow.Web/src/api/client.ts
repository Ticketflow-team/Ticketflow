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

export interface TicketDto {
  id: string;
  orderId: string;
  status: string;
  issuedAt: string;
}

/** Mes commandes (scopé au porteur du jeton). */
export async function getMyOrders(accessToken: string | null): Promise<OrderDto[]> {
  return apiFetch<OrderDto[]>('/api/orders', { accessToken });
}

/** Mes billets (scopé au porteur du jeton). */
export async function getMyTickets(accessToken: string | null): Promise<TicketDto[]> {
  return apiFetch<TicketDto[]>('/api/tickets', { accessToken });
}

export interface ProfileDetailsDto {
  userId: string;
  displayName: string;
  phone: string | null;
  city: string | null;
  country: string | null;
  preferredLanguage: string;
  marketingEmailsOptIn: boolean;
  createdAt: string;
  updatedAt: string;
}

export interface UpdateProfileDto {
  displayName: string;
  phone: string | null;
  city: string | null;
  country: string | null;
  preferredLanguage: string;
  marketingEmailsOptIn: boolean;
}

/** Profil client détaillé (« Mon compte ») — scopé au porteur du jeton (anti-BOLA). */
export async function getMyProfile(accessToken: string | null): Promise<ProfileDetailsDto> {
  return apiFetch<ProfileDetailsDto>('/api/me/profile', { accessToken });
}

export async function updateMyProfile(
  payload: UpdateProfileDto,
  accessToken: string | null,
): Promise<ProfileDetailsDto> {
  return apiFetch<ProfileDetailsDto>('/api/me/profile', {
    method: 'PUT',
    body: JSON.stringify(payload),
    accessToken,
  });
}

export interface AssistantAnswerDto {
  answer: string;
  citations: string[];
  executedTools: string[];
  usedAi: boolean;
}

/**
 * Assistant IA (UC10 / DEV-25), lecture seule. La route exige une authentification :
 * le serveur n'exécute que des outils scopés au jeton JWT de l'utilisateur (anti-BOLA).
 */
export async function askAssistant(
  message: string,
  accessToken: string | null,
): Promise<AssistantAnswerDto> {
  return apiFetch<AssistantAnswerDto>('/api/assistant/ask', {
    method: 'POST',
    body: JSON.stringify({ message }),
    accessToken,
  });
}

export interface OrganizerRevenueDto {
  organizerId: string;
  paidOrdersCount: number;
  totalRevenueCents: number;
  currency: string;
  byEvent: Array<{
    eventId: string;
    title: string;
    paidOrdersCount: number;
    revenueCents: number;
  }>;
}

export async function getOrganizerEvents(accessToken: string | null): Promise<EventDto[]> {
  return apiFetch<EventDto[]>('/api/organizer/events', { accessToken });
}

export async function getOrganizerRevenue(accessToken: string | null): Promise<OrganizerRevenueDto> {
  return apiFetch<OrganizerRevenueDto>('/api/organizer/revenue', { accessToken });
}

export interface AuditChainVerificationDto {
  isValid: boolean;
  entryCount: number;
  headHash: string | null;
  brokenAtSeq: number | null;
}

export async function verifyAuditChain(accessToken: string | null): Promise<AuditChainVerificationDto> {
  return apiFetch<AuditChainVerificationDto>('/api/admin/audit/verify', { accessToken });
}

export interface FraudAssessmentRequestDto {
  orderId: string;
  buyerId: string;
  ticketQuantity: number;
  amountCents: number;
  ordersInLastMinute: number;
  accountAgeMinutes: number;
  ipRiskIndex: number;
  behaviorNote?: string;
}

export interface FraudAssessmentDto {
  orderId: string;
  score: number;
  decision: string;
  triggeredRules: string[];
  explanation: string;
  usedAi: boolean;
}

export async function assessOrderFraud(
  payload: FraudAssessmentRequestDto,
  accessToken: string | null,
): Promise<FraudAssessmentDto> {
  return apiFetch<FraudAssessmentDto>('/api/admin/fraud/assess', {
    method: 'POST',
    body: JSON.stringify(payload),
    accessToken,
  });
}
