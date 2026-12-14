import { useState } from "react";

export default function ChatComposer({ isSeller, selectedBuyerId, memberName, busy, onSend }) {
    const [body, setBody] = useState("");
    const canSend = Boolean(body.trim()) && !busy && (!isSeller || Boolean(selectedBuyerId));

    async function handleSubmit(event) {
        event.preventDefault();
        if (await onSend(body)) setBody("");
    }

    return (
        <form className="chat-form" onSubmit={handleSubmit}>
            <input
                type="text"
                maxLength={1000}
                placeholder={isSeller ? `Reply to ${memberName(selectedBuyerId)}…` : "Write a message…"}
                value={body}
                onChange={(event) => setBody(event.target.value)}
                disabled={busy || (isSeller && !selectedBuyerId)}
                aria-label="Message"
            />
            <button className="btn btn-ink" type="submit" disabled={!canSend}>
                {busy ? "Sending…" : "Send"}
            </button>
        </form>
    );
}
