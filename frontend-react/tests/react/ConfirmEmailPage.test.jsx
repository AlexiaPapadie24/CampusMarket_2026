import { beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter, Route, Routes } from "react-router-dom";
import { confirmEmail } from "../../src/api.js";
import ConfirmEmailPage from "../../src/pages/ConfirmEmailPage.jsx";

const { acceptSession } = vi.hoisted(() => ({ acceptSession: vi.fn() }));

vi.mock("../../src/api.js", () => ({
    confirmEmail: vi.fn(),
    resendConfirmation: vi.fn()
}));
vi.mock("../../src/auth/AuthContext.jsx", () => ({
    useAuth: () => ({ acceptSession })
}));

function renderPage() {
    const user = userEvent.setup();
    render(
        <MemoryRouter initialEntries={["/confirm-email?email=laura%40campus.edu&token=secure-token&returnTo=%2Fflyer"]}>
            <Routes>
                <Route path="/confirm-email" element={<ConfirmEmailPage />} />
                <Route path="/flyer" element={<h1>Flyer page</h1>} />
                <Route path="/stall" element={<h1>My stall</h1>} />
            </Routes>
        </MemoryRouter>
    );
    return user;
}

describe("ConfirmEmailPage", () => {
    beforeEach(() => {
        vi.clearAllMocks();
    });

    it("confirms the address, accepts the session and returns to a safe destination", async () => {
        const user = renderPage();
        const member = { id: "member-1", name: "Laura" };
        confirmEmail.mockResolvedValue(member);

        expect(screen.getByLabelText("Email")).toHaveValue("laura@campus.edu");
        await user.click(screen.getByRole("button", { name: "Confirm email" }));

        expect(confirmEmail).toHaveBeenCalledWith({ email: "laura@campus.edu", token: "secure-token" });
        expect(acceptSession).toHaveBeenCalledWith(member);
        expect(await screen.findByRole("heading", { name: "Flyer page" })).toBeInTheDocument();
    });

    it("displays an API error and leaves confirmation available for retry", async () => {
        const user = renderPage();
        confirmEmail.mockRejectedValue(new Error("The token has expired."));

        await user.click(screen.getByRole("button", { name: "Confirm email" }));

        expect(await screen.findByRole("alert")).toHaveTextContent("The token has expired.");
        expect(screen.getByRole("button", { name: "Confirm email" })).toBeEnabled();
    });
});
