import { useState, type FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext';
import { SHOWCASE_EVENTS } from '../data/mockData';

export function CustomerDashboardPage() {
  const { userName } = useAuth();
  const [question, setQuestion] = useState('');
  const [aiReply, setAiReply] = useState<string | null>(null);

  const askAssistant = (e: FormEvent) => {
    e.preventDefault();
    if (!question.trim()) return;
    setAiReply(
      'Your ticket pass rotates every 30 seconds using Ed25519 signatures. Open "View QR Pass" on your active ticket at the venue gate.',
    );
    setQuestion('');
  };

  return (
    <div className="max-w-7xl w-full mx-auto px-gutter-md lg:px-page-margin py-8 flex flex-col gap-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h1 className="font-headline text-headline-lg-mobile md:text-headline-lg">
            Customer Dashboard &amp; My Tickets
          </h1>
          <p className="text-body-md text-light-on-surface-variant">Signed in as {userName}</p>
        </div>
        <Link
          to="/security"
          className="self-start px-4 py-2 rounded border border-light-outline-variant bg-light-surface font-label text-label-md hover:bg-light-surface-container-low"
        >
          Manage Passkeys &amp; MFA
        </Link>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-12 gap-6">
        <section className="lg:col-span-8 flex flex-col gap-4">
          <h2 className="font-title text-title-lg">Active Passes</h2>
          {SHOWCASE_EVENTS.slice(0, 2).map((ev, idx) => (
            <div
              key={ev.id}
              className="bg-light-surface rounded-md border border-light-outline-variant p-5 flex flex-col sm:flex-row sm:items-center justify-between gap-4"
            >
              <div>
                <span className="px-2 py-0.5 rounded bg-success-container text-on-success-container font-label text-label-md">
                  Valid · Ed25519 Signed
                </span>
                <h3 className="font-title text-title-md mt-2">{ev.title}</h3>
                <p className="text-body-sm text-light-on-surface-variant">
                  {ev.venue} · Ticket #TF-2026-00{idx + 1}
                </p>
              </div>
              <Link
                to={`/tickets/${ev.id}`}
                className="px-4 py-2.5 rounded bg-electric-blue text-light-on-primary font-label text-label-md hover:opacity-90 text-center"
              >
                Open QR Pass
              </Link>
            </div>
          ))}
        </section>

        {/* UC10 Read-Only AI Assistant */}
        <aside className="lg:col-span-4 bg-light-surface rounded-md border border-light-outline-variant p-5 flex flex-col gap-3">
          <div className="flex items-center gap-2 font-title text-title-md">
            <span className="material-symbols-outlined text-violet-accent" aria-hidden="true">
              smart_toy
            </span>
            <span>Guardian AI Assistant (Read-Only)</span>
          </div>
          <p className="text-body-sm text-light-on-surface-variant">
            Answers questions about your orders &amp; venue rules. PII is redacted before external LLM calls (T27).
          </p>
          <form onSubmit={askAssistant} className="flex flex-col gap-2">
            <input
              type="text"
              value={question}
              onChange={(e) => setQuestion(e.target.value)}
              placeholder="Ask about your ticket or order..."
              className="px-3 py-2 rounded border border-light-outline-variant bg-light-surface-container-lowest text-body-md"
            />
            <button
              type="submit"
              className="py-2 px-4 rounded bg-midnight-navy text-light-inverse-on-surface font-label text-label-md"
            >
              Ask Assistant
            </button>
          </form>
          {aiReply && (
            <div className="p-3 rounded bg-light-secondary-container text-light-on-secondary-container text-body-sm">
              {aiReply}
            </div>
          )}
        </aside>
      </div>
    </div>
  );
}
