import { useState } from "react";
import { Link, useLocation, useNavigate } from "react-router-dom";
import { useAuth } from "../auth/AuthContext.jsx";
import PasswordField from "../auth/PasswordField.jsx";

export default function LoginPage() {
    const { signIn } = useAuth();
    const navigate = useNavigate();
    const location = useLocation();
    const [email, setEmail] = useState("");
    const [password, setPassword] = useState("");
    const [error, setError] = useState("");
    const [submitting, setSubmitting] = useState(false);

    async function submit(e) {
        e.preventDefault();
        setError("");
        setSubmitting(true);
        try {
            await signIn(email, password);
            const destination = location.state?.from;
            navigate(
                destination ? `${destination.pathname}${destination.search || ""}` : "/stall",
                { replace: true }
            );
        } catch (requestError) {
            setError(requestError.message);
        } finally {
            setSubmitting(false);
        }
    }

    return (
        <section className="auth-page">
            <form className="auth-form" onSubmit={submit}>
                <h2>Welcome back</h2>
                <p>Sign in to manage your stall and reservations.</p>
                {location.state?.message && <p className="form-success" role="status">{location.state.message}</p>}
                {error && <p className="form-error" role="alert">{error}</p>}

                <label className="field" htmlFor="login-email">Email
                    <input id="login-email" type="email" autoComplete="email" required maxLength={254}
                           value={email} onChange={(e) => setEmail(e.target.value)} />
                </label>
                <PasswordField
                    id="login-password"
                    label="Password"
                    autoComplete="current-password"
                    required
                    value={password}
                    onChange={(e) => setPassword(e.target.value)}
                />

                <button className="btn btn-ink" type="submit" disabled={submitting}>
                    {submitting ? "Signing in…" : "Sign in"}
                </button>
                <div className="auth-links">
                    <Link to="/recover-password">Forgot your password?</Link>
                    <span>New here? <Link to="/register" state={{ from: location.state?.from }}>Create an account</Link></span>
                    <span>Need to confirm your email? <Link to="/confirm-email">Enter confirmation token</Link></span>
                </div>
            </form>
        </section>
    );
}
