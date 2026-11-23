import { HashRouter, Navigate, Route, Routes } from "react-router-dom";
import Layout from "./components/Layout.jsx";
import BoardPage from "./pages/BoardPage.jsx";
import FlyerDetailsPage from "./pages/FlyerDetailsPage.jsx";
import StallPage from "./pages/StallPage.jsx";
import MyReservationsPage from "./pages/MyReservationsPage.jsx";
import MakeFlyerPage from "./pages/MakeFlyerPage.jsx";

// One route per screen. HashRouter keeps addresses like /#/board, so any static server works.
export default function App() {
    return (
        <HashRouter>
            <Routes>
                <Route element={<Layout />}>
                    <Route path="/" element={<Navigate to="/board" replace />} />
                    <Route path="/board" element={<BoardPage />} />              {/* T4: list + filters + pages */}
                    <Route path="/board/:id" element={<FlyerDetailsPage />} />   {/* T4: details */}
                    <Route path="/stall" element={<StallPage />} />              {/* T5: my listings by status */}
                    <Route path="/reservations" element={<MyReservationsPage />} />
                    <Route path="/flyer" element={<MakeFlyerPage />} />          {/* T5: new draft */}
                    <Route path="/flyer/:id" element={<MakeFlyerPage />} />      {/* T5: edit */}
                </Route>
            </Routes>
        </HashRouter>
    );
}
