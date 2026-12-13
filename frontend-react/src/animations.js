// Small animations for the board and the stall, kept in one place so they are easy to explain.
// Every one of them is skipped when the system asks for reduced motion.
import { useEffect } from "react";

export function prefersReducedMotion() {
    return typeof window !== "undefined"
        && typeof window.matchMedia === "function"
        && window.matchMedia("(prefers-reduced-motion: reduce)").matches;
}

export const wait = (ms) => new Promise((resolve) => setTimeout(resolve, ms));

// On a phone there is no mouse to hover with, so scrolling the board sends a short "breeze"
// through the flyers: the board gets the class "breeze" for a moment (see styles.css).
export function useBreezeOnScroll(boardRef) {
    useEffect(() => {
        if (prefersReducedMotion()) return undefined;
        let timer = null;
        const onScroll = () => {
            const board = boardRef.current;
            if (!board || timer) return;
            board.classList.add("breeze");
            timer = setTimeout(() => {
                board.classList.remove("breeze");
                timer = null;
            }, 900);
        };
        window.addEventListener("scroll", onScroll, { passive: true });
        return () => {
            window.removeEventListener("scroll", onScroll);
            clearTimeout(timer);
        };
    }, [boardRef]);
}

// Bits of coloured paper that burst from the bottom corners and fall. Used for the first sale.
export function paperConfetti(colors, count = 70) {
    if (prefersReducedMotion() || typeof document === "undefined") return;
    for (let i = 0; i < count; i++) {
        const piece = document.createElement("span");
        piece.className = "confetti";
        piece.style.background = colors[i % colors.length];
        const fromLeft = i % 2 === 0;
        piece.style.left = fromLeft ? "0px" : "calc(100vw - 14px)";
        document.body.appendChild(piece);

        const dx = (fromLeft ? 1 : -1) * (120 + Math.random() * 360);
        const up = 260 + Math.random() * 320;
        const turn = (Math.random() * 720 - 360) + "deg";
        piece.animate(
            [
                { transform: "translate(0, 0) rotate(0deg)", opacity: 1 },
                { transform: `translate(${dx * 0.6}px, ${-up}px) rotate(${turn})`, opacity: 1, offset: 0.4 },
                { transform: `translate(${dx}px, 120px) rotate(${turn})`, opacity: 0 }
            ],
            { duration: 1800 + Math.random() * 900, easing: "cubic-bezier(.2,.7,.3,1)" }
        ).onfinish = () => piece.remove();
    }
}

// A paper note taped to the corner of the screen for a few seconds.
export function stickyNote(text) {
    if (typeof document === "undefined") return;
    const note = document.createElement("div");
    note.className = "sticky-note";
    note.setAttribute("role", "status");
    note.textContent = text;
    document.body.appendChild(note);
    setTimeout(() => note.remove(), 3800);
}

// SOLD stamp on a stall card: the stamp slams down, the card shakes and drops of ink fly out,
// then the card comes off the board and flies to the "Sold" column (target).
// Returns a promise, so the stall reloads only after the animation.
export async function stampAndFly(card, target) {
    if (!card || prefersReducedMotion()) return;

    const stamp = document.createElement("span");
    stamp.className = "sold-stamp";
    stamp.textContent = "SOLD";
    card.appendChild(stamp);
    await wait(300);

    card.classList.add("shake");
    for (let i = 0; i < 9; i++) {
        const drop = document.createElement("span");
        drop.className = "ink-drop";
        drop.style.left = "50%";
        drop.style.top = "50%";
        card.appendChild(drop);
        const angle = (i / 9) * Math.PI * 2;
        const distance = 40 + Math.random() * 50;
        drop.animate(
            [
                { transform: "translate(-50%, -50%) scale(1)", opacity: 1 },
                { transform: `translate(${Math.cos(angle) * distance}px, ${Math.sin(angle) * distance}px) scale(.4)`, opacity: 0 }
            ],
            { duration: 500, easing: "ease-out", fill: "forwards" }
        );
    }
    await wait(550);

    if (!target) return;
    const from = card.getBoundingClientRect();
    const to = target.getBoundingClientRect();
    const dx = to.left + to.width / 2 - (from.left + from.width / 2);
    const dy = to.top + 60 - (from.top + from.height / 2);
    await card.animate(
        [
            { transform: "translate(0, 0) rotate(0deg)" },
            { transform: `translate(${dx * 0.3}px, ${dy * 0.3 - 50}px) rotate(-12deg)`, offset: 0.35 },
            { transform: `translate(${dx}px, ${dy}px) rotate(6deg) scale(.85)`, opacity: 0.2 }
        ],
        { duration: 750, easing: "cubic-bezier(.4, 0, .2, 1)", fill: "forwards" }
    ).finished;
}
