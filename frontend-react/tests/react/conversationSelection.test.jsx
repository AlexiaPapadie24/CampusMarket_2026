import { describe, expect, it } from "vitest";
import {
    getBuyerThreadIds,
    getVisibleConversationMessages,
    selectBuyerThread
} from "../../src/chat/conversationSelection.js";

const messages = [
    { id: "1", senderId: "seller", recipientId: "buyer-1" },
    { id: "2", senderId: "buyer-1", recipientId: "seller" },
    { id: "3", senderId: "seller", recipientId: "buyer-2" },
    { id: "4", senderId: "buyer-2", recipientId: "seller" }
];

describe("conversation selection", () => {
    it("finds each buyer thread once and in message order", () => {
        expect(getBuyerThreadIds(messages, "seller")).toEqual(["buyer-1", "buyer-2"]);
    });

    it("keeps a requested buyer thread or falls back to the first available one", () => {
        expect(selectBuyerThread(messages, "seller", "buyer-2")).toBe("buyer-2");
        expect(selectBuyerThread(messages, "seller", "missing-buyer")).toBe("buyer-1");
        expect(selectBuyerThread([], "seller", "buyer-1")).toBe("");
    });

    it("filters seller messages to the selected buyer and leaves a buyer thread intact", () => {
        expect(getVisibleConversationMessages(messages, true, "buyer-2")).toEqual([
            messages[2], messages[3]
        ]);
        expect(getVisibleConversationMessages(messages, false, "")).toEqual(messages);
    });
});
