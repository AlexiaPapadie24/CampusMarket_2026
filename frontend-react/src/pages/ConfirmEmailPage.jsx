import { Link } from "react-router-dom";
import { useConfirmEmailFlow } from "../hooks/useConfirmEmailFlow.js";

export default function ConfirmEmailPage() {
    const { email, token, message, error, submitting, updateEmail, submit, resend } = useConfirmEmailFlow();

    return (
        <section className="auth-page">
            <form className="auth-form" onSubmit={submit}>
                <h2>Confirm your email</h2>
                <p>Open the secure confirmation link sent to your email. The link confirms your address and signs you in.</p>
                {message && <p className="form-success" role="status">{message}</p>}
                {error && <p className="form-error" role="alert">{error}</p>}

                <label className="field" htmlFor="confirm-email">Email
                    <input id="confirm-email" type="email" autoComplete="email" required
                           value={email} onChange={(event) => updateEmail(event.target.value)} />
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
