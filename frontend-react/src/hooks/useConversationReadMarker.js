import { useEffect, useRef, useState } from "react";
import { markConversationRead } from "../api.js";
import { errorOf } from "../domainRules.js";

export function useConversationReadMarker({
    listingId,
    conversationPeerId,
    memberId,
    messages,
    onConversationUpdated
}) {
    const [failure, setFailure] = useState({ scope: "", message: "" });
    const lastMarkedKey = useRef("");
    const scope = `${listingId || ""}:${conversationPeerId || ""}`;

    useEffect(() => {
        const lastIncomingMessage = [...messages]
            .reverse()
            .find((message) => message.recipientId === memberId);

        if (!listingId || !conversationPeerId || !lastIncomingMessage) return;

        const key = `${listingId}:${conversationPeerId}:${lastIncomingMessage.id}`;
        if (lastMarkedKey.current === key) return;

        lastMarkedKey.current = key;
        setFailure({ scope, message: "" });

        markConversationRead(listingId, conversationPeerId)
            .then(() => onConversationUpdated?.())
            .catch((requestError) => {
                if (lastMarkedKey.current === key) {
                    lastMarkedKey.current = "";
                    setFailure({ scope, message: errorOf(requestError) });
                }
            });
    }, [conversationPeerId, listingId, memberId, messages, onConversationUpdated, scope]);

    return { error: failure.scope === scope ? failure.message : "" };
}
