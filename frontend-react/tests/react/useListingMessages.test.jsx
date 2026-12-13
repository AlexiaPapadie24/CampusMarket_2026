import { act, renderHook } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { useListingMessages } from "../../src/hooks/useListingMessages.js";

const { getListingMessages } = vi.hoisted(() => ({ getListingMessages: vi.fn() }));

vi.mock("../../src/api.js", () => ({ getListingMessages }));

describe("useListingMessages", () => {
    beforeEach(() => {
        vi.useFakeTimers();
        getListingMessages.mockImplementation(async (listingId) => [{ id: `${listingId}-message` }]);
    });

    afterEach(() => {
        vi.useRealTimers();
        vi.clearAllMocks();
    });

    it("loads immediately, polls every four seconds, and switches to the new listing", async () => {
        const { result, rerender } = renderHook(
            ({ listingId }) => useListingMessages(listingId, "member-1"),
            { initialProps: { listingId: "listing-1" } }
        );

        await act(async () => {
            await Promise.resolve();
            await Promise.resolve();
        });
        expect(result.current.messages).toEqual([{ id: "listing-1-message" }]);
        expect(getListingMessages).toHaveBeenCalledTimes(1);

        await act(async () => {
            await vi.advanceTimersByTimeAsync(4000);
        });
        expect(getListingMessages).toHaveBeenCalledTimes(2);

        rerender({ listingId: "listing-2" });
        await act(async () => {
            await Promise.resolve();
            await Promise.resolve();
        });

        expect(getListingMessages).toHaveBeenLastCalledWith("listing-2");
        expect(result.current.messages).toEqual([{ id: "listing-2-message" }]);
    });
});
