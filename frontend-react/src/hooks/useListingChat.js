import { useCallback, useState } from "react";
import { sendListingMessage } from "../api.js";
import { errorOf } from "../domainRules.js";
import {
    getVisibleConversationMessages,
    selectBuyerThread
} from "../chat/conversationSelection.js";
import { useConversationReadMarker } from "./useConversationReadMarker.js";
import { useListingMessages } from "./useListingMessages.js";

export function useListingChat({ listing, memberId, conversationMemberId, onConversationUpdated }) {
    const [busy, setBusy] = useState(false);
    const [sendError, setSendError] = useState("");
    const { messages, error: loadError, loadMessages } = useListingMessages(listing.id, memberId);

    const isSeller = Boolean(memberId && memberId === listing.sellerId);
    const selectedBuyerId = isSeller
        ? selectBuyerThread(messages, memberId, conversationMemberId)
        : conversationMemberId;
    const conversationPeerId = isSeller ? selectedBuyerId : listing.sellerId;
    const visibleMessages = getVisibleConversationMessages(messages, isSeller, selectedBuyerId);

    const { error: readError } = useConversationReadMarker({
        listingId: listing.id,
        conversationPeerId,
        memberId,
        messages: visibleMessages,
        onConversationUpdated
    });

    const sendMessage = useCallback(async (text) => {
        const body = text.trim();
        if (!body || !memberId || (isSeller && !selectedBuyerId)) return false;

        setBusy(true);
        setSendError("");
        try {
            await sendListingMessage(listing.id, {
                recipientId: isSeller ? selectedBuyerId : listing.sellerId,
                body
            });
            await loadMessages();
            await onConversationUpdated?.();
            return true;
        } catch (requestError) {
            setSendError(errorOf(requestError));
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
        error: sendError || readError || loadError,
        sendMessage
    };
}
