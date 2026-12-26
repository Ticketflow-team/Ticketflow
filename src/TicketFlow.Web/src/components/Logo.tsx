type LogoProps = {
  theme?: 'light' | 'dark';
  compact?: boolean;
};

export function Logo({ theme = 'light', compact = false }: LogoProps) {
  return (
    <a className={`brand brand--${theme}`} href="#/" aria-label="TicketFlow Guardian home">
      <img
        src="/logo-ticket.png"
        alt=""
        aria-hidden="true"
        className="brand-mark"
        width={34}
        height={34}
        style={{ objectFit: 'contain' }}
      />
      {!compact && (
        <span className="brand-word">
          TicketFlow <em>Guardian</em>
        </span>
      )}
    </a>
  );
}
