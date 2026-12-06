import { useCallback, useEffect, useState } from "react";
import { NavLink, Outlet, useNavigate } from "react-router-dom";
import { useAuth } from "../auth/AuthContext.jsx";
import { getMembers, getMessageConversations } from "../api.js";

export default function Layout() {
    const { member, loading, authError, signOut } = useAuth();
    const [members, setMembers] = useState([]);
    const [directoryError, setDirectoryError] = useState("");
    const [signOutError, setSignOutError] = useState("");
    const [messageConversations, setMessageConversations] = useState([]);
    const [messageError, setMessageError] = useState("");
    const navigate = useNavigate();

    useEffect(() => {
        let active = true;
        getMembers()
            .then((list) => {
                if (active) setMembers(list);
            })
            .catch((error) => {
                if (active) setDirectoryError(error.message);
            });
        return () => { active = false; };
    }, []);

    const refreshMessageConversations = useCallback(async () => {
        if (!member?.id) {
            setMessageConversations([]);
            setMessageError("");
            return;
        }

        try {
            setMessageConversations(await getMessageConversations());
            setMessageError("");
        } catch (error) {
            setMessageError(error.message);
        }
    }, [member?.id]);

    useEffect(() => {
        if (!member?.id) {
            setMessageConversations([]);
            setMessageError("");
            return;
        }

        void refreshMessageConversations();
        const timer = setInterval(() => void refreshMessageConversations(), 4000);
        return () => clearInterval(timer);
    }, [member?.id, refreshMessageConversations]);

    async function handleSignOut() {
        setSignOutError("");
        try {
            await signOut();
            navigate("/board");
        } catch (error) {
            setSignOutError(error.message);
        }
    }

    const unreadMessageCount = messageConversations.reduce(
        (total, conversation) => total + conversation.unreadCount,
        0
    );

    return (
        <>
            <header className="masthead">
                <div>
                    <h1>Campus <span>Noticeboard</span></h1>
                    <p>Textbooks, problem sets, laptops and lab gear, pinned up by students who no longer need them.</p>
                </div>

                <div className="account-card">
                    {loading ? <span>Checking session…</span> : member ? (
                        <>
                            <span className="account-name">Signed in as <b>{member.name}</b></span>
                            <button className="btn btn-small" type="button" onClick={handleSignOut}>Sign out</button>
                        </>
                    ) : (
                        <>
                            <NavLink className="btn btn-small" to="/login">Sign in</NavLink>
                            <NavLink className="btn btn-small btn-ink" to="/register">Join</NavLink>
                        </>
                    )}
                </div>

                <nav className="tabs" aria-label="Screens">
                    <NavLink to="/board" className="tab">The board</NavLink>
                    <NavLink to="/stall" className="tab">My stall</NavLink>
                    {member && (
                        <NavLink to="/messages" className="tab">
                            Messages
                            {unreadMessageCount > 0 && (
                                <span className="message-badge" aria-label={`${unreadMessageCount} unread messages`}>
                                    {unreadMessageCount}
                                </span>
                            )}
                        </NavLink>
                    )}
                    <NavLink to="/price-suggestion" className="tab">Price guide</NavLink>
                    <NavLink to="/reservations" className="tab">My reservations</NavLink>
                    <NavLink to="/flyer" className="tab">Make a flyer</NavLink>
                </nav>
            </header>

            <main>
                <div className="view">
                    {authError && <p className="notice-error" role="alert">Authentication status could not be loaded: {authError}</p>}
                    {directoryError && <p className="notice-error" role="alert">Seller names could not be loaded: {directoryError}</p>}
                    {messageError && <p className="notice-error" role="alert">Messages could not be loaded: {messageError}</p>}
                    {signOutError && <p className="notice-error" role="alert">{signOutError}</p>}
                    <Outlet context={{
                        memberId: member?.id || "",
                        member,
                        members,
                        messageConversations,
                        refreshMessageConversations
                    }} />
                </div>
            </main>
        </>
    );
}
