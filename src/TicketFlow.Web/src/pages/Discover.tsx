import { useMemo, useState } from 'react';
import { ArrowUpRight, CalendarX2, ChevronDown, MapPin, Search, SlidersHorizontal, X } from 'lucide-react';
import { CATEGORIES, EVENTS, type Category, type EventItem } from '../data/events';
import { CATEGORY_META } from '../lib/categories';
import { navigate } from '../lib/useHashRoute';
import { EventCard } from '../components/EventCard';
import { Reveal } from '../components/Reveal';
import { SearchBar } from '../components/SearchBar';

type DiscoverProps = {
  initialQuery: string;
  initialCategory: string;
  savedIds: string[];
  onToggleSave: (eventId: string) => void;
};

type SortKey = 'date' | 'price-asc' | 'price-desc' | 'rating';

const SORT_LABELS: Record<SortKey, string> = {
  date: 'Soonest first',
  'price-asc': 'Price: low to high',
  'price-desc': 'Price: high to low',
  rating: 'Top rated',
};

function minPrice(event: EventItem): number {
  return Math.min(...event.tiers.map((tier) => tier.price));
}

export function Discover({ initialQuery, initialCategory, savedIds, onToggleSave }: DiscoverProps) {
  const validInitialCategory =
    initialCategory === 'All' || CATEGORIES.includes(initialCategory as Category) ? initialCategory : 'All';

  const [query, setQuery] = useState(initialQuery);
  const [category, setCategory] = useState<string>(validInitialCategory);
  const [city, setCity] = useState('All');
  const [sort, setSort] = useState<SortKey>('date');

  const cities = useMemo(() => Array.from(new Set(EVENTS.map((event) => event.city))).sort(), []);

  const filtered = useMemo(() => {
    const needle = query.trim().toLowerCase();

    return EVENTS.filter((event) => {
      const matchesQuery =
        !needle ||
        [event.title, event.tagline, event.city, event.venue, event.category, event.description]
          .join(' ')
          .toLowerCase()
          .includes(needle);
      const matchesCategory = category === 'All' || event.category === category;
      const matchesCity = city === 'All' || event.city === city;
      return matchesQuery && matchesCategory && matchesCity;
    }).sort((a, b) => {
      if (sort === 'price-asc') return minPrice(a) - minPrice(b);
      if (sort === 'price-desc') return minPrice(b) - minPrice(a);
      if (sort === 'rating') return b.rating - a.rating || b.reviews - a.reviews;
      return a.sortDate.localeCompare(b.sortDate);
    });
  }, [query, category, city, sort]);

  const hasFilters = Boolean(query.trim()) || category !== 'All' || city !== 'All' || sort !== 'date';

  function handleSearch(nextQuery: string, nextCategory: string) {
    const params = new URLSearchParams();
    if (nextQuery) params.set('q', nextQuery);
    if (nextCategory && nextCategory !== 'All') params.set('category', nextCategory);
    const search = params.toString();
    navigate(`/events${search ? `?${search}` : ''}`);
  }

  function clearFilters() {
    setQuery('');
    setCategory('All');
    setCity('All');
    setSort('date');
    navigate('/events');
  }

  return (
    <>
      <section className="page-head page-head--discover">
        <div className="page-head-orb" aria-hidden="true" />
        <div className="container page-head-inner">
          <nav className="breadcrumb breadcrumb--light" aria-label="Breadcrumb">
            <a href="#/">Home</a>
            <span aria-hidden="true">/</span>
            <span>Discover</span>
          </nav>
          <div className="page-head-row">
            <div>
                              <span className="eyebrow eyebrow--light">The 2027 Moroccan edit</span>
              <h1>
                Find your next <em>great night.</em>
              </h1>
              <p>
                {EVENTS.length} hand-picked events across Morocco. Filter by what you love, where you are
                and how you want to spend your time.
              </p>
            </div>
            <div className="page-head-stat" aria-hidden="true">
              <strong>{String(EVENTS.length).padStart(2, '0')}</strong>
              <span>curated events</span>
              <small>Concerts · Summits · Exhibitions · Workshops</small>
            </div>
          </div>
        </div>
      </section>

      <div className="container filters-wrap">
        <div className="filters-card">
          <SearchBar
            variant="panel"
            initialQuery={initialQuery}
            initialCategory={validInitialCategory}
            onSearch={handleSearch}
          />

          <div className="filters-row">
            <div className="filter-group filter-group--categories" role="group" aria-label="Filter by category">
              <button
                type="button"
                className={`filter-pill ${category === 'All' ? 'is-active' : ''}`}
                aria-pressed={category === 'All'}
                onClick={() => setCategory('All')}
              >
                All
              </button>
              {CATEGORIES.map((item) => (
                <button
                  key={item}
                  type="button"
                  className={`filter-pill ${category === item ? 'is-active' : ''}`}
                  aria-pressed={category === item}
                  onClick={() => setCategory(item)}
                >
                  {item}
                </button>
              ))}
            </div>

            <div className="filter-selects">
              <label className="filter-select">
                <MapPin size={15} aria-hidden="true" />
                <span className="sr-only">Filter by city</span>
                <select value={city} onChange={(event) => setCity(event.target.value)}>
                  <option value="All">All cities</option>
                  {cities.map((item) => (
                    <option key={item} value={item}>
                      {item}
                    </option>
                  ))}
                </select>
                <ChevronDown size={15} aria-hidden="true" />
              </label>

              <label className="filter-select">
                <SlidersHorizontal size={15} aria-hidden="true" />
                <span className="sr-only">Sort events</span>
                <select value={sort} onChange={(event) => setSort(event.target.value as SortKey)}>
                  {(Object.keys(SORT_LABELS) as SortKey[]).map((key) => (
                    <option key={key} value={key}>
                      {SORT_LABELS[key]}
                    </option>
                  ))}
                </select>
                <ChevronDown size={15} aria-hidden="true" />
              </label>
            </div>
          </div>
        </div>
      </div>

      <section className="discover-results">
        <div className="container">
          <div className="results-bar">
            <p aria-live="polite">
              <strong>{filtered.length}</strong> {filtered.length === 1 ? 'event' : 'events'}
              {category !== 'All' && (
                <>
                  {' '}
                  in <span>{category}</span>
                </>
              )}
              {city !== 'All' && (
                <>
                  {' '}
                  in <span>{city}</span>
                </>
              )}
              {query.trim() && (
                <>
                  {' '}
                  for “<span>{query.trim()}</span>”
                </>
              )}
            </p>
            {hasFilters && (
              <button type="button" className="clear-filters" onClick={clearFilters}>
                <X size={15} aria-hidden="true" />
                Clear filters
              </button>
            )}
          </div>

          {filtered.length > 0 ? (
            <div className="events-grid events-grid--discover">
              {filtered.map((event, index) => (
                <Reveal key={event.id} className="event-cell" delay={Math.min(index, 5) * 60}>
                  <EventCard
                    event={event}
                    saved={savedIds.includes(event.id)}
                    onToggleSave={onToggleSave}
                  />
                </Reveal>
              ))}
            </div>
          ) : (
            <div className="empty-state empty-state--large">
              <span className="empty-icon">
                <CalendarX2 size={30} aria-hidden="true" />
              </span>
              <h2>No events match that mix yet.</h2>
              <p>
                Try a different city, a broader search or another category. Your next great night is
                still out there.
              </p>
              <div className="empty-actions">
                <button type="button" className="btn btn-primary" onClick={clearFilters}>
                  Clear all filters
                </button>
                <a href="#/" className="btn btn-ghost">
                  Back to home
                  <ArrowUpRight size={17} aria-hidden="true" />
                </a>
              </div>
            </div>
          )}

          {filtered.length > 0 && (
            <aside className="discover-help" aria-label="Search tip">
              <span className="discover-help-icon">
                <Search size={18} aria-hidden="true" />
              </span>
              <p>
                <strong>Looking for something specific?</strong> Search by artist, venue or city. Try
                “Marrakech”, “jazz” or “zellige”.
              </p>
              <div className="discover-help-links">
                {CATEGORIES.map((item) => {
                  const meta = CATEGORY_META[item];
                  return (
                    <a key={item} href={`#/events?category=${encodeURIComponent(item)}`}>
                      {meta.name}
                    </a>
                  );
                })}
              </div>
            </aside>
          )}
        </div>
      </section>
    </>
  );
}
