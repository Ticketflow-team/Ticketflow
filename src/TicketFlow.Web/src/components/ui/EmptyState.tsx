import type { ReactNode } from 'react';

export function EmptyState({
  icon = 'inbox',
  title,
  description,
  action,
}: {
  icon?: string;
  title: string;
  description?: string;
  action?: ReactNode;
}) {
  return (
    <div className="flex flex-col items-center justify-center text-center gap-3 py-16 px-6">
      <span
        className="w-14 h-14 rounded-2xl bg-light-surface-container flex items-center justify-center text-light-on-surface-variant"
        aria-hidden="true"
      >
        <span className="material-symbols-outlined text-[28px]">{icon}</span>
      </span>
      <h3 className="font-title text-title-lg text-light-on-surface">{title}</h3>
      {description && (
        <p className="text-body-md text-light-on-surface-variant max-w-sm">{description}</p>
      )}
      {action && <div className="mt-2">{action}</div>}
    </div>
  );
}
