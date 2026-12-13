import ChatPanel from "./ChatPanel.jsx";

export default function MessageThread({
    listing,
    listingId,
    otherMemberId,
    listingError,
    onConversationUpdated
}) {
    return (
        <div className="message-thread">
            {listingError && <p className="notice-error" role="alert">{listingError}</p>}
            {listing && otherMemberId ? (
                <ChatPanel
                    key={`${listing.id}:${otherMemberId}`}
                    listing={listing}
                    conversationMemberId={otherMemberId}
                    onConversationUpdated={onConversationUpdated}
                />
            ) : !listingId ? (
                <p className="messages-empty">Choose a conversation or open a listing and ask the seller.</p>
            ) : !otherMemberId ? (
                <p className="messages-empty">Choose a conversation to view its messages.</p>
            ) : (
                <p className="loading">Opening conversation…</p>
            )}
        </div>
    );
}
