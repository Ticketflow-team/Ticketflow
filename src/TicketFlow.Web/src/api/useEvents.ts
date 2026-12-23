import { useEffect, useState } from 'react';
import { apiFetch, type EventDto } from './client';
import { SHOWCASE_EVENTS, type ShowcaseEvent } from '../data/mockData';

export type EventsSource = 'live' | 'showcase';

export interface EventsState {
  events: ShowcaseEvent[];
  loading: boolean;
  error: string | null;
  source: EventsSource;
}

/**
 * DEV — Couche de données résiliente :
 * tente l'API .NET (`GET /api/events`) et, si elle renvoie des événements, les affiche
 * (en complétant les champs d'affichage absents par des valeurs par défaut) ; sinon,
 * repli transparent sur le jeu de démonstration pour ne jamais casser la page.
 */
function toShowcase(ev: EventDto): ShowcaseEvent {
  const existing = SHOWCASE_EVENTS.find((s) => s.id === ev.id);
  return {
    ...ev,
    // La liste /api/events renvoie des EventSummaryDto SANS ticketTypes : on complète depuis le
    // catalogue vitrine correspondant (mêmes GUID que le seed) pour l'affichage « À partir de … ».
    ticketTypes: ev.ticketTypes ?? existing?.ticketTypes ?? [],
    category: existing?.category ?? 'Event',
    venue: existing?.venue ?? '—',
    city: existing?.city ?? '—',
    badge: existing?.badge ?? 'Verified',
    imageUrl: existing?.imageUrl ?? '/images/hero-stage.png',
    description: existing?.description ?? '',
  };
}

export function useEvents(): EventsState {
  const [state, setState] = useState<EventsState>({
    events: SHOWCASE_EVENTS,
    loading: true,
    error: null,
    source: 'showcase',
  });

  useEffect(() => {
    let active = true;

    void (async () => {
      try {
        const live = await apiFetch<EventDto[]>('/api/events');
        if (!active) return;
        if (Array.isArray(live) && live.length > 0) {
          setState({ events: live.map(toShowcase), loading: false, error: null, source: 'live' });
        } else {
          setState({ events: SHOWCASE_EVENTS, loading: false, error: null, source: 'showcase' });
        }
      } catch {
        if (!active) return;
        // API indisponible (ex. preview sans proxy) → mode démonstration.
        setState({ events: SHOWCASE_EVENTS, loading: false, error: null, source: 'showcase' });
      }
    })();

    return () => {
      active = false;
    };
  }, []);

  return state;
}
