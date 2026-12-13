import { useEffect, useState } from "react";
import { getMembers } from "../api.js";

export function useMemberDirectory() {
    const [members, setMembers] = useState([]);
    const [error, setError] = useState("");

    useEffect(() => {
        let isCurrent = true;
        getMembers()
            .then(list => {
                if (isCurrent) setMembers(list);
            })
            .catch(reason => {
                if (isCurrent) setError(reason.message);
            });

        return () => { isCurrent = false; };
    }, []);

    return { members, error };
}
