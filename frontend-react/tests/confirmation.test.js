import test from "node:test";
import assert from "node:assert/strict";
import { getConfirmationRouteState, getSafeReturnTo } from "../src/auth/confirmation.js";

test("confirmation route reads email, token and return path from the link", () => {
    const state = getConfirmationRouteState("?email=laura%40campus.edu&token=secret&returnTo=%2Fflyer");

    assert.deepEqual(state, {
        email: "laura@campus.edu",
        token: "secret",
        returnTo: "/flyer",
        message: "Confirm your email to activate your account.",
        error: ""
    });
});

test("confirmation route state takes priority over query values", () => {
    const state = getConfirmationRouteState("?email=query%40campus.edu&token=query-token", {
        email: "state@campus.edu",
        token: "state-token",
        returnTo: "/flyer"
    });

    assert.equal(state.email, "state@campus.edu");
    assert.equal(state.token, "state-token");
    assert.equal(state.returnTo, "/flyer");
});

test("a delivery error hides the success message", () => {
    const state = getConfirmationRouteState("", { error: "The email could not be sent." });

    assert.equal(state.error, "The email could not be sent.");
    assert.equal(state.message, "");
});

test("return destination only accepts a flyer page or a valid flyer id", () => {
    const flyerId = "01234567-89ab-cdef-0123-456789abcdef";

    assert.equal(getSafeReturnTo("/flyer"), "/flyer");
    assert.equal(getSafeReturnTo(`/flyer/${flyerId}`), `/flyer/${flyerId}`);
    assert.equal(getSafeReturnTo("https://example.com"), "/stall");
    assert.equal(getSafeReturnTo("/flyer/not-a-guid"), "/stall");
});
