import { QRCodeSVG } from 'qrcode.react';
import { useEffect, useState } from 'react';
import { useParams } from 'react-router-dom';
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
    <div className="max-w-lg w-full mx-auto px-gutter-md py-10 flex flex-col gap-6">
      <div className="bg-midnight-navy text-light-inverse-on-surface rounded-lg p-6 border border-dark-outline flex flex-col items-center gap-5 text-center shadow-xl">
        <span className="px-3 py-1 rounded-full bg-success-container text-on-success-container font-label text-label-md">
          Ed25519 Rotating Pass · Anti-Screenshot (T25)
        </span>

        <div>
          <h1 className="font-headline text-headline-md">{event.title}</h1>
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
  );
}
