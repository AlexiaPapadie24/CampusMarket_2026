import { beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter, Outlet, Route, Routes } from "react-router-dom";
import { useListingChat } from "../../src/hooks/useListingChat.js";
import ChatPanel from "../../src/components/ChatPanel.jsx";

const { sendMessage } = vi.hoisted(() => ({ sendMessage: vi.fn() }));

vi.mock("../../src/hooks/useListingChat.js", () => ({
    useListingChat: vi.fn()
}));

function renderPanel() {
    const user = userEvent.setup();
    render(
        <MemoryRouter initialEntries={["/"]}>
            <Routes>
                <Route element={<Outlet context={{
                    memberId: "buyer-1",
                    members: [{ id: "seller-1", name: "Seller Sam" }, { id: "buyer-1", name: "Buyer Bea" }]
                }} />}>
                    <Route path="/" element={<ChatPanel listing={{ id: "listing-1", title: "Physics textbook" }} />} />
                </Route>
            </Routes>
        </MemoryRouter>
    );
    return user;
}

describe("ChatPanel", () => {
    beforeEach(() => {
        vi.clearAllMocks();
        sendMessage.mockResolvedValue(true);
        useListingChat.mockReturnValue({
            isSeller: false,
            selectedBuyerId: "",
            conversationPeerId: "seller-1",
            visibleMessages: [],
            busy: false,
            error: "",
            sendMessage
        });
    });

    it("renders the empty conversation and sends the buyer's message", async () => {
        const user = renderPanel();

        expect(screen.getByRole("heading", { name: "Chat with Seller Sam" })).toBeInTheDocument();
        expect(screen.getByText(/Start the conversation/)).toBeInTheDocument();
        await user.type(screen.getByPlaceholderText("Write a message…"), "Is this still available?");
        await user.click(screen.getByRole("button", { name: "Send" }));

        expect(sendMessage).toHaveBeenCalledWith("Is this still available?");
        expect(screen.getByPlaceholderText("Write a message…")).toHaveValue("");
    });

    it("keeps the message when sending fails", async () => {
        sendMessage.mockResolvedValue(false);
        const user = renderPanel();

        await user.type(screen.getByRole("textbox", { name: "Message" }), "Could I collect it today?");
        await user.click(screen.getByRole("button", { name: "Send" }));

        expect(screen.getByRole("textbox", { name: "Message" })).toHaveValue("Could I collect it today?");
    });
});
