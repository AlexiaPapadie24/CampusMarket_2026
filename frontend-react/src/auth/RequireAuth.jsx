import { Navigate, useLocation } from "react-router-dom";
import { useAuth } from "./AuthContext.jsx";

export default function RequireAuth({ children, message = "Sign in to create or edit a flyer." }) {
    const { member, loading } = useAuth();
    const location = useLocation();

    if (loading) {
        return <p role="status">Checking your account…</p>;
    }

    if (!member) {
        return (
            <Navigate
                to="/login"
                replace
                state={{
                    from: location,
                    message
                }}
            />
        );
    }

    return children;
}
