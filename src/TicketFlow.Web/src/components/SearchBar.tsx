import { useEffect, useState, type FormEvent } from 'react';
import { ChevronDown, Search, X } from 'lucide-react';
import { CATEGORIES } from '../data/events';

type SearchBarProps = {
  initialQuery?: string;
  initialCategory?: string;
  onSearch: (query: string, category: string) => void;
  variant?: 'hero' | 'panel';
  autoFocus?: boolean;
};

export function SearchBar({
  initialQuery = '',
  initialCategory = 'All',
  onSearch,
  variant = 'hero',
  autoFocus = false,
}: SearchBarProps) {
  const [query, setQuery] = useState(initialQuery);
  const [category, setCategory] = useState('All');

  useEffect(() => {
    setQuery(initialQuery);
    setCategory(CATEGORIES.includes(initialCategory as (typeof CATEGORIES)[number]) ? initialCategory : 'All');
  }, [initialQuery, initialCategory]);

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    onSearch(query.trim(), category);
  }

  return (
    <form className={`search-bar search-bar--${variant}`} role="search" onSubmit={handleSubmit}>
      <div className="search-field">
        <Search size={20} aria-hidden="true" />
        <input
          type="search"
          value={query}
          onChange={(event) => setQuery(event.target.value)}
          placeholder="Events, artists, venues or cities"
          aria-label="Search events"
          autoFocus={autoFocus}
          autoComplete="off"
        />
        {query && (
          <button
            type="button"
            className="search-clear"
            onClick={() => setQuery('')}
            aria-label="Clear search"
          >
            <X size={16} aria-hidden="true" />
          </button>
        )}
      </div>

      <span className="search-divider" aria-hidden="true" />

      <label className="search-select">
        <span className="sr-only">Category</span>
        <select value={category} onChange={(event) => setCategory(event.target.value)}>
          <option value="All">All categories</option>
          {CATEGORIES.map((item) => (
            <option key={item} value={item}>
              {item}
            </option>
          ))}
        </select>
        <ChevronDown size={16} aria-hidden="true" />
      </label>

      <button className="btn btn-primary search-submit" type="submit">
        <span>Find events</span>
        <Search size={17} aria-hidden="true" />
      </button>
    </form>
  );
}
