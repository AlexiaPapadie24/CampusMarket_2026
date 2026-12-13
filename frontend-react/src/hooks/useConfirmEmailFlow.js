import { useCallback, useEffect, useState } from "react";
import { useLocation, useNavigate } from "react-router-dom";
import { useAuth } from "../auth/AuthContext.jsx";
import { getConfirmationRouteState, getSafeReturnTo } from "../auth/confirmation.js";
import { confirmEmail, resendConfirmation } from "../api.js";

export function useConfirmEmailFlow() {
    const location = useLocation();
    const navigate = useNavigate();
    const { acceptSession } = useAuth();
    const [form, setForm] = useState(() => getConfirmationRouteState(location.search, location.state));
    const [submitting, setSubmitting] = useState(false);

    useEffect(() => {
        if (!location.search) return;

        const nextForm = getConfirmationRouteState(location.search, location.state);
        setForm(nextForm);
        navigate(location.pathname, { replace: true, state: nextForm });
    }, [location.pathname, location.search, location.state, navigate]);

    const updateEmail = useCallback((email) => {
        setForm((current) => ({ ...current, email }));
    }, []);

    const submit = useCallback(async (event) => {
        event.preventDefault();
        setForm((current) => ({ ...current, error: "" }));
        setSubmitting(true);

        try {
            const member = await confirmEmail({ email: form.email.trim(), token: form.token });
            acceptSession(member);
            navigate(getSafeReturnTo(form.returnTo), { replace: true });
        } catch (requestError) {
            setForm((current) => ({ ...current, error: requestError.message }));
        } finally {
            setSubmitting(false);
        }
    }, [acceptSession, form.email, form.returnTo, form.token, navigate]);

    const resend = useCallback(async () => {
        const email = form.email.trim();
        setForm((current) => ({ ...current, error: "", message: "", token: "" }));
        navigate(location.pathname, {
            replace: true,
            state: { email, returnTo: form.returnTo }
        });
        setSubmitting(true);

        try {
            const result = await resendConfirmation({ email, returnTo: form.returnTo });
            setForm((current) => ({ ...current, message: result.message }));
            navigate(location.pathname, {
                replace: true,
                state: { email, returnTo: form.returnTo, message: result.message }
            });
        } catch (requestError) {
            setForm((current) => ({ ...current, error: requestError.message }));
        } finally {
            setSubmitting(false);
        }
    }, [form.email, form.returnTo, location.pathname, navigate]);

    return { ...form, submitting, updateEmail, submit, resend };
}
