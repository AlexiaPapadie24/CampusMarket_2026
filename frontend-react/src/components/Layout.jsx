import { useEffect, useState } from "react";
import { NavLink, Outlet } from "react-router-dom";
import { getMembers, loadCurrentMemberId, saveCurrentMemberId } from "../api.js";

// The frame of every screen: masthead, "You are" picker and the three tabs.
// The current member and the member list go to the pages through <Outlet context>.
export default function Layout() {
    const [members, setMembers] = useState([]);
    const [memberId, setMemberId] = useState(loadCurrentMemberId());

    useEffect(() => {
        getMembers()
            .then((list) => {
                setMembers(list);
                // forget a saved member that no longer exists
                if (!list.some((m) => m.id === loadCurrentMemberId())) chooseMember("");
            })
            .catch(() => setMembers([]));
    }, []);

    function chooseMember(id) {
        saveCurrentMemberId(id);
        setMemberId(id);
    }

    return (
        <>
            <header className="masthead">
                <div>
                    <h1>Campus <span>Noticeboard</span></h1>
                    <p>Textbooks, problem sets, laptops and lab gear, pinned up by students who no longer need them.</p>
                </div>

                <div className="whoami">
                    <label htmlFor="member">You are</label>
                    <select id="member" value={memberId} onChange={(e) => chooseMember(e.target.value)}>
                        <option value="">{members.length ? "Choose a member" : "No members yet"}</option>
                        {members.map((m) => <option key={m.id} value={m.id}>{m.name}</option>)}
                    </select>
                </div>

                <nav className="tabs" aria-label="Screens">
                    <NavLink to="/board" className="tab">The board</NavLink>
                    <NavLink to="/stall" className="tab">My stall</NavLink>
                    <NavLink to="/reservations" className="tab">My reservations</NavLink>
                    <NavLink to="/flyer" className="tab">Make a flyer</NavLink>
                </nav>
            </header>

            <main>
                <div className="view">
                    <Outlet context={{ memberId, members }} />
                </div>
            </main>
        </>
    );
}
