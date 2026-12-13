import test from "node:test";
import assert from "node:assert/strict";
import * as api from "../src/api.js";

const API = "http://localhost:5080/api/v1";

// Replaces fetch with a fake that records every call and answers with the given status and body.
function fakeFetch(status = 200, body = {}) {
    const calls = [];
    globalThis.fetch = async (url, options) => {
        calls.push({ url, options });
        if (url === API + "/auth/csrf") {
            return { ok: true, status: 200, json: async () => ({ requestToken: "csrf-123" }) };
        }
        return { ok: status < 400, status, json: async () => body };
    };
    return calls;
}

test("getListings puts filters, search and sort in the query string", async () => {
    const calls = fakeFetch(200, { items: [], totalCount: 0 });

    await api.getListings({ category: "Laptops", minPrice: "100", search: "  think ", sort: "price", page: 2, pageSize: 12 });

    const url = new URL(calls[0].url);
    assert.equal(url.pathname, "/api/v1/listings");
    assert.equal(url.searchParams.get("category"), "Laptops");
    assert.equal(url.searchParams.get("minPrice"), "100");
    assert.equal(url.searchParams.get("maxPrice"), null);
    assert.equal(url.searchParams.get("search"), "think");
    assert.equal(url.searchParams.get("sort"), "price");
    assert.equal(url.searchParams.get("page"), "2");
    assert.equal(url.searchParams.get("pageSize"), "12");
});

test("a GET sends the session cookie but no CSRF token", async () => {
    const calls = fakeFetch(200, { items: [] });

    await api.getListings({});

    assert.equal(calls.length, 1);
    assert.equal(calls[0].options.credentials, "include");
    assert.equal(calls[0].options.headers["X-CSRF-TOKEN"], undefined);
});

test("publishListing asks for a CSRF token and sends no seller id", async () => {
    const calls = fakeFetch(200, { status: "Active" });

    await api.publishListing("listing-1");

    assert.equal(calls[0].url, API + "/auth/csrf");
    const publish = calls[1];
    assert.equal(publish.url, API + "/listings/listing-1/publish");
    assert.equal(publish.options.method, "POST");
    assert.equal(publish.options.credentials, "include");
    assert.equal(publish.options.headers["X-CSRF-TOKEN"], "csrf-123");
    assert.equal(publish.options.body, undefined);
});

test("confirmEmail sends its credentials with the session and CSRF token", async () => {
    const calls = fakeFetch(200, { id: "member-1" });
    const payload = { email: "laura@campus.edu", token: "confirmation-token" };

    await api.confirmEmail(payload);

    assert.equal(calls[0].url, API + "/auth/csrf");
    assert.equal(calls[1].url, API + "/auth/confirm-email");
    assert.equal(calls[1].options.method, "POST");
    assert.equal(calls[1].options.credentials, "include");
    assert.equal(calls[1].options.headers["X-CSRF-TOKEN"], "csrf-123");
    assert.deepEqual(JSON.parse(calls[1].options.body), payload);
});

test("resendConfirmation sends the email and return path", async () => {
    const calls = fakeFetch(200, { message: "Confirmation email sent." });
    const payload = { email: "laura@campus.edu", returnTo: "/stall" };

    await api.resendConfirmation(payload);

    assert.equal(calls[1].url, API + "/auth/resend-confirmation");
    assert.equal(calls[1].options.headers["X-CSRF-TOKEN"], "csrf-123");
    assert.deepEqual(JSON.parse(calls[1].options.body), payload);
});

test("unpublishListing posts to /unpublish", async () => {
    const calls = fakeFetch(200, { status: "Draft" });

    await api.unpublishListing("listing-1");

    assert.equal(calls[1].url, API + "/listings/listing-1/unpublish");
});

test("confirmSale sends only the sold price", async () => {
    const calls = fakeFetch(200, { status: "Sold" });

    await api.confirmSale("listing-1", 15.5);

    assert.equal(calls[1].url, API + "/listings/listing-1/confirm-sale");
    assert.deepEqual(JSON.parse(calls[1].options.body), { soldPrice: 15.5 });
});

test("an API error becomes an Error with status, code and a friendly message", async () => {
    fakeFetch(403, { code: "Listing.NotOwner", message: "Only the owner of the listing can publish it." });

    await assert.rejects(api.publishListing("listing-1"), (error) => {
        assert.equal(error.status, 403);
        assert.equal(error.code, "Listing.NotOwner");
        assert.match(error.message, /^You do not have permission/);
        assert.match(error.message, /Only the owner/);
        return true;
    });
});

test("a 204 answer returns null", async () => {
    fakeFetch(204);

    assert.equal(await api.deleteListing("listing-1"), null);
});

test("an unreachable API gives a readable error", async () => {
    globalThis.fetch = async () => { throw new TypeError("Failed to fetch"); };

    await assert.rejects(api.getListings({}), (error) => {
        assert.equal(error.code, "Network.Unreachable");
        return true;
    });
});
