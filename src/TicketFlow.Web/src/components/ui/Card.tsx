import type { HTMLAttributes, ReactNode } from 'react';

interface CardProps extends HTMLAttributes<HTMLDivElement> {
  hover?: boolean;
  children: ReactNode;
}

export function Card({ hover = false, className = '', children, ...rest }: CardProps) {
  return (
    <div
      className={`bg-light-surface rounded-2xl border border-light-outline-variant shadow-card ${
        hover
          ? 'hover:shadow-card-hover hover:-translate-y-1 transition duration-surface-enter ease-surface-enter'
          : ''
      } ${className}`}
      {...rest}
    >
      {children}
    </div>
  );
}
