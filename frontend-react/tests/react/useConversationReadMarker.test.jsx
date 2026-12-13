import { act, renderHook, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { useConversationReadMarker } from "../../src/hooks/useConversationReadMarker.js";

const { markConversationRead } = vi.hoisted(() => ({ markConversationRead: vi.fn() }));

vi.mock("../../src/api.js", () => ({ markConversationRead }));

describe("useConversationReadMarker", () => {
    beforeEach(() => {
        vi.clearAllMocks();
        markConversationRead.mockResolvedValue(undefined);
    });

    it("marks a new incoming message once and marks the next one when it arrives", async () => {
        const onConversationUpdated = vi.fn();
        const firstIncoming = { id: "message-1", senderId: "seller", recipientId: "buyer" };
        const { rerender } = renderHook(
            (props) => useConversationReadMarker(props),
            {
                initialProps: {
                    listingId: "listing-1",
                    conversationPeerId: "seller",
                    memberId: "buyer",
                    messages: [firstIncoming],
                    onConversationUpdated
                }
            }
        );

        await waitFor(() => expect(markConversationRead).toHaveBeenCalledTimes(1));
        expect(markConversationRead).toHaveBeenCalledWith("listing-1", "seller");
        await waitFor(() => expect(onConversationUpdated).toHaveBeenCalledTimes(1));

        rerender({
            listingId: "listing-1",
            conversationPeerId: "seller",
            memberId: "buyer",
            messages: [firstIncoming, { id: "message-2", senderId: "buyer", recipientId: "seller" }],
            onConversationUpdated
        });
        await act(async () => {});
        expect(markConversationRead).toHaveBeenCalledTimes(1);

        rerender({
            listingId: "listing-1",
            conversationPeerId: "seller",
            memberId: "buyer",
            messages: [firstIncoming, { id: "message-3", senderId: "seller", recipientId: "buyer" }],
            onConversationUpdated
        });
        await waitFor(() => expect(markConversationRead).toHaveBeenCalledTimes(2));
        await waitFor(() => expect(onConversationUpdated).toHaveBeenCalledTimes(2));
    });
});
