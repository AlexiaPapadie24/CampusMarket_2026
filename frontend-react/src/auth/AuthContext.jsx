import { createContext, useCallback, useContext, useEffect, useMemo, useState } from "react";
import {
    getCurrentMember,
    login as loginRequest,
    logout as logoutRequest
} from "../api.js";

const AuthContext = createContext(null);

export function AuthProvider({ children }) {
    const [member, setMember] = useState(null);
    const [loading, setLoading] = useState(true);
    const [authError, setAuthError] = useState("");

    const refresh = useCallback(async () => {
        setAuthError("");
        try {
            const current = await getCurrentMember();
            setMember(current);
            return current;
        } catch (error) {
            if (error.status === 401) {
                setMember(null);
                return null;
            }
            setAuthError(error.message);
            return null;
        } finally {
            setLoading(false);
        }
    }, []);

    useEffect(() => {
        void refresh();
    }, [refresh]);

    const signIn = useCallback(async (email, password) => {
        const current = await loginRequest({ email, password });
        setAuthError("");
        setMember(current);
        return current;
    }, []);

    const acceptSession = useCallback((current) => {
        setAuthError("");
        setMember(current);
        setLoading(false);
    }, []);

    const signOut = useCallback(async () => {
        await logoutRequest();
        setAuthError("");
        setMember(null);
    }, []);

    const value = useMemo(() => ({
        member,
        loading,
        authError,
        refresh,
        signIn,
        acceptSession,
        signOut
    }), [member, loading, authError, refresh, signIn, acceptSession, signOut]);

    return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth() {
    const context = useContext(AuthContext);
    if (!context) throw new Error("useAuth must be used inside AuthProvider.");
    return context;
}
