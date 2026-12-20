import { useMemo, useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { formatMoney } from '../api/client';
import { SHOWCASE_EVENTS } from '../data/mockData';

export function EventCataloguePage() {
  const [searchParams] = useSearchParams();
  const [query, setQuery] = useState(searchParams.get('q') ?? '');
  const [category, setCategory] = useState(searchParams.get('category') ?? 'All');

  const filtered = useMemo(() => {
    return SHOWCASE_EVENTS.filter((ev) => {
      const matchesCategory = category === 'All' || ev.category === category;
      const matchesQuery =
        !query.trim() ||
        ev.title.toLowerCase().includes(query.toLowerCase()) ||
        ev.city.toLowerCase().includes(query.toLowerCase()) ||
        ev.venue.toLowerCase().includes(query.toLowerCase());
      return matchesCategory && matchesQuery;
    });
  }, [category, query]);

  return (
    <div className="max-w-7xl w-full mx-auto px-gutter-md lg:px-page-margin py-8 flex flex-col gap-6">
      <div className="flex flex-col md:flex-row md:items-center justify-between gap-4">
        <div>
          <h1 className="font-headline text-headline-lg-mobile md:text-headline-lg">Event Catalogue</h1>
          <p className="text-body-md text-light-on-surface-variant">
            Browse verified events backed by server-side inventory reservation.
          </p>
        </div>

        <div className="flex flex-wrap gap-3">
          <input
            type="search"
            value={query}
            onChange={(e) => setQuery(e.target.value)}
            placeholder="Filter by title, city, venue..."
            className="px-3.5 py-2 rounded border border-light-outline-variant bg-light-surface text-body-md"
          />
          <select
            value={category}
            onChange={(e) => setCategory(e.target.value)}
            aria-label="Category filter"
            className="px-3.5 py-2 rounded border border-light-outline-variant bg-light-surface text-body-md"
          >
            <option value="All">All categories</option>
            <option value="Concerts">Concerts</option>
            <option value="Summits">Summits</option>
            <option value="Exhibitions">Exhibitions</option>
            <option value="Workshops">Workshops</option>
          </select>
        </div>
      </div>

      <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
        {filtered.map((ev) => (
          <article
            key={ev.id}
            className="bg-light-surface rounded-md border border-light-outline-variant overflow-hidden flex flex-col justify-between hover:shadow-md transition-shadow"
          >
            <div>
              <div className="relative h-44 w-full overflow-hidden bg-midnight-navy">
                <img
                  src={ev.imageUrl}
                  alt={ev.title}
                  className="w-full h-full object-cover"
                />
                <span className="absolute top-3 left-3 px-2 py-0.5 rounded bg-success-container text-on-success-container font-label text-label-sm">
                  {ev.badge}
                </span>
              </div>
              <div className="p-5 flex flex-col gap-2">
                <div className="flex items-center justify-between text-label-md">
                  <span className="px-2 py-0.5 rounded bg-light-secondary-container text-light-on-secondary-container">
                    {ev.category}
                  </span>
                  <span className="font-mono text-light-on-surface-variant">{ev.city}</span>
                </div>
                <h2 className="font-title text-title-lg">{ev.title}</h2>
                <p className="text-body-sm text-light-on-surface-variant">
                  {ev.venue} · {new Date(ev.startsAt).toLocaleString()}
                </p>
              </div>
            </div>
            <div className="px-5 pb-5 flex items-center justify-between pt-3 border-t border-light-outline-variant">
              <span className="font-mono text-mono-md">
                From {formatMoney(Math.min(...ev.ticketTypes.map((t) => t.priceCents)))}
              </span>
              <Link
                to={`/events/${ev.id}`}
                className="px-4 py-2 rounded bg-electric-blue text-light-on-primary font-label text-label-md hover:opacity-90"
              >
                View details
              </Link>
            </div>
          </article>
        ))}
      </div>
    </div>
  );
}
