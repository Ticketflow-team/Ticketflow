import type { ButtonHTMLAttributes, ReactNode } from 'react';

type Variant = 'primary' | 'secondary' | 'outline' | 'ghost' | 'danger';
type Size = 'sm' | 'md' | 'lg';

const VARIANTS: Record<Variant, string> = {
  primary: 'bg-electric-blue text-light-on-primary shadow-brand hover:brightness-110',
  secondary: 'bg-midnight-navy text-light-inverse-on-surface hover:bg-deep-navy',
  outline:
    'border border-light-outline-variant bg-light-surface text-light-on-surface hover:border-light-outline hover:bg-light-surface-container-low',
  ghost: 'text-light-on-surface hover:bg-light-surface-container',
  danger: 'bg-error text-on-error shadow-sm hover:brightness-110',
};

const SIZES: Record<Size, string> = {
  sm: 'px-3 py-1.5 text-label-md',
  md: 'px-4 py-2.5 text-label-lg',
  lg: 'px-6 py-3 text-label-lg',
};

interface ButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: Variant;
  size?: Size;
  icon?: string;
  loading?: boolean;
  children: ReactNode;
}

export function Button({
  variant = 'primary',
  size = 'md',
  icon,
  loading = false,
  className = '',
  children,
  disabled,
  ...rest
}: ButtonProps) {
  return (
    <button
      disabled={disabled ?? loading}
      className={`inline-flex items-center justify-center gap-2 rounded-lg font-label transition duration-state-change disabled:opacity-50 disabled:pointer-events-none focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-electric-blue focus-visible:ring-offset-2 ${VARIANTS[variant]} ${SIZES[size]} ${className}`}
      {...rest}
    >
      {loading ? (
        <span
          className="inline-block w-4 h-4 rounded-full border-2 border-current border-r-transparent border-b-transparent animate-spin"
          aria-hidden="true"
        />
      ) : (
        icon && (
          <span className="material-symbols-outlined text-[18px]" aria-hidden="true">
            {icon}
          </span>
        )
      )}
      {children}
    </button>
  );
}
