import { beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter, Route, Routes, useLocation } from "react-router-dom";
import { register } from "../../src/api.js";
import RegisterPage from "../../src/pages/RegisterPage.jsx";

vi.mock("../../src/api.js", () => ({ register: vi.fn() }));

function LocationView() {
    const location = useLocation();
    return <output>{location.pathname}</output>;
}

function renderPage() {
    const user = userEvent.setup();
    render(
        <MemoryRouter initialEntries={[{ pathname: "/register", state: { from: { pathname: "/board" } } }]}>
            <Routes>
                <Route path="/register" element={<RegisterPage />} />
                <Route path="/confirm-email" element={<LocationView />} />
            </Routes>
        </MemoryRouter>
    );
    return user;
}

async function fillRegistration(user, { password = "long-passphrase", confirmPassword = password } = {}) {
    await user.type(screen.getByLabelText("Display name"), "  Laura  ");
    await user.type(screen.getByLabelText("Email"), "laura@campus.edu");
    await user.type(screen.getByLabelText("Password"), password);
    await user.type(screen.getByLabelText("Confirm password"), confirmPassword);
}

describe("RegisterPage", () => {
    beforeEach(() => vi.clearAllMocks());

    it("does not submit when the password confirmation differs", async () => {
        const user = renderPage();
        await fillRegistration(user, { confirmPassword: "different-passphrase" });
        await user.click(screen.getByRole("button", { name: "Create account" }));

        expect(screen.getByRole("alert")).toHaveTextContent("The passwords do not match.");
        expect(register).not.toHaveBeenCalled();
    });

    it("trims name and email and navigates to email confirmation", async () => {
        const user = renderPage();
        register.mockResolvedValue({ email: "laura@campus.edu" });

        await fillRegistration(user);
        await user.click(screen.getByRole("button", { name: "Create account" }));

        expect(register).toHaveBeenCalledWith({
            name: "Laura",
            email: "laura@campus.edu",
            password: "long-passphrase",
            returnTo: "/board"
        });
        expect(await screen.findByText("/confirm-email")).toBeInTheDocument();
    });
});
