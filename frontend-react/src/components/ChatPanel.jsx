import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { useOutletContext } from "react-router-dom";
import { getListingMessages, markConversationRead, sendListingMessage } from "../api.js";
import { asList, errorOf } from "../domainRules.js";

export default function ChatPanel({ listing, conversationMemberId = "", onConversationUpdated }) {
    const { memberId, members } = useOutletContext();
    const [messages, setMessages] = useState([]);
    const [selectedBuyerId, setSelectedBuyerId] = useState(conversationMemberId);
    const [body, setBody] = useState("");
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState("");
    const bottomRef = useRef(null);
    const lastMarkedMessageId = useRef("");

    const isSeller = Boolean(memberId && memberId === listing.sellerId);

    const memberName = useCallback(
        (id) => (members.find((m) => m.id === id) || {}).name || "Student",
        [members]
    );

    const loadMessages = useCallback(async () => {
        if (!memberId) return;
        try {
            const data = await getListingMessages(listing.id);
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

    const buyerThreads = useMemo(() => {
        if (!isSeller) return [];
        const ids = new Set();
        for (const m of messages) {
            const other = m.senderId === memberId ? m.recipientId : m.senderId;
            if (other && other !== memberId) ids.add(other);
        }
        return Array.from(ids);
    }, [isSeller, messages, memberId]);

    const visibleMessages = useMemo(() => {
        if (!isSeller) return messages;
        if (!selectedBuyerId) return [];
        return messages.filter(
            (m) => m.senderId === selectedBuyerId || m.recipientId === selectedBuyerId
        );
    }, [isSeller, messages, selectedBuyerId]);

    const conversationPeerId = isSeller ? selectedBuyerId : listing.sellerId;
    const lastIncomingMessageId = useMemo(
        () => [...visibleMessages].reverse().find(message => message.recipientId === memberId)?.id || "",
        [memberId, visibleMessages]
    );

    useEffect(() => {
        setSelectedBuyerId(conversationMemberId);
        lastMarkedMessageId.current = "";
    }, [conversationMemberId, listing.id]);

    useEffect(() => {
        if (!isSeller || buyerThreads.length === 0) return;

        if (conversationMemberId && buyerThreads.includes(conversationMemberId)) {
            setSelectedBuyerId(conversationMemberId);
        } else if (!buyerThreads.includes(selectedBuyerId)) {
            setSelectedBuyerId(buyerThreads[0]);
        }
    }, [buyerThreads, conversationMemberId, isSeller, selectedBuyerId]);

    useEffect(() => {
        lastMarkedMessageId.current = "";
    }, [conversationPeerId, listing.id]);

    useEffect(() => {
        if (!conversationPeerId || !lastIncomingMessageId || lastMarkedMessageId.current === lastIncomingMessageId)
            return;

        lastMarkedMessageId.current = lastIncomingMessageId;
        markConversationRead(listing.id, conversationPeerId)
            .then(() => onConversationUpdated?.())
            .catch(error => {
                lastMarkedMessageId.current = "";
                setError(errorOf(error));
            });
    }, [conversationPeerId, lastIncomingMessageId, listing.id, onConversationUpdated]);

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
                recipientId: isSeller ? selectedBuyerId : listing.sellerId,
                body: body.trim()
            };
            await sendListingMessage(listing.id, payload);
            setBody("");
            await loadMessages();
            await onConversationUpdated?.();
        } catch (err) {
            setError(errorOf(err));
        } finally {
            setBusy(false);
        }
    }

    return (
        <aside className="chat-panel" aria-label="Conversation">
            <div className="chat-header">
                <div>
                    <h3>Chat with {memberName(conversationPeerId)}</h3>
                    <p className="chat-listing-title">About: {listing.title}</p>
                </div>
            </div>

            {isSeller && !selectedBuyerId ? (
                <p className="chat-empty">Choose a conversation from your messages.</p>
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
