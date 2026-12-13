import { useOutletContext, useSearchParams } from "react-router-dom";
import ConversationList from "../components/ConversationList.jsx";
import MessageThread from "../components/MessageThread.jsx";
import { useMessageListing } from "../hooks/useMessageListing.js";

export default function MessagesPage() {
    const { messageConversations, refreshMessageConversations } = useOutletContext();
    const [searchParams] = useSearchParams();
    const listingId = searchParams.get("listingId") || "";
    const otherMemberId = searchParams.get("otherMemberId") || "";
    const selectedConversation = messageConversations.find(conversation =>
        conversation.listingId === listingId && conversation.otherMemberId === otherMemberId
    );
    const { listing, error } = useMessageListing(listingId, selectedConversation);

    return (
        <section className="messages-page">
            <header className="messages-title">
                <h2>Messages</h2>
                <p>Your conversations about listings, all in one place.</p>
            </header>

            <div className="messages-layout">
                <ConversationList
                    conversations={messageConversations}
                    listingId={listingId}
                    otherMemberId={otherMemberId}
                />
                <MessageThread
                    listing={listing}
                    listingId={listingId}
                    otherMemberId={otherMemberId}
                    listingError={error}
                    onConversationUpdated={refreshMessageConversations}
                />
            </div>
        </section>
    );
}
