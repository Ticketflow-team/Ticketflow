import type { ReactNode } from 'react';

export function SectionHeading({
  eyebrow,
  title,
  description,
  align = 'left',
  action,
}: {
  eyebrow?: string;
  title: string;
  description?: string;
  align?: 'left' | 'center';
  action?: ReactNode;
}) {
  return (
    <div className="flex flex-col gap-4">
      <div
        className={`flex flex-col gap-3 ${
          align === 'center' ? 'items-center text-center max-w-2xl mx-auto' : 'max-w-2xl'
        }`}
      >
        {eyebrow && (
          <span className="font-label text-label-md uppercase tracking-wider text-light-primary">
            {eyebrow}
          </span>
        )}
        <h2 className="font-headline text-headline-md text-light-on-background">{title}</h2>
        {description && <p className="text-body-lg text-light-on-surface-variant">{description}</p>}
      </div>
      {action}
    </div>
  );
}
