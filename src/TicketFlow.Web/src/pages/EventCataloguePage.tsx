import { useMemo, useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { formatMoney } from '../api/client';
import { useEvents } from '../api/useEvents';
import { Badge, EmptyState, Skeleton } from '../components/ui';

export function EventCataloguePage() {
  const [searchParams] = useSearchParams();
  const [query, setQuery] = useState(searchParams.get('q') ?? '');
  const [category, setCategory] = useState(searchParams.get('category') ?? 'All');
  const { events, loading, source } = useEvents();

  const categories = useMemo(
    () => ['All', ...Array.from(new Set(events.map((ev) => ev.category)))],
    [events],
  );

  const filtered = useMemo(() => {
    return events.filter((ev) => {
      const matchesCategory = category === 'All' || ev.category === category;
      const matchesQuery =
        !query.trim() ||
        ev.title.toLowerCase().includes(query.toLowerCase()) ||
        ev.city.toLowerCase().includes(query.toLowerCase()) ||
        ev.venue.toLowerCase().includes(query.toLowerCase());
      return matchesCategory && matchesQuery;
    });
  }, [events, category, query]);

  return (
    <div className="max-w-7xl w-full mx-auto px-gutter-md lg:px-page-margin py-section-sm flex flex-col gap-8">
      <div className="flex flex-col gap-6">
        <div className="flex flex-col md:flex-row md:items-end justify-between gap-4">
          <div className="flex flex-col gap-2">
            <div className="flex items-center gap-3">
              <h1 className="font-headline text-headline-lg-mobile md:text-headline-lg text-light-on-background">
                Event catalogue
              </h1>
              {!loading && (
                <Badge tone={source === 'live' ? 'success' : 'neutral'} dot>
                  {source === 'live' ? 'Live data' : 'Showcase data'}
                </Badge>
              )}
            </div>
            <p className="text-body-lg text-light-on-surface-variant">
              Browse verified events backed by server-side inventory reservation.
            </p>
          </div>

          <div className="relative w-full md:w-80">
            <span
              className="material-symbols-outlined text-light-on-surface-variant text-[20px] absolute left-3 top-1/2 -translate-y-1/2 pointer-events-none"
              aria-hidden="true"
            >
              search
            </span>
            <input
              type="search"
              value={query}
              onChange={(e) => setQuery(e.target.value)}
              placeholder="Filter by title, city, venue…"
              className="w-full pl-10 pr-4 py-2.5 rounded-lg border border-light-outline-variant bg-light-surface text-body-md transition-shadow focus:outline-none focus:ring-2 focus:ring-electric-blue focus:border-electric-blue"
            />
          </div>
        </div>

        {/* Category chips */}
        <div className="flex flex-wrap gap-2" role="tablist" aria-label="Category filter">
          {categories.map((cat) => {
            const active = cat === category;
            return (
              <button
                key={cat}
                type="button"
                role="tab"
                aria-selected={active}
                onClick={() => setCategory(cat)}
                className={`px-4 py-2 rounded-full font-label text-label-md transition duration-state-change ${
                  active
                    ? 'bg-electric-blue text-light-on-primary shadow-brand'
                    : 'bg-light-surface border border-light-outline-variant text-light-on-surface-variant hover:border-light-outline hover:text-light-on-surface'
                }`}
              >
                {cat}
              </button>
            );
          })}
        </div>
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
            title="No events match your search"
            description="Try a different keyword or clear the category filter to see everything."
            action={
              <button
                type="button"
                onClick={() => {
                  setQuery('');
                  setCategory('All');
                }}
                className="px-4 py-2.5 rounded-lg bg-electric-blue text-light-on-primary font-label text-label-md shadow-brand hover:brightness-110 transition"
              >
                Clear filters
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
                  <h2 className="font-title text-title-lg text-light-on-surface">{ev.title}</h2>
                  <p className="text-body-sm text-light-on-surface-variant">
                    {ev.venue} · {new Date(ev.startsAt).toLocaleString()}
                  </p>
                </div>
              </div>
              <div className="px-5 pb-5 flex items-center justify-between pt-3 border-t border-light-outline-variant">
                <span className="font-mono text-mono-md text-light-on-surface">
                  {ev.ticketTypes && ev.ticketTypes.length > 0
                    ? `From ${formatMoney(Math.min(...ev.ticketTypes.map((t) => t.priceCents)))}`
                    : 'Tickets soon'}
                </span>
                <Link
                  to={`/events/${ev.id}`}
                  className="px-4 py-2 rounded-lg bg-electric-blue text-light-on-primary font-label text-label-md shadow-brand hover:brightness-110 transition duration-state-change"
                >
                  View details
                </Link>
              </div>
            </article>
          ))}
        </div>
      )}
    </div>
  );
}
