import { useEffect, useState } from "react";
import { Link, useLocation, useNavigate } from "react-router-dom";
import { useAuth } from "../auth/AuthContext.jsx";
import { confirmEmail, resendConfirmation } from "../api.js";

export default function ConfirmEmailPage() {
    const location = useLocation();
    const navigate = useNavigate();
    const { acceptSession } = useAuth();
    const query = new URLSearchParams(location.search);
    const deliveryError = location.state?.error
        || (location.state?.message === "The email could not be sent. Check the Brevo settings and try again."
            ? location.state.message
            : "");
    const [email, setEmail] = useState(location.state?.email || query.get("email") || "");
    const [token, setToken] = useState(location.state?.token || query.get("token") || "");
    const [returnTo, setReturnTo] = useState(
        location.state?.from?.pathname || location.state?.returnTo || query.get("returnTo") || ""
    );
    const [message, setMessage] = useState(
        deliveryError
            ? ""
            : location.state?.message || (query.has("token") ? "Confirm your email to activate your account." : "")
    );
    const [error, setError] = useState(deliveryError);
    const [submitting, setSubmitting] = useState(false);

    useEffect(() => {
        if (!location.search) return;
        const params = new URLSearchParams(location.search);
        const nextEmail = params.get("email") || location.state?.email || "";
        const nextToken = params.get("token") || location.state?.token || "";
        const nextReturnTo = params.get("returnTo")
            || location.state?.from?.pathname
            || location.state?.returnTo
            || "";
        const nextMessage = nextToken ? "Confirm your email to activate your account." : "";
        setEmail(nextEmail);
        setToken(nextToken);
        setReturnTo(nextReturnTo);
        setMessage(nextMessage);
        setError("");
        navigate(location.pathname, {
            replace: true,
            state: {
                email: nextEmail,
                token: nextToken,
                returnTo: nextReturnTo,
                message: nextMessage
            }
        });
    }, [location.pathname, location.search, location.state, navigate]);

    async function submit(e) {
        e.preventDefault();
        setError("");
        setSubmitting(true);
        try {
            const member = await confirmEmail({ email: email.trim(), token });
            acceptSession(member);
            navigate(getSafeReturnTo(returnTo), { replace: true });
        } catch (requestError) {
            setError(requestError.message);
        } finally {
            setSubmitting(false);
        }
    }

    async function resend() {
        setError("");
        setMessage("");
        setToken("");
        navigate(location.pathname, {
            replace: true,
            state: { email: email.trim(), returnTo }
        });
        setSubmitting(true);
        try {
            const result = await resendConfirmation({ email: email.trim(), returnTo });
            setMessage(result.message);
            navigate(location.pathname, {
                replace: true,
                state: { email: email.trim(), returnTo, message: result.message }
            });
        } catch (requestError) {
            setError(requestError.message);
        } finally {
            setSubmitting(false);
        }
    }

    return (
        <section className="auth-page">
            <form className="auth-form" onSubmit={submit}>
                <h2>Confirm your email</h2>
                <p>Open the secure confirmation link sent to your email. The link confirms your address and signs you in.</p>
                {message && <p className="form-success" role="status">{message}</p>}
                {error && <p className="form-error" role="alert">{error}</p>}

                <label className="field" htmlFor="confirm-email">Email
                    <input id="confirm-email" type="email" autoComplete="email" required
                           value={email} onChange={(e) => setEmail(e.target.value)} />
                </label>
                <div className="auth-actions">
                    <button className="btn btn-ink" type="submit" disabled={submitting || !token}>
                        {submitting ? "Confirming…" : "Confirm email"}
                    </button>
                    <button className="btn" type="button" disabled={submitting || !email} onClick={resend}>
                        Resend token
                    </button>
                </div>
                <div className="auth-links"><Link to="/login">Back to sign in</Link></div>
            </form>
        </section>
    );
}

function getSafeReturnTo(returnTo) {
    if (returnTo === "/flyer") return returnTo;
    const prefix = "/flyer/";
    return returnTo.startsWith(prefix) && /^[0-9a-f-]{36}$/i.test(returnTo.slice(prefix.length))
        ? returnTo
        : "/stall";
}
