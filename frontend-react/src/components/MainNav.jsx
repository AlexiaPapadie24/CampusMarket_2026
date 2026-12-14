import { useEffect, useState } from "react";
import { NavLink, useLocation } from "react-router-dom";

// The screen tabs. On a phone they fold into a "Menu" button (hamburger) that opens them as a list.
export default function MainNav({ member, unreadMessageCount }) {
    const [open, setOpen] = useState(false);
    const { pathname } = useLocation();

    // After moving to another screen the menu closes again.
    useEffect(() => {
        setOpen(false);
    }, [pathname]);

    const badge = unreadMessageCount > 0 && (
        <span className="message-badge" aria-label={`${unreadMessageCount} unread messages`}>
            {unreadMessageCount}
        </span>
    );

    return (
        <div className="main-nav">
            <button className="menu-toggle" type="button" aria-expanded={open} aria-controls="screen-tabs"
                    onClick={() => setOpen((isOpen) => !isOpen)}>
                <span className="menu-icon" aria-hidden="true"><span /><span /><span /></span>
                {open ? "Close" : "Menu"}
                {!open && badge}
            </button>

            <nav id="screen-tabs" className={open ? "tabs open" : "tabs"} aria-label="Screens">
                <NavLink to="/board" className="tab">The board</NavLink>
                <NavLink to="/stall" className="tab">My stall</NavLink>
                {member && <NavLink to="/messages" className="tab">Messages{badge}</NavLink>}
                <NavLink to="/price-suggestion" className="tab">Price guide</NavLink>
                <NavLink to="/reservations" className="tab">My reservations</NavLink>
                <NavLink to="/flyer" className="tab">Make a flyer</NavLink>
            </nav>
        </div>
    );
}
