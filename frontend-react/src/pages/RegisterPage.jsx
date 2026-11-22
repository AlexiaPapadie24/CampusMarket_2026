import { useState } from "react";
import { Link, useLocation, useNavigate } from "react-router-dom";
import { register } from "../api.js";
import PasswordField from "../auth/PasswordField.jsx";

export default function RegisterPage() {
    const navigate = useNavigate();
    const location = useLocation();
    const [form, setForm] = useState({ name: "", email: "", password: "", confirmPassword: "" });
    const [error, setError] = useState("");
    const [submitting, setSubmitting] = useState(false);

    function change(field, value) {
        setForm((current) => ({ ...current, [field]: value }));
    }

    async function submit(e) {
        e.preventDefault();
        setError("");
        if (form.password.length < 8) {
            setError("Use a password with at least 8 characters.");
            return;
        }
        if (form.password !== form.confirmPassword) {
            setError("The passwords do not match.");
            return;
        }

        setSubmitting(true);
        try {
            const result = await register({
                name: form.name.trim(),
                email: form.email.trim(),
                password: form.password,
                returnTo: location.state?.from?.pathname
            });
            navigate("/confirm-email", {
                state: {
                    email: result.email,
                    message: "We sent a confirmation link. Open it to confirm your email and sign in.",
                    from: location.state?.from
                }
            });
        } catch (requestError) {
            if (requestError.code === "Auth.EmailDeliveryFailed") {
                navigate("/confirm-email", {
                    state: {
                        email: form.email.trim(),
                        error: requestError.message,
                        from: location.state?.from
                    }
                });
                return;
            }
            setError(requestError.message);
        } finally {
            setSubmitting(false);
        }
    }

    return (
        <section className="auth-page">
            <form className="auth-form" onSubmit={submit}>
                <h2>Join the noticeboard</h2>
                <p>Create an account and confirm your email to sign in to CampusMarket.</p>
                {error && <p className="form-error" role="alert">{error}</p>}

                <label className="field" htmlFor="register-name">Display name
                    <input id="register-name" type="text" autoComplete="name" required maxLength={100}
                           value={form.name} onChange={(e) => change("name", e.target.value)} />
                </label>
                <label className="field" htmlFor="register-email">Email
                    <input id="register-email" type="email" autoComplete="email" required maxLength={254}
                           value={form.email} onChange={(e) => change("email", e.target.value)} />
                </label>
                <PasswordField
                    id="register-password"
                    label="Password"
                    autoComplete="new-password"
                    required
                    minLength={8}
                    describedBy="password-guidance"
                    value={form.password}
                    onChange={(e) => change("password", e.target.value)}
                />
                <small id="password-guidance">At least 8 characters. A passphrase is a good choice.</small>
                <PasswordField
                    id="register-confirm"
                    label="Confirm password"
                    autoComplete="new-password"
                    required
                    minLength={8}
                    value={form.confirmPassword}
                    onChange={(e) => change("confirmPassword", e.target.value)}
                />

                <button className="btn btn-ink" type="submit" disabled={submitting}>
                    {submitting ? "Creating account…" : "Create account"}
                </button>
                <div className="auth-links">
                    <span>Already a member? <Link to="/login">Sign in</Link></span>
                </div>
            </form>
        </section>
    );
}
