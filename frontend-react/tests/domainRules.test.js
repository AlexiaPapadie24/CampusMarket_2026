import test from "node:test";
import assert from "node:assert/strict";
import * as rules from "../src/domainRules.js";

const NOW = new Date("2026-11-03T12:00:00Z");
const ME = "member-1";
const OTHER = "member-2";
const at = (hours) => new Date(NOW.getTime() + hours * 3600000).toISOString();
const res = (o) => ({ id: "r1", buyerId: ME, status: "Active", expiresAt: at(48), ...o });
const listing = (o) => ({ id: "l1", sellerId: OTHER, status: "Active", ...o });
const many = (n) => Array.from({ length: n }, (_, i) => res({ id: "r" + i }));
const reserve = (l, reservations = [], memberId = ME) => rules.canReserve({ listing: l, memberId, reservations, now: NOW });

test("Given_ExpiryEqualsNow_When_CheckingActive_Then_NotActive", () => {
    assert.equal(rules.isReservationActive(res({ expiresAt: at(0) }), NOW), false);
});
test("Given_ExpiryInFuture_When_CheckingActive_Then_Active", () => {
    assert.equal(rules.isReservationActive(res({ expiresAt: at(1) }), NOW), true);
});
test("Given_ExpiryWithoutTimezone_When_ParsingDate_Then_ReadAsUtc", () => {
    assert.equal(rules.toDate("2026-11-03T12:00:00").toISOString(), "2026-11-03T12:00:00.000Z");
});
test("Given_ActivePastExpiry_When_GettingStatus_Then_Expired", () => {
    assert.equal(rules.effectiveStatus(res({ expiresAt: at(-1) }), NOW), "Expired");
});
test("Given_OneHourTwoMinutesThreeSeconds_When_Formatting_Then_ShowsHms", () => {
    const expires = new Date(NOW.getTime() + (3600 + 120 + 3) * 1000).toISOString();
    assert.equal(rules.formatTimeLeft(expires, NOW), "1h 02m 03s");
});
test("Given_ActiveListingOfAnother_When_Reserve_Then_Allowed", () => {
    assert.deepEqual(reserve(listing()), { allowed: true, reason: null });
});
test("Given_OwnListing_When_Reserve_Then_OwnListing", () => {
    assert.equal(reserve(listing({ sellerId: ME })).reason, "Reservation.OwnListing");
});
test("Given_ThreeActive_When_Reserve_Then_LimitReached", () => {
    assert.equal(reserve(listing(), many(3)).reason, "Reservation.LimitReached");
});
test("Given_TwoActiveAndOneExpired_When_Reserve_Then_Allowed", () => {
    assert.equal(reserve(listing(), many(2).concat(res({ id: "old", expiresAt: at(-1) }))).allowed, true);
});
test("Given_OtherBuyer_When_Cancel_Then_NotOwner", () => {
    assert.equal(rules.canCancel({ reservation: res({ buyerId: OTHER }), memberId: ME, now: NOW }).reason, "Reservation.NotOwner");
});
test("Given_ExpiredReservation_When_Cancel_Then_NotActive", () => {
    assert.equal(rules.canCancel({ reservation: res({ expiresAt: at(-1) }), memberId: ME, now: NOW }).reason, "Reservation.NotActive");
});
test("Given_UnknownCode_When_GettingMessage_Then_ApiMessageThenHttpThenGeneric", () => {
    assert.equal(rules.errorMessage("X.Y", "API says no", 400), "API says no");
    assert.match(rules.errorMessage("X.Y", undefined, 409), /conflicts/);
    assert.equal(rules.errorMessage(undefined, undefined, 500), "Something went wrong. Please try again.");
});
