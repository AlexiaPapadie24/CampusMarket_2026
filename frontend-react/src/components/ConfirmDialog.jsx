import { useEffect, useRef } from "react";

// A small "Are you sure?" window. Escape or the Cancel button closes it; focus starts on Cancel,
// so pressing Enter by mistake never deletes anything.
export default function ConfirmDialog({ title, text, confirmLabel, onConfirm, onCancel }) {
    const cancelRef = useRef(null);

    useEffect(() => {
        cancelRef.current?.focus();
        const onKey = (e) => { if (e.key === "Escape") onCancel(); };
        window.addEventListener("keydown", onKey);
        return () => window.removeEventListener("keydown", onKey);
    }, [onCancel]);

    return (
        <div className="dialog-backdrop" onClick={onCancel}>
            <div className="dialog" role="alertdialog" aria-modal="true" aria-labelledby="dialog-title"
                 aria-describedby="dialog-text" onClick={(e) => e.stopPropagation()}>
                <h3 id="dialog-title">{title}</h3>
                <p id="dialog-text">{text}</p>
                <div className="dialog-actions">
                    <button ref={cancelRef} className="btn" type="button" onClick={onCancel}>Cancel</button>
                    <button className="btn btn-danger-fill" type="button" onClick={onConfirm}>{confirmLabel}</button>
                </div>
            </div>
        </div>
    );
}
