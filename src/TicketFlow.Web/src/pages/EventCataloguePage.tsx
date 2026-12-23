import { useMemo, useRef, useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { formatMoney } from '../api/client';
import { useEvents } from '../api/useEvents';
import { Badge, EmptyState, Skeleton } from '../components/ui';

/** Icône + teinte par catégorie (repli générique pour les catégories inconnues). */
const CATEGORY_META: Record<string, { icon: string; chip: string }> = {
  Concerts: { icon: 'music_note', chip: 'bg-light-primary-container text-light-on-primary-container' },
  Workshops: { icon: 'handyman', chip: 'bg-success-container text-on-success-container' },
  Summits: { icon: 'groups', chip: 'bg-light-secondary-container text-light-on-secondary-container' },
  Exhibitions: { icon: 'palette', chip: 'bg-surgical-teal-container text-on-surgical-teal-container' },
};
const DEFAULT_CATEGORY_META = { icon: 'event', chip: 'bg-light-surface-container-high text-light-on-surface-variant' };

/** Couleur déterministe de la pastille ville (hash du nom → teinte de marque). */
const CITY_COLORS = ['bg-electric-blue', 'bg-surgical-teal', 'bg-success', 'bg-violet-accent', 'bg-brand-cyan', 'bg-brand-indigo'];
function cityColor(name: string): string {
  let h = 0;
  for (const ch of name) h = (h * 31 + ch.charCodeAt(0)) >>> 0;
  return CITY_COLORS[h % CITY_COLORS.length];
}

function plural(n: number): string {
  return `${n} événement${n > 1 ? 's' : ''}`;
}

export function EventCataloguePage() {
  const [searchParams] = useSearchParams();
  const initialCategory = searchParams.get('category');
  const [query, setQuery] = useState(searchParams.get('q') ?? '');
  const [category, setCategory] = useState<string | null>(
    initialCategory && initialCategory !== 'All' ? initialCategory : null,
  );
  const [city, setCity] = useState<string | null>(null);
  const { events, loading, source } = useEvents();

  const eventsRef = useRef<HTMLDivElement>(null);

  const categoryCounts = useMemo(() => {
    const m = new Map<string, number>();
    for (const ev of events) m.set(ev.category, (m.get(ev.category) ?? 0) + 1);
    return [...m.entries()].sort((a, b) => b[1] - a[1]);
  }, [events]);

  const cityCounts = useMemo(() => {
    const m = new Map<string, number>();
    for (const ev of events) m.set(ev.city, (m.get(ev.city) ?? 0) + 1);
    return [...m.entries()].sort((a, b) => b[1] - a[1]);
  }, [events]);

  const filtered = useMemo(() => {
    const q = query.trim().toLowerCase();
    return events.filter((ev) => {
      const matchesCategory = !category || ev.category === category;
      const matchesCity = !city || ev.city === city;
      const matchesQuery =
        !q ||
        ev.title.toLowerCase().includes(q) ||
        ev.city.toLowerCase().includes(q) ||
        ev.venue.toLowerCase().includes(q);
      return matchesCategory && matchesCity && matchesQuery;
    });
  }, [events, category, city, query]);

  const hasFilters = Boolean(category || city || query.trim());

  const scrollToEvents = () => {
    window.requestAnimationFrame(() =>
      eventsRef.current?.scrollIntoView({ behavior: 'smooth', block: 'start' }),
    );
  };

  const toggleCategory = (c: string) => {
    setCategory((prev) => (prev === c ? null : c));
    scrollToEvents();
  };
  const toggleCity = (c: string) => {
    setCity((prev) => (prev === c ? null : c));
    scrollToEvents();
  };
  const resetFilters = () => {
    setCategory(null);
    setCity(null);
    setQuery('');
  };

  return (
    <div className="relative bg-gradient-to-b from-light-primary-container/50 via-light-surface to-light-surface">
      <div className="max-w-5xl w-full mx-auto px-gutter-md lg:px-8 py-section-sm flex flex-col gap-12">
        {/* En-tête */}
        <header className="flex flex-col items-center text-center gap-4 pt-2">
          <div className="flex items-center gap-3">
            <h1 className="font-headline text-headline-lg-mobile md:text-headline-lg text-light-on-background">
              Découvrir les événements
            </h1>
            {!loading && (
              <Badge tone={source === 'live' ? 'success' : 'neutral'} dot>
                {source === 'live' ? 'Live data' : 'Showcase data'}
              </Badge>
            )}
          </div>
          <p className="text-body-lg text-light-on-surface-variant max-w-xl">
            Explorez par catégorie, par ville, ou parcourez tous les événements vérifiés — réservation d'inventaire garantie côté serveur.
          </p>
          <div className="relative w-full max-w-xl mt-2">
            <span
              className="material-symbols-outlined text-light-on-surface-variant text-[20px] absolute left-4 top-1/2 -translate-y-1/2 pointer-events-none"
              aria-hidden="true"
            >
              search
            </span>
            <input
              type="search"
              value={query}
              onChange={(e) => setQuery(e.target.value)}
              placeholder="Rechercher un titre, une ville, un lieu…"
              aria-label="Rechercher un événement"
              className="w-full pl-11 pr-4 py-3 rounded-full border border-light-outline-variant bg-light-surface shadow-card text-body-md transition-shadow focus:outline-none focus:ring-2 focus:ring-electric-blue focus:border-electric-blue"
            />
          </div>
        </header>

        {/* Parcourir par catégorie */}
        {categoryCounts.length > 0 && (
          <section className="flex flex-col gap-5">
            <h2 className="font-title text-title-lg text-light-on-surface">Parcourir par catégorie</h2>
            <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-3">
              {categoryCounts.map(([cat, count]) => {
                const meta = CATEGORY_META[cat] ?? DEFAULT_CATEGORY_META;
                const active = category === cat;
                return (
                  <button
                    key={cat}
                    type="button"
                    aria-pressed={active}
                    onClick={() => toggleCategory(cat)}
                    className={`flex items-center gap-3.5 p-4 rounded-2xl bg-light-surface text-left shadow-card transition duration-state-change hover:-translate-y-0.5 hover:shadow-card-hover ${
                      active ? 'border-2 border-electric-blue ring-2 ring-electric-blue/15' : 'border border-light-outline-variant'
                    }`}
                  >
                    <span
                      className={`w-11 h-11 rounded-xl flex items-center justify-center shrink-0 ${meta.chip}`}
                      aria-hidden="true"
                    >
                      <span className="material-symbols-outlined text-[22px]">{meta.icon}</span>
                    </span>
                    <span className="flex flex-col min-w-0">
                      <span className="font-title text-title-md text-light-on-surface truncate">{cat}</span>
                      <span className="font-label text-label-sm text-light-on-surface-variant">{plural(count)}</span>
                    </span>
                  </button>
                );
              })}
            </div>
          </section>
        )}

        {/* Explorer par ville */}
        {cityCounts.length > 0 && (
          <section className="flex flex-col gap-5">
            <h2 className="font-title text-title-lg text-light-on-surface">Explorer par ville</h2>
            <div className="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-4 gap-3">
              {cityCounts.map(([c, count]) => {
                const active = city === c;
                return (
                  <button
                    key={c}
                    type="button"
                    aria-pressed={active}
                    onClick={() => toggleCity(c)}
                    className={`flex items-center gap-3 p-3 rounded-2xl bg-light-surface text-left shadow-card transition duration-state-change hover:-translate-y-0.5 hover:shadow-card-hover ${
                      active ? 'border-2 border-electric-blue ring-2 ring-electric-blue/15' : 'border border-light-outline-variant'
                    }`}
                  >
                    <span
                      className={`w-10 h-10 rounded-full flex items-center justify-center shrink-0 text-white ${cityColor(c)}`}
                      aria-hidden="true"
                    >
                      <span className="material-symbols-outlined text-[20px]">location_city</span>
                    </span>
                    <span className="flex flex-col min-w-0">
                      <span className="font-title text-title-md text-light-on-surface truncate">{c}</span>
                      <span className="font-label text-label-sm text-light-on-surface-variant">{plural(count)}</span>
                    </span>
                  </button>
                );
              })}
            </div>
          </section>
        )}

        {/* Événements */}
        <section ref={eventsRef} className="scroll-mt-24 flex flex-col gap-5">
          <div className="flex items-center justify-between gap-3 flex-wrap">
            <div className="flex items-baseline gap-3">
              <h2 className="font-title text-title-lg text-light-on-surface">Événements</h2>
              {!loading && (
                <span className="font-label text-label-md text-light-on-surface-variant">
                  {filtered.length} résultat{filtered.length > 1 ? 's' : ''}
                  {category ? ` · ${category}` : ''}
                  {city ? ` · ${city}` : ''}
                </span>
              )}
            </div>
            {hasFilters && (
              <button
                type="button"
                onClick={resetFilters}
                className="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-full border border-light-outline-variant bg-light-surface text-light-on-surface-variant font-label text-label-md hover:text-light-on-surface hover:border-light-outline transition"
              >
                <span className="material-symbols-outlined text-[18px]" aria-hidden="true">close</span>
                Réinitialiser
              </button>
            )}
          </div>

          {loading ? (
            <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
              {Array.from({ length: 6 }).map((_, i) => (
                <div
                  key={i}
                  className="bg-light-surface rounded-2xl border border-light-outline-variant shadow-card overflow-hidden"
                >
                  <Skeleton className="h-44 w-full rounded-none" />
                  <div className="p-5 flex flex-col gap-3">
                    <Skeleton className="h-4 w-24" />
                    <Skeleton className="h-6 w-3/4" />
                    <Skeleton className="h-4 w-1/2" />
                  </div>
                </div>
              ))}
            </div>
          ) : filtered.length === 0 ? (
            <div className="bg-light-surface rounded-2xl border border-light-outline-variant shadow-card">
              <EmptyState
                icon="search_off"
                title="Aucun événement ne correspond"
                description="Essayez un autre mot-clé ou réinitialisez les filtres pour tout revoir."
                action={
                  <button
                    type="button"
                    onClick={resetFilters}
                    className="px-4 py-2.5 rounded-lg bg-electric-blue text-light-on-primary font-label text-label-md shadow-brand hover:brightness-110 transition"
                  >
                    Réinitialiser les filtres
                  </button>
                }
              />
            </div>
          ) : (
            <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
              {filtered.map((ev) => (
                <article
                  key={ev.id}
                  className="group bg-light-surface rounded-2xl border border-light-outline-variant overflow-hidden flex flex-col justify-between shadow-card hover:shadow-card-hover hover:-translate-y-1 transition duration-surface-enter ease-surface-enter"
                >
                  <div>
                    <div className="relative h-44 w-full overflow-hidden bg-midnight-navy">
                      <img
                        src={ev.imageUrl}
                        alt={ev.title}
                        className="w-full h-full object-cover transition-transform duration-500 ease-surface-enter group-hover:scale-105"
                      />
                      <span className="absolute top-3 left-3">
                        <Badge tone="success" dot>
                          {ev.badge}
                        </Badge>
                      </span>
                    </div>
                    <div className="p-5 flex flex-col gap-2">
                      <div className="flex items-center justify-between">
                        <Badge tone="secondary">{ev.category}</Badge>
                        <span className="font-mono text-mono-sm text-light-on-surface-variant">{ev.city}</span>
                      </div>
                      <h3 className="font-title text-title-lg text-light-on-surface">{ev.title}</h3>
                      <p className="text-body-sm text-light-on-surface-variant">
                        {ev.venue} · {new Date(ev.startsAt).toLocaleString('fr-FR')}
                      </p>
                    </div>
                  </div>
                  <div className="px-5 pb-5 flex items-center justify-between pt-3 border-t border-light-outline-variant">
                    <span className="font-mono text-mono-md text-light-on-surface">
                      {ev.ticketTypes && ev.ticketTypes.length > 0
                        ? `Dès ${formatMoney(Math.min(...ev.ticketTypes.map((t) => t.priceCents)))}`
                        : 'Billets bientôt'}
                    </span>
                    <Link
                      to={`/events/${ev.id}`}
                      className="px-4 py-2 rounded-lg bg-electric-blue text-light-on-primary font-label text-label-md shadow-brand hover:brightness-110 transition duration-state-change"
                    >
                      Voir les détails
                    </Link>
                  </div>
                </article>
              ))}
            </div>
          )}
        </section>
      </div>
    </div>
  );
}
