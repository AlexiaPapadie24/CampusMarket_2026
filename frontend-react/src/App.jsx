import { HashRouter, Navigate, Route, Routes } from "react-router-dom";
import { AuthProvider } from "./auth/AuthContext.jsx";
import RequireAuth from "./auth/RequireAuth.jsx";
import Layout from "./components/Layout.jsx";
import BoardPage from "./pages/BoardPage.jsx";
import FlyerDetailsPage from "./pages/FlyerDetailsPage.jsx";
import StallPage from "./pages/StallPage.jsx";
import MyReservationsPage from "./pages/MyReservationsPage.jsx";
import MakeFlyerPage from "./pages/MakeFlyerPage.jsx";
import PriceSuggestionPage from "./pages/PriceSuggestionPage.jsx";
import LoginPage from "./pages/LoginPage.jsx";
import RegisterPage from "./pages/RegisterPage.jsx";
import ConfirmEmailPage from "./pages/ConfirmEmailPage.jsx";
import PasswordRecoveryPage from "./pages/PasswordRecoveryPage.jsx";
import MessagesPage from "./pages/MessagesPage.jsx";

// One route per screen. HashRouter keeps addresses like /#/board, so any static server works.
export default function App() {
    return (
        <AuthProvider>
            <HashRouter>
                <Routes>
                    <Route element={<Layout />}>
                        <Route path="/" element={<Navigate to="/board" replace />} />
                        <Route path="/board" element={<BoardPage />} />
                        <Route path="/board/:id" element={<FlyerDetailsPage />} />
                        <Route path="/login" element={<LoginPage />} />
                        <Route path="/register" element={<RegisterPage />} />
                        <Route path="/confirm-email" element={<ConfirmEmailPage />} />
                        <Route path="/recover-password" element={<PasswordRecoveryPage />} />
                        <Route path="/messages" element={<RequireAuth message="Sign in to view your messages."><MessagesPage /></RequireAuth>} />
                        <Route path="/stall" element={<RequireAuth message="Sign in to manage your stall."><StallPage /></RequireAuth>} />
                        <Route path="/price-suggestion" element={<PriceSuggestionPage />} />
                        <Route path="/reservations" element={<RequireAuth><MyReservationsPage /></RequireAuth>} />
                        <Route path="/flyer" element={<RequireAuth><MakeFlyerPage /></RequireAuth>} />
                        <Route path="/flyer/:id" element={<RequireAuth><MakeFlyerPage /></RequireAuth>} />
                    </Route>
                </Routes>
            </HashRouter>
        </AuthProvider>
    );
}
