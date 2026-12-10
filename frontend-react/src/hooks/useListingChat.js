import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { getListingMessages, markConversationRead, sendListingMessage } from "../api.js";
import { asList, errorOf } from "../domainRules.js";

function extractBuyerThreads(messages, memberId) {
    const ids = new Set();
    for (const message of messages) {
        const otherId = message.senderId === memberId ? message.recipientId : message.senderId;
        if (otherId && otherId !== memberId) ids.add(otherId);
    }
    return Array.from(ids);
}

export function useListingChat({ listing, memberId, conversationMemberId, onConversationUpdated }) {
    const [messages, setMessages] = useState([]);
    const [selectedBuyerId, setSelectedBuyerId] = useState(conversationMemberId);
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState("");
    const lastMarkedMessageId = useRef("");

    const isSeller = Boolean(memberId && memberId === listing.sellerId);

    const loadMessages = useCallback(async () => {
        if (!memberId) return;
        try {
            const data = await getListingMessages(listing.id);
            setMessages(asList(data));
            setError("");
        } catch (err) {
            setError(errorOf(err));
        }
    }, [listing.id, memberId]);

    useEffect(() => {
        setMessages([]);
        if (!memberId) return;
        void loadMessages();
        const timer = setInterval(() => void loadMessages(), 4000);
        return () => clearInterval(timer);
    }, [memberId, loadMessages]);

    const buyerThreads = useMemo(
        () => (isSeller ? extractBuyerThreads(messages, memberId) : []),
        [isSeller, messages, memberId]
    );

    const visibleMessages = useMemo(() => {
        if (!isSeller) return messages;
        if (!selectedBuyerId) return [];
        return messages.filter(
            (msg) => msg.senderId === selectedBuyerId || msg.recipientId === selectedBuyerId
        );
    }, [isSeller, messages, selectedBuyerId]);

    const conversationPeerId = isSeller ? selectedBuyerId : listing.sellerId;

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

    const lastIncomingMessageId = useMemo(
        () => [...visibleMessages].reverse().find((msg) => msg.recipientId === memberId)?.id || "",
        [memberId, visibleMessages]
    );

    useEffect(() => {
        if (!conversationPeerId || !lastIncomingMessageId || lastMarkedMessageId.current === lastIncomingMessageId) {
            return;
        }
        lastMarkedMessageId.current = lastIncomingMessageId;
        markConversationRead(listing.id, conversationPeerId)
            .then(() => onConversationUpdated?.())
            .catch((err) => {
                lastMarkedMessageId.current = "";
                setError(errorOf(err));
            });
    }, [conversationPeerId, lastIncomingMessageId, listing.id, onConversationUpdated]);

    const sendMessage = useCallback(async (text) => {
        const trimmed = text.trim();
        if (!trimmed || !memberId) return false;
        setBusy(true);
        setError("");
        try {
            await sendListingMessage(listing.id, {
                recipientId: isSeller ? selectedBuyerId : listing.sellerId,
                body: trimmed
            });
            await loadMessages();
            await onConversationUpdated?.();
            return true;
        } catch (err) {
            setError(errorOf(err));
            return false;
        } finally {
            setBusy(false);
        }
    }, [isSeller, listing.id, listing.sellerId, loadMessages, memberId, onConversationUpdated, selectedBuyerId]);

    return {
        isSeller,
        selectedBuyerId,
        conversationPeerId,
        visibleMessages,
        busy,
        error,
        sendMessage
    };
}
