import { useCallback, useEffect, useRef, useState } from "react";
import { useOutletContext } from "react-router-dom";
import { useListingChat } from "../hooks/useListingChat.js";

function ChatBubble({ message, isMine, senderName }) {
    const time = new Date(message.sentAt).toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" });
    return (
        <div className={`chat-bubble ${isMine ? "mine" : "theirs"}`}>
            <div className="chat-meta">
                <strong>{isMine ? "You" : senderName}</strong>
                <span>{time}</span>
            </div>
            <p>{message.body}</p>
        </div>
    );
}

export default function ChatPanel({ listing, conversationMemberId = "", onConversationUpdated }) {
    const { memberId, members } = useOutletContext();
    const [body, setBody] = useState("");
    const bottomRef = useRef(null);

    const {
        isSeller,
        selectedBuyerId,
        conversationPeerId,
        visibleMessages,
        busy,
        error,
        sendMessage
    } = useListingChat({ listing, memberId, conversationMemberId, onConversationUpdated });

    const memberName = useCallback(
        (id) => (members.find((member) => member.id === id) || {}).name || "Student",
        [members]
    );

    useEffect(() => {
        bottomRef.current?.scrollIntoView({ behavior: "smooth", block: "nearest" });
    }, [visibleMessages.length]);

    async function handleSend(event) {
        event.preventDefault();
        if (await sendMessage(body)) setBody("");
    }

    const canSend = Boolean(body.trim()) && !busy && (!isSeller || Boolean(selectedBuyerId));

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
                            visibleMessages.map((message) => (
                                <ChatBubble
                                    key={message.id}
                                    message={message}
                                    isMine={message.senderId === memberId}
                                    senderName={memberName(message.senderId)}
                                />
                            ))
                        )}
                        <div ref={bottomRef} />
                    </div>

                    <form className="chat-form" onSubmit={handleSend}>
                        <input
                            type="text"
                            maxLength={1000}
                            placeholder={isSeller ? `Reply to ${memberName(selectedBuyerId)}…` : "Write a message…"}
                            value={body}
                            onChange={(event) => setBody(event.target.value)}
                            disabled={busy || (isSeller && !selectedBuyerId)}
                        />
                        <button className="btn btn-ink" type="submit" disabled={!canSend}>
                            {busy ? "Sending…" : "Send"}
                        </button>
                    </form>
                </>
            )}

            {error && <p className="notice-error" role="alert">{error}</p>}
        </aside>
    );
}
