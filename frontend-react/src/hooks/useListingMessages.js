import { useCallback, useEffect, useRef, useState } from "react";
import { getListingMessages } from "../api.js";
import { asList, errorOf } from "../domainRules.js";

export function useListingMessages(listingId, memberId) {
    const [messageState, setMessageState] = useState({ scope: "", messages: [] });
    const [errorState, setErrorState] = useState({ scope: "", message: "" });
    const currentScope = useRef("");
    const scope = `${memberId || ""}:${listingId || ""}`;

    const loadMessages = useCallback(async () => {
        if (!memberId || !listingId) return;

        try {
            const data = await getListingMessages(listingId);
            if (currentScope.current !== scope) return;
            setMessageState({ scope, messages: asList(data) });
            setErrorState({ scope, message: "" });
        } catch (requestError) {
            if (currentScope.current === scope) {
                setErrorState({ scope, message: errorOf(requestError) });
            }
        }
    }, [listingId, memberId, scope]);

    useEffect(() => {
        currentScope.current = scope;

        if (!memberId || !listingId) return undefined;

        void loadMessages();
        const timer = setInterval(() => void loadMessages(), 4000);

        return () => {
            clearInterval(timer);
            if (currentScope.current === scope) currentScope.current = "";
        };
    }, [listingId, loadMessages, memberId, scope]);

    return {
        messages: messageState.scope === scope ? messageState.messages : [],
        error: errorState.scope === scope ? errorState.message : "",
        loadMessages
    };
}
