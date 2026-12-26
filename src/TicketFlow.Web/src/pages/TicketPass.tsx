import { useEffect, useState } from 'react';
import { ArrowLeft, CalendarDays, Copy, MapPin, RefreshCw, ShieldCheck } from 'lucide-react';
import { EVENTS, findEventById } from '../data/events';
import { getTier, type TicketOrder } from '../lib/format';
import { navigate, useHashRoute } from '../lib/useHashRoute';
import { DashboardShell } from '../components/DashboardShell';
import { QrArt } from '../components/QrArt';
import type { User } from '../types';

type TicketPassProps = {
  user: User;
  tickets: TicketOrder[];
  notify: (message: string) => void;
};

const WINDOW_MS = 30_000;

type PassInfo = {
  seedBase: string;
  title: string;
  image: string;
  imageAlt: string;
  dateLabel: string;
  timeLabel: string;
  venue: string;
  city: string;
  tierName: string;
  qty: number;
  holder: string;
  orderId: string;
  sample: boolean;
};

function resolvePass(passId: string, tickets: TicketOrder[]): PassInfo | null {
  if (passId === 'SAMPLE~layali-gnaoua~standing') {
    const event = EVENTS[0];
    const tier = event.tiers[0];
    return {
      seedBase: 'SAMPLE~layali-gnaoua~standing',
      title: event.title,
      image: event.image,
      imageAlt: event.imageAlt,
      dateLabel: event.dateLabel,
      timeLabel: event.timeLabel,
      venue: event.venue,
      city: event.city,
      tierName: tier.name,
      qty: 1,
      holder: 'Sample pass',
      orderId: 'SAMPLE',
      sample: true,
    };
  }

  const [orderId, eventId, tierId] = passId.split('~');
  const order = tickets.find((entry) => entry.id === orderId);
  const event = findEventById(eventId ?? '');
  const tier = getTier(eventId ?? '', tierId ?? '');
  const item = order?.items.find((entry) => entry.eventId === eventId && entry.tierId === tierId);
  if (!order || !event || !tier || !item) return null;

  return {
    seedBase: `${order.id}:${event.id}:${tier.id}:${order.attendeeEmail}`,
    title: event.title,
    image: event.image,
    imageAlt: event.imageAlt,
    dateLabel: event.dateLabel,
    timeLabel: event.timeLabel,
    venue: event.venue,
    city: event.city,
    tierName: tier.name,
    qty: item.qty,
    holder: order.attendeeName,
    orderId: order.id,
    sample: false,
  };
}

export function TicketPass({ user, tickets, notify }: TicketPassProps) {
  const route = useHashRoute();
  const passId = decodeURIComponent(route.path.slice('/tickets/'.length));
  const info = resolvePass(passId, tickets);

  const [now, setNow] = useState(() => Date.now());
  useEffect(() => {
    const id = window.setInterval(() => setNow(Date.now()), 1000);
    return () => window.clearInterval(id);
  }, []);

  if (!info) {
    return (
      <DashboardShell role="customer" user={user} title="Entry pass" subtitle="Pass not found">
        <div className="ws-card">
          <div className="ws-empty">
            <ShieldCheck size={26} aria-hidden="true" />
            <h2>We could not find that pass.</h2>
            <p>It may belong to another account, or it was removed from this browser.</p>
            <button type="button" className="ws-btn ws-btn--primary" onClick={() => navigate('/dashboard')}>
              Back to my tickets
            </button>
          </div>
        </div>
      </DashboardShell>
    );
  }

  const windowIndex = Math.floor(now / WINDOW_MS);
  const secondsLeft = Math.ceil((WINDOW_MS - (now % WINDOW_MS)) / 1000);
  const progress = Math.max(4, Math.round((secondsLeft / (WINDOW_MS / 1000)) * 100));
  const code = `${info.orderId}-${windowIndex.toString(36).toUpperCase().padStart(4, '0')}`;

  async function copyCode() {
    try {
      if (navigator.clipboard?.writeText) {
        await navigator.clipboard.writeText(code);
        notify('Pass code copied.');
        return;
      }
    } catch {
      // Clipboard can be blocked by browser settings; fall through to the hint.
    }
    notify('Select the code and copy it manually.');
  }

  return (
    <DashboardShell
      role="customer"
      user={user}
      title="Entry pass"
      subtitle={info.sample ? 'Sample pass preview' : `${info.title} · ${info.tierName}`}
      actions={
        <a href="#/dashboard" className="ws-btn">
          <ArrowLeft size={15} aria-hidden="true" />
          My tickets
        </a>
      }
    >
      {info.sample && (
        <p className="ws-note ws-note--warn">
          <ShieldCheck size={16} aria-hidden="true" />
          This is a sample pass so you can see how the live code rotates. Book an event to get a real
          demo pass linked to your order.
        </p>
      )}

      <div className="pass-card-rotating">
        <div className="pass-card-photo">
          <img src={info.image} alt={info.imageAlt} />
          <div className="pass-card-photo-copy">
            <span className="pill pill--glass">Entry pass · {info.sample ? 'Sample' : info.orderId}</span>
            <h2>{info.title}</h2>
            <p>
              {info.tierName} × {info.qty} · {info.venue}, {info.city}
            </p>
            <div className="ws-chips" style={{ marginTop: 12 }}>
              <span className="ws-chip" style={{ background: 'rgba(255,255,255,.12)', borderColor: 'rgba(255,255,255,.22)', color: '#fff' }}>
                <CalendarDays size={13} aria-hidden="true" />
                {info.dateLabel} · {info.timeLabel}
              </span>
              <span className="ws-chip" style={{ background: 'rgba(255,255,255,.12)', borderColor: 'rgba(255,255,255,.22)', color: '#fff' }}>
                <MapPin size={13} aria-hidden="true" />
                {info.city}
              </span>
            </div>
          </div>
        </div>

        <div className="pass-card-qr">
          <div className="pass-qr-frame">
            <QrArt
              seed={`${info.seedBase}:${windowIndex}`}
              label={`Demo entry code for ${info.title}`}
            />
          </div>

          <div className="pass-timer">
            <div className="pass-timer-head">
              <strong style={{ display: 'inline-flex', alignItems: 'center', gap: 6 }}>
                <RefreshCw size={14} aria-hidden="true" />
                New code in {secondsLeft}s
              </strong>
              <span>Window #{windowIndex % 1000}</span>
            </div>
            <div className="ws-progress" aria-hidden="true">
              <span style={{ width: `${progress}%`, transition: 'width 0.9s linear' }} />
            </div>
          </div>

          <span className="pass-code">
            {code}
            <button type="button" onClick={copyCode} aria-label="Copy pass code" style={{ display: 'grid', placeItems: 'center' }}>
              <Copy size={14} aria-hidden="true" />
            </button>
          </span>

          <div className="pass-meta">
            <div>
              <small>Algorithm</small>
              <strong>Ed25519*</strong>
            </div>
            <div>
              <small>Key id</small>
              <strong>demo-key-01</strong>
            </div>
            <div>
              <small>Holder</small>
              <strong>{info.holder.split(' ')[0]}</strong>
            </div>
          </div>

          <p className="gate-note" style={{ marginTop: 0 }}>
            <ShieldCheck size={14} aria-hidden="true" />
            Demo pass · not valid for entry. Live codes rotate every 30 seconds and are checked by the API.
          </p>
        </div>
      </div>
    </DashboardShell>
  );
}
