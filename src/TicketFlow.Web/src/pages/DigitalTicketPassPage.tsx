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

  return (
    <DashboardShell portal="customer" title="Digital Ticket & QR Pass">
      <div className="max-w-lg w-full mx-auto py-4 flex flex-col gap-6">
        <div className="bg-midnight-navy text-light-inverse-on-surface rounded-lg overflow-hidden border border-dark-outline flex flex-col items-center gap-5 text-center shadow-xl">
          <div className="relative h-36 w-full overflow-hidden">
            <img src={event.imageUrl} alt={event.title} className="w-full h-full object-cover opacity-70" />
            <div className="absolute inset-0 bg-gradient-to-t from-midnight-navy via-midnight-navy/40 to-transparent" />
          </div>
          <div className="px-6 pb-6 flex flex-col items-center gap-5 -mt-6 relative">
            <span className="px-3 py-1 rounded-full bg-success-container text-on-success-container font-label text-label-md">
              Ed25519 Rotating Pass · Anti-Screenshot (T25)
            </span>

            <div>
              <h2 className="font-headline text-headline-md">{event.title}</h2>
              <p className="text-body-sm text-dark-on-surface-variant">{event.venue}, {event.city}</p>
            </div>

            <div className="bg-white p-4 rounded-md">
              <QRCodeSVG value={qrPayload} size={200} level="M" />
            </div>

            <div className="w-full flex flex-col gap-1">
              <p className="font-mono text-mono-md text-dark-primary">
                Rotates in {secondsLeft}s · Window #{windowIndex}
              </p>
              <p className="font-mono text-mono-sm text-dark-on-surface-variant break-all">
                alg=Ed25519 · kid=tf-key-2026-12
              </p>
            </div>
          </div>
        </div>
      </div>
    </DashboardShell>
  );
}
