import { useEffect, useRef } from "react";

// A short message at the bottom of the screen that hides itself after 3 seconds.
// kind = "error" shows it in red. onDone is called when it should disappear.
export default function Toast({ text, kind, onDone }) {
    const onDoneRef = useRef(onDone);
    onDoneRef.current = onDone;

    useEffect(() => {
        if (!text) return;
        const timer = setTimeout(() => onDoneRef.current(), 3000);
        return () => clearTimeout(timer);
    }, [text]);

    if (!text) return null;
    return <div className={"toast" + (kind === "error" ? " error" : "")} role="status">{text}</div>;
}
