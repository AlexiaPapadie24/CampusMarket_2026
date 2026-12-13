import { Link } from "react-router-dom";

function conversationPath(conversation) {
    const params = new URLSearchParams({
        listingId: conversation.listingId,
        otherMemberId: conversation.otherMemberId
    });
    return `/messages?${params.toString()}`;
}

function ConversationCard({ conversation, selected }) {
    return (
        <Link
            className={`conversation-card${selected ? " selected" : ""}`}
            to={conversationPath(conversation)}
        >
            <span className="conversation-card-heading">
                <strong>{conversation.otherMemberName}</strong>
                {conversation.unreadCount > 0 && (
                    <span
                        className="conversation-unread"
                        aria-label={`${conversation.unreadCount} unread messages`}
                    >
                        {conversation.unreadCount}
                    </span>
                )}
            </span>
            <span className="conversation-listing">{conversation.listingTitle}</span>
            <span className="conversation-preview">{conversation.lastMessage}</span>
            <time dateTime={conversation.lastMessageAt}>
                {new Date(conversation.lastMessageAt).toLocaleString()}
            </time>
        </Link>
    );
}

export default function ConversationList({ conversations, listingId, otherMemberId }) {
    return (
        <aside className="conversation-list" aria-label="Conversations">
            {conversations.length === 0 ? (
                <p className="messages-empty">
                    No conversations yet. Ask a seller about a listing to start one.
                </p>
            ) : conversations.map(conversation => (
                <ConversationCard
                    key={`${conversation.listingId}:${conversation.otherMemberId}`}
                    conversation={conversation}
                    selected={listingId === conversation.listingId &&
                        otherMemberId === conversation.otherMemberId}
                />
            ))}
        </aside>
    );
}
