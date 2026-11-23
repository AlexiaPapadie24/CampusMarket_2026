import { useEffect, useState } from "react";
import { NavLink, Outlet, useNavigate } from "react-router-dom";
import { useAuth } from "../auth/AuthContext.jsx";
import { getMembers } from "../api.js";

export default function Layout() {
    const { member, loading, authError, signOut } = useAuth();
    const [members, setMembers] = useState([]);
    const [directoryError, setDirectoryError] = useState("");
    const [signOutError, setSignOutError] = useState("");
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

    async function handleSignOut() {
        setSignOutError("");
        try {
            await signOut();
            navigate("/board");
        } catch (error) {
            setSignOutError(error.message);
        }
    }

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
                    <NavLink to="/price-suggestion" className="tab">Price guide</NavLink>
                    <NavLink to="/reservations" className="tab">My reservations</NavLink>
                    <NavLink to="/flyer" className="tab">Make a flyer</NavLink>
                </nav>
            </header>

            <main>
                <div className="view">
                    {authError && <p className="notice-error" role="alert">Authentication status could not be loaded: {authError}</p>}
                    {directoryError && <p className="notice-error" role="alert">Seller names could not be loaded: {directoryError}</p>}
                    {signOutError && <p className="notice-error" role="alert">{signOutError}</p>}
                    <Outlet context={{ memberId: member?.id || "", member, members }} />
                </div>
            </main>
        </>
    );
}
