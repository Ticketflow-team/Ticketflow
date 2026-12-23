import type { ReactNode } from 'react';

type Tone = 'neutral' | 'brand' | 'secondary' | 'success' | 'warning' | 'error' | 'outline';

const TONES: Record<Tone, string> = {
  neutral: 'bg-light-surface-container text-light-on-surface-variant',
  brand: 'bg-light-primary-container text-light-on-primary-container',
  secondary: 'text-light-on-surface-variant',
  success: 'bg-success-container text-on-success-container',
  warning: 'bg-warning-container text-on-warning-container',
  error: 'bg-error-container text-on-error-container',
  outline: 'border border-light-outline-variant text-light-on-surface-variant',
};

export function Badge({
  tone = 'neutral',
  dot = false,
  icon,
  children,
}: {
  tone?: Tone;
  dot?: boolean;
  icon?: string;
  children: ReactNode;
}) {
  return (
    <span
      className={`inline-flex items-center gap-1.5 rounded-full px-2.5 py-0.5 font-label text-label-sm whitespace-nowrap ${TONES[tone]}`}
    >
      {dot && <span className="w-1.5 h-1.5 rounded-full bg-current opacity-70" aria-hidden="true" />}
      {icon && (
        <span className="material-symbols-outlined text-[14px]" aria-hidden="true">
          {icon}
        </span>
      )}
      {children}
    </span>
  );
}
