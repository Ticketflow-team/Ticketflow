import { useEffect, useRef, useState, type FormEvent } from 'react';
import { Send, X } from 'lucide-react';
import type { User } from '../types';

type ChatMessage = {
  id: number;
  from: 'assistant' | 'user';
  text: string;
};

type ChatWidgetProps = {
  user: User;
};

const SUGGESTIONS = [
  'Where is my next event?',
  'How do I transfer a ticket?',
  'What does the entry pass show?',
  'How do refunds work?',
];

/** Read-only preview assistant. Replace with POST /api/assistant/ask when the API is connected. */
function previewReply(question: string): string {
  const text = question.toLowerCase();
  if (text.includes('next event') || text.includes('next ticket')) {
    return 'Open My tickets in your portal. The next event card shows the date, venue and a live countdown. Tap Open QR pass to see your rotating entry code.';
  }
  if (text.includes('transfer')) {
    return 'Open the pass from My tickets and choose Transfer. Each pass has its own entry code, so a transfer sends the pass and invalidates your old code.';
  }
  if (text.includes('pass') || text.includes('qr') || text.includes('entry')) {
    return 'Your entry pass refreshes its code every 30 seconds. A screenshot stops working, so always open the live pass at the gate.';
  }
  if (text.includes('refund') || text.includes('cancel')) {
    return 'You can request a refund up to 48 hours before the event starts, unless the ticket is marked final sale at checkout. Admin-approved refunds appear in your orders list.';
  }
  if (text.includes('saved') || text.includes('save')) {
    return 'Tap the heart on any event card to save it. Saved events live under Saved events in your portal, and you only see your own list.';
  }
  if (text.includes('support') || text.includes('help') || text.includes('contact')) {
    return 'For account or order help, reply to your order e-mail or use the contact link in the footer. This preview assistant cannot change bookings or prices.';
  }
  return 'I can help with tickets, entry passes, saved events, transfers and refunds. This is a read-only preview assistant, so I cannot change orders or prices.';
}

export function ChatWidget({ user }: ChatWidgetProps) {
  const [open, setOpen] = useState(false);
  const [input, setInput] = useState('');
  const [messages, setMessages] = useState<ChatMessage[]>([
    {
      id: 1,
      from: 'assistant',
      text: `Hi ${user.name.split(' ')[0]}, I am the Guardian assistant. Ask me about your tickets, passes or refunds.`,
    },
  ]);
  const bodyRef = useRef<HTMLDivElement>(null);
  const nextId = useRef(2);

  useEffect(() => {
    if (bodyRef.current) bodyRef.current.scrollTop = bodyRef.current.scrollHeight;
  }, [messages, open]);

  useEffect(() => {
    if (!open) return;
    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') setOpen(false);
    };
    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, [open]);

  function ask(question: string) {
    const trimmed = question.trim();
    if (!trimmed) return;
    setMessages((current) => [
      ...current,
      { id: nextId.current++, from: 'user', text: trimmed },
      { id: nextId.current++, from: 'assistant', text: previewReply(trimmed) },
    ]);
    setInput('');
  }

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    ask(input);
  }

  return (
    <>
      {open && (
        <section className="chat-panel" role="dialog" aria-label="Guardian assistant">
          <header className="chat-head">
            <span className="chat-head-icon">
              <img src="/logo-ticket.png" alt="" aria-hidden="true" width={20} height={20} style={{ objectFit: 'contain' }} />
            </span>
            <div>
              <strong>Guardian assistant</strong>
              <small>Preview · read-only</small>
            </div>
            <button type="button" onClick={() => setOpen(false)} aria-label="Close assistant">
              <X size={18} aria-hidden="true" />
            </button>
          </header>

          <div className="chat-body" ref={bodyRef}>
            {messages.map((message) => (
              <p key={message.id} className={`chat-msg chat-msg--${message.from}`}>
                {message.text}
              </p>
            ))}
            {messages.length === 1 && (
              <div className="chat-suggest">
                {SUGGESTIONS.map((item) => (
                  <button key={item} type="button" onClick={() => ask(item)}>
                    {item}
                  </button>
                ))}
              </div>
            )}
          </div>

          <form className="chat-form" onSubmit={handleSubmit}>
            <label className="sr-only" htmlFor="chat-input">
              Ask the assistant
            </label>
            <input
              id="chat-input"
              type="text"
              value={input}
              onChange={(event) => setInput(event.target.value)}
              placeholder="Ask about your tickets…"
              autoComplete="off"
            />
            <button type="submit" aria-label="Send message" disabled={!input.trim()}>
              <Send size={16} aria-hidden="true" />
            </button>
          </form>
        </section>
      )}

      <button
        type="button"
        className={`chat-fab ${open ? 'is-open' : ''}`}
        onClick={() => setOpen((value) => !value)}
        aria-label={open ? 'Close assistant' : 'Open Guardian assistant'}
        aria-expanded={open}
      >
        {open ? (
          <X size={22} aria-hidden="true" />
        ) : (
          <img src="/logo-ticket.png" alt="" aria-hidden="true" width={26} height={26} style={{ objectFit: 'contain' }} />
        )}
      </button>
    </>
  );
}
