import { useEffect, useMemo, useState } from "react";
import { Link, useOutletContext, useSearchParams } from "react-router-dom";
import { getListing } from "../api.js";
import ChatPanel from "../components/ChatPanel.jsx";
import { errorOf } from "../domainRules.js";

function conversationPath(conversation) {
    const params = new URLSearchParams({
        listingId: conversation.listingId,
        otherMemberId: conversation.otherMemberId
    });
    return `/messages?${params.toString()}`;
}

export default function MessagesPage() {
    const {
        messageConversations,
        refreshMessageConversations
    } = useOutletContext();
    const [searchParams] = useSearchParams();
    const listingId = searchParams.get("listingId") || "";
    const otherMemberId = searchParams.get("otherMemberId") || "";
    const [selectedListing, setSelectedListing] = useState(null);
    const [listingError, setListingError] = useState("");

    const selectedConversation = useMemo(
        () => messageConversations.find(
            conversation => conversation.listingId === listingId &&
                conversation.otherMemberId === otherMemberId
        ),
        [listingId, messageConversations, otherMemberId]
    );

    const hasSelectedConversation = Boolean(selectedConversation);
    const selectedListingTitle = selectedConversation?.listingTitle;
    const selectedSellerId = selectedConversation?.sellerId;

    useEffect(() => {
        let active = true;
        setListingError("");
        setSelectedListing(null);

        if (!listingId) return () => { active = false; };

        if (hasSelectedConversation) {
            setSelectedListing({
                id: listingId,
                title: selectedListingTitle,
                sellerId: selectedSellerId
            });
            return () => { active = false; };
        }

        getListing(listingId)
            .then(listing => {
                if (active) setSelectedListing(listing);
            })
            .catch(error => {
                if (active) setListingError(errorOf(error));
            });

        return () => { active = false; };
    }, [hasSelectedConversation, listingId, selectedListingTitle, selectedSellerId]);

    return (
        <section className="messages-page">
            <header className="messages-title">
                <h2>Messages</h2>
                <p>Your conversations about listings, all in one place.</p>
            </header>

            <div className="messages-layout">
                <aside className="conversation-list" aria-label="Conversations">
                    {messageConversations.length === 0 ? (
                        <p className="messages-empty">No conversations yet. Ask a seller about a listing to start one.</p>
                    ) : messageConversations.map(conversation => (
                        <Link
                            key={`${conversation.listingId}:${conversation.otherMemberId}`}
                            className={
                                "conversation-card" +
                                (listingId === conversation.listingId &&
                                    otherMemberId === conversation.otherMemberId ? " selected" : "")
                            }
                            to={conversationPath(conversation)}
                        >
                            <span className="conversation-card-heading">
                                <strong>{conversation.otherMemberName}</strong>
                                {conversation.unreadCount > 0 && (
                                    <span className="conversation-unread" aria-label={`${conversation.unreadCount} unread messages`}>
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
                    ))}
                </aside>

                <div className="message-thread">
                    {listingError && <p className="notice-error" role="alert">{listingError}</p>}
                    {selectedListing && otherMemberId ? (
                        <ChatPanel
                            key={`${selectedListing.id}:${otherMemberId}`}
                            listing={selectedListing}
                            conversationMemberId={otherMemberId}
                            onConversationUpdated={refreshMessageConversations}
                        />
                    ) : !listingId ? (
                        <p className="messages-empty">Choose a conversation or open a listing and ask the seller.</p>
                    ) : !otherMemberId ? (
                        <p className="messages-empty">Choose a conversation to view its messages.</p>
                    ) : (
                        <p className="loading">Opening conversation…</p>
                    )}
                </div>
            </div>
        </section>
    );
}
