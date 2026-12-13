import { useCallback, useEffect, useState } from "react";
import { getMessageConversations } from "../api.js";

export function useMessageConversations(memberId) {
    const [conversations, setConversations] = useState([]);
    const [error, setError] = useState("");

    const refresh = useCallback(async () => {
        if (!memberId) {
            setConversations([]);
            setError("");
            return;
        }

        try {
            setConversations(await getMessageConversations());
            setError("");
        } catch (reason) {
            setError(reason.message);
        }
    }, [memberId]);

    useEffect(() => {
        if (!memberId) {
            setConversations([]);
            setError("");
            return undefined;
        }

        void refresh();
        const timer = setInterval(() => void refresh(), 4000);
        return () => clearInterval(timer);
    }, [memberId, refresh]);

    return { conversations, error, refresh };
}
