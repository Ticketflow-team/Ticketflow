import { QRCodeSVG } from 'qrcode.react';
import { useEffect, useState } from 'react';
import { useParams } from 'react-router-dom';
import { DashboardShell } from '../components/DashboardShell';
import { SHOWCASE_EVENTS } from '../data/mockData';

/**
 * Screen 10 (T25) : Billet QR rotatif toutes les 30 secondes.
 * Une capture d'écran expire automatiquement après 30 s.
 */
export function DigitalTicketPassPage() {
  const { id } = useParams();
  const event = SHOWCASE_EVENTS.find((e) => e.id === id) ?? SHOWCASE_EVENTS[0];
  const [secondsLeft, setSecondsLeft] = useState(30);
  const [windowIndex, setWindowIndex] = useState(() => Math.floor(Date.now() / 30000));

  useEffect(() => {
    const timer = window.setInterval(() => {
      const nowSec = Math.floor(Date.now() / 1000);
      const remaining = 30 - (nowSec % 30);
      setSecondsLeft(remaining);
      setWindowIndex(Math.floor(nowSec / 30));
    }, 1000);
    return () => window.clearInterval(timer);
  }, []);

  const qrPayload = JSON.stringify({
    alg: 'Ed25519',
    kid: 'tf-key-2026-12',
    ticketId: id ?? event.id,
    win: windowIndex,
  });

  const ringRadius = 18;
  const ringCircumference = 2 * Math.PI * ringRadius;
  const ringOffset = ringCircumference * (1 - secondsLeft / 30);

  return (
    <DashboardShell portal="customer" title="Digital Ticket & QR Pass">
      <div className="max-w-lg w-full mx-auto py-4 flex flex-col gap-6">
        <div className="bg-midnight-navy text-light-inverse-on-surface rounded-2xl overflow-hidden border border-white/10 flex flex-col items-center gap-5 text-center shadow-elevated">
          <div className="relative h-36 w-full overflow-hidden">
            <img src={event.imageUrl} alt={event.title} className="w-full h-full object-cover opacity-70" />
            <div className="absolute inset-0 bg-gradient-to-t from-midnight-navy via-midnight-navy/40 to-transparent" />
          </div>
          <div className="px-6 pb-6 flex flex-col items-center gap-5 -mt-6 relative">
            <span className="inline-flex items-center gap-1.5 px-3 py-1 rounded-full bg-success-container text-on-success-container font-label text-label-md">
              <span className="material-symbols-outlined text-[16px]" aria-hidden="true">
                encrypted
              </span>
              Ed25519 Rotating Pass · Anti-Screenshot (T25)
            </span>

            <div>
              <h2 className="font-headline text-headline-md">{event.title}</h2>
              <p className="text-body-sm text-dark-on-surface-variant">
                {event.venue}, {event.city}
              </p>
            </div>

            <div className="bg-white p-4 rounded-xl shadow-lg ring-1 ring-black/5">
              <QRCodeSVG value={qrPayload} size={200} level="M" />
            </div>

            <div className="w-full flex items-center justify-center gap-3">
              <span className="relative inline-flex items-center justify-center shrink-0">
                <svg width="44" height="44" viewBox="0 0 44 44" className="-rotate-90" aria-hidden="true">
                  <circle cx="22" cy="22" r={ringRadius} fill="none" stroke="rgba(255,255,255,0.12)" strokeWidth="3" />
                  <circle
                    cx="22"
                    cy="22"
                    r={ringRadius}
                    fill="none"
                    stroke="#2E8BFF"
                    strokeWidth="3"
                    strokeLinecap="round"
                    strokeDasharray={ringCircumference}
                    strokeDashoffset={ringOffset}
                  />
                </svg>
                <span className="absolute font-mono text-mono-sm tabular-nums text-dark-primary">
                  {secondsLeft}
                </span>
              </span>
              <div className="flex flex-col items-start">
                <p className="font-mono text-mono-md text-dark-primary">Rotates in {secondsLeft}s</p>
                <p className="font-mono text-mono-sm text-dark-on-surface-variant break-all">
                  win #{windowIndex} · kid=tf-key-2026-12
                </p>
              </div>
            </div>
          </div>
        </div>
      </div>
    </DashboardShell>
  );
}
