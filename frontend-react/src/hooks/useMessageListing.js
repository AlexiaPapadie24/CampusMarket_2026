import { useEffect, useState } from "react";
import { getListing } from "../api.js";
import { errorOf } from "../domainRules.js";

export function useMessageListing(listingId, conversation) {
    const [listing, setListing] = useState(null);
    const [error, setError] = useState("");

    useEffect(() => {
        let isCurrent = true;
        setListing(null);
        setError("");

        if (!listingId) return () => { isCurrent = false; };

        if (conversation) {
            setListing({
                id: listingId,
                title: conversation.listingTitle,
                sellerId: conversation.sellerId
            });
            return () => { isCurrent = false; };
        }

        getListing(listingId)
            .then(result => {
                if (isCurrent) setListing(result);
            })
            .catch(reason => {
                if (isCurrent) setError(errorOf(reason));
            });

        return () => { isCurrent = false; };
    }, [conversation, listingId]);

    return { listing, error };
}
