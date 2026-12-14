import { useState } from "react";
import { NavLink, Outlet, useNavigate } from "react-router-dom";
import { useAuth } from "../auth/AuthContext.jsx";
import { useMemberDirectory } from "../hooks/useMemberDirectory.js";
import { useMessageConversations } from "../hooks/useMessageConversations.js";
import MainNav from "./MainNav.jsx";

function AccountActions({ member, loading, onSignOut }) {
    if (loading) return <span>Checking session…</span>;

    return member ? (
        <>
            <span className="account-name">Signed in as <b>{member.name}</b></span>
            <button className="btn btn-small" type="button" onClick={onSignOut}>Sign out</button>
        </>
    ) : (
        <>
            <NavLink className="btn btn-small" to="/login">Sign in</NavLink>
            <NavLink className="btn btn-small btn-ink" to="/register">Join</NavLink>
        </>
    );
}

function LayoutAlerts({ authError, directoryError, messageError, signOutError }) {
    return (
        <>
            {authError && <p className="notice-error" role="alert">Authentication status could not be loaded: {authError}</p>}
            {directoryError && <p className="notice-error" role="alert">Seller names could not be loaded: {directoryError}</p>}
            {messageError && <p className="notice-error" role="alert">Messages could not be loaded: {messageError}</p>}
            {signOutError && <p className="notice-error" role="alert">{signOutError}</p>}
        </>
    );
}

export default function Layout() {
    const { member, loading, authError, signOut } = useAuth();
    const { members, error: directoryError } = useMemberDirectory();
    const {
        conversations,
        error: messageError,
        refresh: refreshMessageConversations
    } = useMessageConversations(member?.id);
    const [signOutError, setSignOutError] = useState("");
    const navigate = useNavigate();

    async function handleSignOut() {
        setSignOutError("");
        try {
            await signOut();
            navigate("/board");
        } catch (error) {
            setSignOutError(error.message);
        }
    }

    const unreadMessageCount = conversations.reduce(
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
                    <AccountActions member={member} loading={loading} onSignOut={handleSignOut} />
                </div>
                <MainNav member={member} unreadMessageCount={unreadMessageCount} />
            </header>

            <main>
                <div className="view">
                    <LayoutAlerts
                        authError={authError}
                        directoryError={directoryError}
                        messageError={messageError}
                        signOutError={signOutError}
                    />
                    <Outlet context={{
                        memberId: member?.id || "",
                        member,
                        members,
                        messageConversations: conversations,
                        refreshMessageConversations
                    }} />
                </div>
            </main>
        </>
    );
}
