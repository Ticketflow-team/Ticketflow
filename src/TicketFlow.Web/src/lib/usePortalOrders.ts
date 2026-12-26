import { useMemo } from 'react';
import { findEventById } from '../data/events';
import { getTier, type TicketOrder } from './format';
import { DEMO_ORDERS, type PortalOrder } from './demo';

/**
 * Orders shown in the portals: the visitor's real demo purchases first,
 * then the showcase orders. Replace with GET /api/organizer/orders or
 * /api/orders when the API is connected.
 */
export function usePortalOrders(tickets: TicketOrder[]): PortalOrder[] {
  return useMemo(() => {
    const own: PortalOrder[] = tickets.flatMap((order) =>
      order.items.flatMap((item, index) => {
        const event = findEventById(item.eventId);
        const tier = getTier(item.eventId, item.tierId);
        if (!event || !tier) return [];
        return [
          {
            id: index === 0 ? order.id : `${order.id}-${index + 1}`,
            buyer: order.attendeeName,
            email: order.attendeeEmail,
            eventTitle: event.title,
            tier: tier.name,
            qty: item.qty,
            amount: Math.round(tier.price * item.qty * 106) / 100,
            status: 'paid' as const,
            checkedIn: false,
            createdAt: order.purchasedAt,
          },
        ];
      }),
    );
    return [...own, ...DEMO_ORDERS];
  }, [tickets]);
}
