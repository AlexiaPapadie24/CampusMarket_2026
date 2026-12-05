import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { Link, useOutletContext } from "react-router-dom";
import { getListingMessages, sendListingMessage } from "../api.js";
import { asList, errorOf } from "../domainRules.js";

export default function ChatPanel({ listing }) {
    const { memberId, members } = useOutletContext();
    const [messages, setMessages] = useState([]);
    const [selectedBuyerId, setSelectedBuyerId] = useState("");
    const [body, setBody] = useState("");
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState("");
    const bottomRef = useRef(null);

    const isSeller = Boolean(memberId && memberId === listing.sellerId);

    const memberName = useCallback(
        (id) => (members.find((m) => m.id === id) || {}).name || "Student",
        [members]
    );

    const loadMessages = useCallback(async () => {
        if (!memberId) return;
        try {
            const data = await getListingMessages(listing.id, memberId);
            setMessages(asList(data));
            setError("");
        } catch (e) {
            setError(errorOf(e));
        }
    }, [listing.id, memberId]);

    useEffect(() => {
        setMessages([]);
        if (!memberId) return;
        void loadMessages();
        const timer = setInterval(() => {
            void loadMessages();
        }, 4000);
        return () => clearInterval(timer);
    }, [memberId, loadMessages]);

    // When the seller views the listing, group threads by buyerId
    const buyerThreads = useMemo(() => {
        if (!isSeller) return [];
        const ids = new Set();
        for (const m of messages) {
            const other = m.senderId === memberId ? m.recipientId : m.senderId;
            if (other && other !== memberId) ids.add(other);
        }
        return Array.from(ids);
    }, [isSeller, messages, memberId]);

    useEffect(() => {
        if (isSeller && buyerThreads.length > 0 && !buyerThreads.includes(selectedBuyerId)) {
            setSelectedBuyerId(buyerThreads[0]);
        }
    }, [isSeller, buyerThreads, selectedBuyerId]);

    const visibleMessages = useMemo(() => {
        if (!isSeller) return messages;
        if (!selectedBuyerId) return [];
        return messages.filter(
            (m) => m.senderId === selectedBuyerId || m.recipientId === selectedBuyerId
        );
    }, [isSeller, messages, selectedBuyerId]);

    useEffect(() => {
        bottomRef.current?.scrollIntoView({ behavior: "smooth", block: "nearest" });
    }, [visibleMessages.length]);

    async function handleSend(e) {
        e.preventDefault();
        if (!body.trim() || !memberId) return;
        setBusy(true);
        setError("");
        try {
            const payload = {
                senderId: memberId,
                recipientId: isSeller ? selectedBuyerId : listing.sellerId,
                body: body.trim()
            };
            await sendListingMessage(listing.id, payload);
            setBody("");
            await loadMessages();
        } catch (err) {
            setError(errorOf(err));
        } finally {
            setBusy(false);
        }
    }

    if (!memberId) {
        return (
            <aside className="chat-panel">
                <h3>Ask the seller</h3>
                <p><Link to="/login">Sign in</Link> to message <b>{memberName(listing.sellerId)}</b> about this item.</p>
            </aside>
        );
    }

    return (
        <aside className="chat-panel" aria-label="Conversation">
            <div className="chat-header">
                <h3>{isSeller ? "Messages from buyers" : `Chat with ${memberName(listing.sellerId)}`}</h3>
                {isSeller && buyerThreads.length > 1 && (
                    <label className="chat-thread-picker">
                        <span>Buyer:</span>
                        <select
                            value={selectedBuyerId}
                            onChange={(e) => setSelectedBuyerId(e.target.value)}
                        >
                            {buyerThreads.map((bId) => (
                                <option key={bId} value={bId}>{memberName(bId)}</option>
                            ))}
                        </select>
                    </label>
                )}
            </div>

            {isSeller && buyerThreads.length === 0 ? (
                <p className="chat-empty">No messages from buyers yet. When someone asks about your flyer, the thread will appear here.</p>
            ) : (
                <>
                    <div className="chat-messages">
                        {visibleMessages.length === 0 ? (
                            <p className="chat-empty">Start the conversation — ask about condition, pickup on campus, or availability.</p>
                        ) : (
                            visibleMessages.map((m) => {
                                const mine = m.senderId === memberId;
                                const time = new Date(m.sentAt).toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" });
                                return (
                                    <div key={m.id} className={`chat-bubble ${mine ? "mine" : "theirs"}`}>
                                        <div className="chat-meta">
                                            <strong>{mine ? "You" : memberName(m.senderId)}</strong>
                                            <span>{time}</span>
                                        </div>
                                        <p>{m.body}</p>
                                    </div>
                                );
                            })
                        )}
                        <div ref={bottomRef} />
                    </div>

                    <form className="chat-form" onSubmit={handleSend}>
                        <input
                            type="text"
                            maxLength={1000}
                            placeholder={isSeller ? `Reply to ${memberName(selectedBuyerId)}…` : "Write a message…"}
                            value={body}
                            onChange={(e) => setBody(e.target.value)}
                            disabled={busy || (isSeller && !selectedBuyerId)}
                        />
                        <button
                            className="btn btn-ink"
                            type="submit"
                            disabled={busy || !body.trim() || (isSeller && !selectedBuyerId)}
                        >
                            {busy ? "Sending…" : "Send"}
                        </button>
                    </form>
                </>
            )}

            {error && <p className="notice-error" role="alert">{error}</p>}
        </aside>
    );
}
