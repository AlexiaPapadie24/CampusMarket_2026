import { render, screen, fireEvent, waitFor } from "@testing-library/react";
import "@testing-library/jest-dom";
import { vi, describe, it, expect, beforeEach } from "vitest";
import { MemoryRouter, Outlet, Route, Routes } from "react-router-dom";
import ChatPanel from "./ChatPanel.jsx";
import * as api from "../api.js";

vi.mock("../api.js", () => ({
    getListingMessages: vi.fn(),
    sendListingMessage: vi.fn(),
    markConversationRead: vi.fn()
}));

const listing = { id: "listing-1", sellerId: "seller-1", title: "Curs Algoritmi" };
const members = [
    { id: "seller-1", name: "Ana Seller" },
    { id: "buyer-1", name: "Ion Buyer" }
];

function renderChat(memberId = "buyer-1") {
    return render(
        <MemoryRouter initialEntries={["/board/listing-1"]}>
            <Routes>
                <Route element={<Outlet context={{ memberId, members }} />}>
                    <Route path="/board/listing-1" element={<ChatPanel listing={listing} />} />
                </Route>
            </Routes>
        </MemoryRouter>
    );
}

describe("ChatPanel", () => {
    beforeEach(() => {
        vi.clearAllMocks();
        api.getListingMessages.mockResolvedValue([]);
        api.markConversationRead.mockResolvedValue(null);
        api.sendListingMessage.mockResolvedValue({ id: "msg-1" });
    });

    it("disables send button when input is empty", async () => {
        renderChat();
        await waitFor(() => expect(api.getListingMessages).toHaveBeenCalledWith("listing-1"));
        expect(screen.getByRole("button", { name: /send/i })).toBeDisabled();
    });

    it("renders loaded messages from the conversation", async () => {
        api.getListingMessages.mockResolvedValue([
            {
                id: "m-1",
                senderId: "seller-1",
                recipientId: "buyer-1",
                body: "Mai este valabil?",
                sentAt: "2026-12-10T10:00:00Z"
            }
        ]);
        renderChat();
        expect(await screen.findByText("Mai este valabil?")).toBeInTheDocument();
    });

    it("sends a trimmed message and clears the input", async () => {
        renderChat();
        const input = await screen.findByPlaceholderText(/write a message/i);
        fireEvent.change(input, { target: { value: "  Ne vedem in Copou?  " } });
        fireEvent.click(screen.getByRole("button", { name: /send/i }));

        await waitFor(() => {
            expect(api.sendListingMessage).toHaveBeenCalledWith("listing-1", {
                recipientId: "seller-1",
                body: "Ne vedem in Copou?"
            });
        });
        expect(input.value).toBe("");
    });
});
