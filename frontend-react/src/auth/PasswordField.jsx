import { useState } from "react";

export default function PasswordField({
    id,
    label,
    value,
    onChange,
    autoComplete,
    required = false,
    minLength,
    describedBy
}) {
    const [visible, setVisible] = useState(false);

    return (
        <div className="field">
            <label htmlFor={id}>{label}</label>
            <span className="password-input">
                <input
                    id={id}
                    type={visible ? "text" : "password"}
                    autoComplete={autoComplete}
                    required={required}
                    minLength={minLength}
                    aria-describedby={describedBy}
                    value={value}
                    onChange={onChange}
                />
                <button
                    className="password-toggle"
                    type="button"
                    aria-label={visible ? "Hide password" : "Show password"}
                    aria-pressed={visible}
                    onClick={() => setVisible((current) => !current)}
                >
                    {visible ? "Hide" : "Show"}
                </button>
            </span>
        </div>
    );
}
