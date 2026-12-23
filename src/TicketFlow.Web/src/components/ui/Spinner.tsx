export function Spinner({ className = '' }: { className?: string }) {
  return (
    <span
      role="status"
      aria-label="Loading"
      className={`inline-block w-5 h-5 rounded-full border-2 border-light-outline-variant border-t-electric-blue animate-spin ${className}`}
    />
  );
}

export function Skeleton({ className = '' }: { className?: string }) {
  return (
    <span
      className={`block rounded-md bg-light-surface-container animate-pulse ${className}`}
      aria-hidden="true"
    />
  );
}
