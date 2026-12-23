import { useEffect, useRef, useState, type KeyboardEvent } from 'react';
import { askAssistant } from '../api/client';
import { useAuth } from '../auth/AuthContext';

interface ChatMessage {
  id: string;
  role: 'user' | 'assistant';
  text: string;
}

const WELCOME: ChatMessage = {
  id: 'welcome',
  role: 'assistant',
  text: "Bonjour 👋 Je suis l'assistant TicketFlow. Posez-moi une question sur les billets, le paiement, la sécurité ou vos commandes.",
};

const INITIAL_SUGGESTIONS = [
  'Comment fonctionne le billet QR ?',
  'Quels événements sont à venir ?',
  'Comment payer ?',
];

export function ChatWidget() {
  const { accessToken, isAuthenticated } = useAuth();
  const [open, setOpen] = useState(false);
  const [messages, setMessages] = useState<ChatMessage[]>([WELCOME]);
  const [suggestions, setSuggestions] = useState<string[]>(INITIAL_SUGGESTIONS);
  const [input, setInput] = useState('');
  const [loading, setLoading] = useState(false);

  const inputRef = useRef<HTMLInputElement>(null);
  const scrollRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (open) {
      inputRef.current?.focus();
    }
  }, [open]);

  useEffect(() => {
    scrollRef.current?.scrollTo({ top: scrollRef.current.scrollHeight, behavior: 'smooth' });
  }, [messages, loading]);

  const send = async (text?: string) => {
    const message = (text ?? input).trim();
    if (!message || loading || !isAuthenticated) {
      return;
    }

    setInput('');
    setSuggestions([]);
    setMessages((prev) => [...prev, { id: crypto.randomUUID(), role: 'user', text: message }]);
    setLoading(true);

    try {
      const res = await askAssistant(message, accessToken);
      setMessages((prev) => [...prev, { id: crypto.randomUUID(), role: 'assistant', text: res.answer }]);
    } catch {
      setMessages((prev) => [
        ...prev,
        {
          id: crypto.randomUUID(),
          role: 'assistant',
          text: "Oups, je n'ai pas pu répondre pour le moment. Réessayez dans un instant.",
        },
      ]);
    } finally {
      setLoading(false);
    }
  };

  const onInputKeyDown = (e: KeyboardEvent<HTMLInputElement>) => {
    if (e.key === 'Enter' && !e.shiftKey) {
      e.preventDefault();
      void send();
    }
  };

  const onPanelKeyDown = (e: KeyboardEvent<HTMLDivElement>) => {
    if (e.key === 'Escape') {
      setOpen(false);
    }
  };

  return (
    <div className="fixed bottom-4 right-4 z-50 flex flex-col items-end gap-3 print:hidden">
      {open && (
        <div
          role="dialog"
          aria-label="Assistant TicketFlow"
          onKeyDown={onPanelKeyDown}
          className="w-[22rem] max-w-[calc(100vw-2rem)] h-[32rem] max-h-[calc(100vh-6rem)] flex flex-col bg-light-surface rounded-2xl border border-light-outline-variant shadow-elevated overflow-hidden animate-fade-in-up"
        >
          {/* En-tête */}
          <header className="flex items-center justify-between gap-2 px-4 py-3 bg-midnight-navy text-light-inverse-on-surface shrink-0">
            <div className="flex items-center gap-2.5 min-w-0">
              <span className="w-9 h-9 rounded-full bg-brand-gradient flex items-center justify-center shrink-0 shadow-brand" aria-hidden="true">
                <span className="material-symbols-outlined text-[20px] text-light-on-primary">smart_toy</span>
              </span>
              <div className="flex flex-col min-w-0">
                <span className="font-title text-title-md leading-tight truncate">Assistant TicketFlow</span>
                <span className="font-label text-label-sm text-dark-on-surface-variant flex items-center gap-1.5">
                  <span className="w-1.5 h-1.5 rounded-full bg-success" aria-hidden="true" />
                  En ligne
                </span>
              </div>
            </div>
            <button
              type="button"
              onClick={() => setOpen(false)}
              aria-label="Fermer l'assistant"
              className="w-8 h-8 rounded-lg flex items-center justify-center text-light-inverse-on-surface hover:bg-white/10 transition-colors"
            >
              <span className="material-symbols-outlined text-[20px]" aria-hidden="true">close</span>
            </button>
          </header>

          {/* Messages */}
          <div ref={scrollRef} className="flex-1 overflow-y-auto px-4 py-4 flex flex-col gap-3 bg-light-surface-container-lowest" aria-live="polite">
            {messages.map((m) => (
              <div
                key={m.id}
                className={m.role === 'user' ? 'self-end max-w-[85%]' : 'self-start max-w-[85%]'}
              >
                <div
                  className={
                    m.role === 'user'
                      ? 'px-3.5 py-2.5 rounded-2xl rounded-br-sm bg-electric-blue text-light-on-primary font-body text-body-sm whitespace-pre-wrap break-words'
                      : 'px-3.5 py-2.5 rounded-2xl rounded-bl-sm bg-light-secondary-container text-light-on-secondary-container font-body text-body-sm whitespace-pre-wrap break-words'
                  }
                >
                  {m.text}
                </div>
              </div>
            ))}

            {loading && (
              <div className="self-start" aria-label="L'assistant écrit…">
                <div className="px-4 py-3 rounded-2xl rounded-bl-sm bg-light-secondary-container flex items-center gap-1">
                  <span className="w-1.5 h-1.5 rounded-full bg-light-on-secondary-container/60 animate-bounce [animation-delay:-0.3s]" />
                  <span className="w-1.5 h-1.5 rounded-full bg-light-on-secondary-container/60 animate-bounce [animation-delay:-0.15s]" />
                  <span className="w-1.5 h-1.5 rounded-full bg-light-on-secondary-container/60 animate-bounce" />
                </div>
              </div>
            )}
          </div>

          {/* Invite de connexion (l'assistant exige un compte — outils scopés JWT) */}
          {!isAuthenticated && (
            <div className="px-4 pb-2 shrink-0 bg-light-surface-container-lowest">
              <p className="font-label text-label-sm text-light-on-surface-variant">
                Connectez-vous pour discuter avec l'assistant.
              </p>
            </div>
          )}

          {/* Suggestions */}
          {isAuthenticated && suggestions.length > 0 && !loading && (
            <div className="px-3 pb-2 flex flex-wrap gap-2 shrink-0 bg-light-surface-container-lowest">
              {suggestions.map((s) => (
                <button
                  key={s}
                  type="button"
                  onClick={() => void send(s)}
                  className="px-3 py-1.5 rounded-full border border-light-outline-variant bg-light-surface text-light-on-surface font-label text-label-sm hover:bg-light-secondary-container transition-colors"
                >
                  {s}
                </button>
              ))}
            </div>
          )}

          {/* Saisie */}
          <div className="p-3 border-t border-light-outline-variant bg-light-surface shrink-0 flex items-center gap-2">
            <input
              ref={inputRef}
              type="text"
              value={input}
              onChange={(e) => setInput(e.target.value)}
              onKeyDown={onInputKeyDown}
              maxLength={800}
              disabled={!isAuthenticated}
              placeholder={isAuthenticated ? 'Écrivez votre question…' : 'Connexion requise'}
              aria-label="Votre question"
              className="flex-1 px-3.5 py-2.5 rounded-xl border border-light-outline-variant bg-light-surface-container-lowest font-body text-body-sm text-light-on-surface focus:outline-none focus:ring-2 focus:ring-electric-blue focus:border-electric-blue transition-shadow disabled:opacity-60 disabled:cursor-not-allowed"
            />
            <button
              type="button"
              onClick={() => void send()}
              disabled={loading || !input.trim() || !isAuthenticated}
              aria-label="Envoyer"
              className="w-10 h-10 rounded-xl bg-electric-blue text-light-on-primary flex items-center justify-center shadow-brand hover:brightness-110 transition disabled:opacity-40 disabled:cursor-not-allowed shrink-0"
            >
              <span className="material-symbols-outlined text-[20px]" aria-hidden="true">send</span>
            </button>
          </div>
        </div>
      )}

      {/* Bouton flottant */}
      <button
        type="button"
        onClick={() => setOpen((v) => !v)}
        aria-label={open ? "Fermer l'assistant" : 'Ouvrir l’assistant TicketFlow'}
        aria-expanded={open}
        className="w-14 h-14 rounded-full bg-electric-blue text-light-on-primary flex items-center justify-center shadow-elevated hover:brightness-110 transition duration-state-change shrink-0"
      >
        <span className="material-symbols-outlined text-[26px]" aria-hidden="true">
          {open ? 'close' : 'chat'}
        </span>
      </button>
    </div>
  );
}
