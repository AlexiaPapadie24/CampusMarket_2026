import { useEffect, useState } from "react";
import { Link, useLocation, useNavigate } from "react-router-dom";
import { requestPasswordReset, resetPassword } from "../api.js";
import PasswordField from "../auth/PasswordField.jsx";

export default function PasswordRecoveryPage() {
    const navigate = useNavigate();
    const location = useLocation();
    const query = new URLSearchParams(location.search);
    const [email, setEmail] = useState(location.state?.email || query.get("email") || "");
    const [token, setToken] = useState(location.state?.token || query.get("token") || "");
    const [newPassword, setNewPassword] = useState("");
    const [confirmPassword, setConfirmPassword] = useState("");
    const requested = Boolean(token);
    const [message, setMessage] = useState("");
    const [error, setError] = useState("");
    const [submitting, setSubmitting] = useState(false);

    useEffect(() => {
        if (!location.search) return;
        const params = new URLSearchParams(location.search);
        const nextEmail = params.get("email") || location.state?.email || "";
        const nextToken = params.get("token") || location.state?.token || "";
        setEmail(nextEmail);
        setToken(nextToken);
        navigate(location.pathname, {
            replace: true,
            state: { email: nextEmail, token: nextToken }
        });
    }, [location.pathname, location.search, location.state, navigate]);

    async function requestToken(e) {
        e.preventDefault();
        setError("");
        setSubmitting(true);
        try {
            const result = await requestPasswordReset({ email: email.trim() });
            setMessage(result.message);
        } catch (requestError) {
            setError(requestError.message);
        } finally {
            setSubmitting(false);
        }
    }

    async function submitReset(e) {
        e.preventDefault();
        setError("");
        if (newPassword.length < 8) {
            setError("Use a password with at least 8 characters.");
            return;
        }
        if (newPassword !== confirmPassword) {
            setError("The passwords do not match.");
            return;
        }

        setSubmitting(true);
        try {
            const result = await resetPassword({
                email: email.trim(),
                token: token.trim(),
                newPassword
            });
            navigate("/login", { replace: true, state: { message: result.message } });
        } catch (requestError) {
            setError(requestError.message);
        } finally {
            setSubmitting(false);
        }
    }

    return (
        <section className="auth-page">
            <form className="auth-form" onSubmit={requested ? submitReset : requestToken}>
                <h2>Reset your password</h2>
                <p>We’ll return the same message whether or not an account exists for the email.</p>
                {requested && <p>Enter a new password to finish resetting your account.</p>}
                {message && <p className="form-success" role="status">{message}</p>}
                {error && <p className="form-error" role="alert">{error}</p>}

                <label className="field" htmlFor="recovery-email">Email
                    <input id="recovery-email" type="email" autoComplete="email" required
                           value={email} onChange={(e) => setEmail(e.target.value)} />
                </label>

                {requested && (
                    <>
                        <PasswordField
                            id="new-password"
                            label="New password"
                            autoComplete="new-password"
                            required
                            minLength={8}
                            value={newPassword}
                            onChange={(e) => setNewPassword(e.target.value)}
                        />
                        <PasswordField
                            id="confirm-new-password"
                            label="Confirm new password"
                            autoComplete="new-password"
                            required
                            minLength={8}
                            value={confirmPassword}
                            onChange={(e) => setConfirmPassword(e.target.value)}
                        />
                    </>
                )}

                <button className="btn btn-ink" type="submit" disabled={submitting}>
                    {submitting ? "Please wait…" : requested ? "Set new password" : "Send reset instructions"}
                </button>
                <div className="auth-links"><Link to="/login">Back to sign in</Link></div>
            </form>
        </section>
    );
}
