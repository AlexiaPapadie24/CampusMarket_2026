import { useEffect, useRef, useState } from "react";
import {
    answerPriceQuestion,
    PRICE_CHAT_GREETING,
    PRICE_CHAT_QUICK_REPLIES
} from "../priceGuideChat.js";

const PANEL_ID = "price-chat-panel";
const INPUT_ID = "price-chat-input";

// Advisory helper shown only on the price-guide screen. It is a small rule-based popup, not a
// second messaging system: answers explain the model, the fallback and the current suggestion.
export default function PriceChat({ result }) {
    const [open, setOpen] = useState(false);
    const [draft, setDraft] = useState("");
    const [messages, setMessages] = useState(() => [
        { id: 0, role: "assistant", text: PRICE_CHAT_GREETING }
    ]);
    const nextId = useRef(1);
    const messagesRef = useRef(null);
    const inputRef = useRef(null);
    const toggleRef = useRef(null);

    useEffect(() => {
        if (!open) return;
        inputRef.current?.focus();

        function handleKeyDown(event) {
            if (event.key !== "Escape") return;
            setOpen(false);
            toggleRef.current?.focus();
        }

        window.addEventListener("keydown", handleKeyDown);
        return () => window.removeEventListener("keydown", handleKeyDown);
    }, [open]);

    useEffect(() => {
        if (!open || !messagesRef.current) return;
        messagesRef.current.scrollTo({
            top: messagesRef.current.scrollHeight,
            behavior: "smooth"
        });
    }, [messages, open]);

    function ask(question) {
        const text = question.trim();
        if (!text) return;

        const answer = answerPriceQuestion(text, { result });
        const userMessage = { id: nextId.current++, role: "user", text };
        const assistantMessage = { id: nextId.current++, role: "assistant", text: answer };
        setMessages((current) => [...current, userMessage, assistantMessage]);
        setDraft("");
        inputRef.current?.focus();
    }

    function close() {
        setOpen(false);
        toggleRef.current?.focus();
    }

    return (
        <div className="price-chat">
            {open && (
                <section
                    id={PANEL_ID}
                    className="price-chat-panel"
                    role="dialog"
                    aria-label="Price guide helper"
                >
                    <header className="price-chat-header">
                        <div>
                            <p className="price-chat-kicker">Price guide</p>
                            <h3>Ask the helper</h3>
                        </div>
                        <button
                            type="button"
                            className="price-chat-close"
                            onClick={close}
                            aria-label="Close price guide helper"
                        >
                            ×
                        </button>
                    </header>

                    <div
                        className="price-chat-messages"
                        ref={messagesRef}
                        aria-live="polite"
                        aria-atomic="false"
                    >
                        {messages.map((message) => (
                            <p
                                key={message.id}
                                className={`price-chat-bubble price-chat-bubble-${message.role}`}
                            >
                                {message.text}
                            </p>
                        ))}
                    </div>

                    <div className="price-chat-quick" aria-label="Suggested questions">
                        {PRICE_CHAT_QUICK_REPLIES.map((question) => (
                            <button
                                key={question}
                                type="button"
                                onClick={() => ask(question)}
                            >
                                {question}
                            </button>
                        ))}
                    </div>

                    <form
                        className="price-chat-form"
                        onSubmit={(event) => {
                            event.preventDefault();
                            ask(draft);
                        }}
                    >
                        <label className="price-chat-sr-only" htmlFor={INPUT_ID}>Your question</label>
                        <input
                            id={INPUT_ID}
                            ref={inputRef}
                            type="text"
                            maxLength={300}
                            autoComplete="off"
                            placeholder="Ask about the price…"
                            value={draft}
                            onChange={(event) => setDraft(event.target.value)}
                        />
                        <button type="submit" disabled={!draft.trim()}>Send</button>
                    </form>
                </section>
            )}

            <button
                ref={toggleRef}
                type="button"
                className="price-chat-toggle"
                aria-expanded={open}
                aria-controls={PANEL_ID}
                aria-label={open ? "Close price guide helper" : "Open price guide helper"}
                onClick={() => setOpen((current) => !current)}
            >
                <span className="price-chat-icon" aria-hidden="true">?</span>
                Price helper
            </button>
        </div>
    );
}
