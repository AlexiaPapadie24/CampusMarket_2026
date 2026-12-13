import { useEffect, useRef } from "react";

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

export default function ChatMessageList({ messages, memberId, memberName }) {
    const bottomRef = useRef(null);

    useEffect(() => {
        bottomRef.current?.scrollIntoView({ behavior: "smooth", block: "nearest" });
    }, [messages.length]);

    return (
        <div className="chat-messages" aria-live="polite">
            {messages.length === 0 ? (
                <p className="chat-empty">Start the conversation — ask about condition, pickup on campus, or availability.</p>
            ) : (
                messages.map((message) => (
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
    );
}
