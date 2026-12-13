import { useCallback } from "react";
import { useOutletContext } from "react-router-dom";
import { useListingChat } from "../hooks/useListingChat.js";
import ChatComposer from "./ChatComposer.jsx";
import ChatMessageList from "./ChatMessageList.jsx";

export default function ChatPanel({ listing, conversationMemberId = "", onConversationUpdated }) {
    const { memberId, members } = useOutletContext();
    const chat = useListingChat({ listing, memberId, conversationMemberId, onConversationUpdated });

    const memberName = useCallback(
        (id) => (members.find((member) => member.id === id) || {}).name || "Student",
        [members]
    );

    return (
        <aside className="chat-panel" aria-label="Conversation">
            <div className="chat-header">
                <div>
                    <h3>Chat with {memberName(chat.conversationPeerId)}</h3>
                    <p className="chat-listing-title">About: {listing.title}</p>
                </div>
            </div>

            {chat.isSeller && !chat.selectedBuyerId ? (
                <p className="chat-empty">Choose a conversation from your messages.</p>
            ) : (
                <>
                    <ChatMessageList messages={chat.visibleMessages} memberId={memberId} memberName={memberName} />
                    <ChatComposer
                        isSeller={chat.isSeller}
                        selectedBuyerId={chat.selectedBuyerId}
                        memberName={memberName}
                        busy={chat.busy}
                        onSend={chat.sendMessage}
                    />
                </>
            )}

            {chat.error && <p className="notice-error" role="alert">{chat.error}</p>}
        </aside>
    );
}
