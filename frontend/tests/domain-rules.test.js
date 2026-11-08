'use strict';

const test = require('node:test');
const assert = require('node:assert/strict');
const rules = require('../js/domain-rules.js');

const NOW = new Date('2026-11-03T12:00:00Z');
const MEMBER = 'member-1';
const OTHER = 'member-2';

function at(hoursFromNow) {
  return new Date(NOW.getTime() + hoursFromNow * 3600000).toISOString();
}

function reservation(overrides) {
  return Object.assign({ id: 'r1', buyerId: MEMBER, status: 'Active', expiresAt: at(48) }, overrides);
}

function listing(overrides) {
  return Object.assign({ id: 'l1', sellerId: OTHER, status: 'Active' }, overrides);
}

function activeReservations(count) {
  return Array.from({ length: count }, (_, i) => reservation({ id: 'r' + i }));
}

// ---------- R6: reservation lifetime ----------

test('Given_ActiveReservation_When_47h59mPassed_Then_IsActive', () => {
  const r = reservation({ expiresAt: at(0) });
  const justBefore = new Date(NOW.getTime() - 60000);

  assert.equal(rules.isReservationActive(r, justBefore), true);
});

test('Given_ActiveReservation_When_NowEqualsExpiresAt_Then_IsNotActive', () => {
  const r = reservation({ expiresAt: at(0) });

  assert.equal(rules.isReservationActive(r, NOW), false);
});

test('Given_ActiveReservation_When_AfterExpiry_Then_IsNotActive', () => {
  const r = reservation({ expiresAt: at(-1) });

  assert.equal(rules.isReservationActive(r, NOW), false);
});

test('Given_CancelledReservation_When_BeforeExpiry_Then_IsNotActive', () => {
  const r = reservation({ status: 'Cancelled' });

  assert.equal(rules.isReservationActive(r, NOW), false);
});

test('Given_InvalidExpiryDate_When_CheckingActive_Then_IsNotActive', () => {
  const r = reservation({ expiresAt: 'not-a-date' });

  assert.equal(rules.isReservationActive(r, NOW), false);
});

test('Given_ActiveReservationPastExpiry_When_GettingStatus_Then_ShowsExpired', () => {
  const r = reservation({ expiresAt: at(-1) });

  assert.equal(rules.effectiveStatus(r, NOW), 'Expired');
});

test('Given_CancelledReservation_When_GettingStatus_Then_KeepsStatus', () => {
  const r = reservation({ status: 'Cancelled', expiresAt: at(-1) });

  assert.equal(rules.effectiveStatus(r, NOW), 'Cancelled');
});

test('Given_MixedReservations_When_CountingActive_Then_CountsOnlyActiveOnes', () => {
  const list = [
    reservation({ id: 'a' }),
    reservation({ id: 'b', status: 'Cancelled' }),
    reservation({ id: 'c', expiresAt: at(-5) }),
    reservation({ id: 'd', status: 'Completed' })
  ];

  assert.equal(rules.countActiveReservations(list, NOW), 1);
});

test('Given_NoReservations_When_CountingActive_Then_ReturnsZero', () => {
  assert.equal(rules.countActiveReservations(undefined, NOW), 0);
});

// ---------- time left ----------

test('Given_ExpiryInOneHourTwoMinutesThreeSeconds_When_Formatting_Then_ShowsHoursMinutesSeconds', () => {
  const expiresAt = new Date(NOW.getTime() + (3600 + 120 + 3) * 1000).toISOString();

  assert.equal(rules.formatTimeLeft(expiresAt, NOW), '1h 02m 03s');
});

test('Given_PastExpiry_When_Formatting_Then_ShowsExpired', () => {
  assert.equal(rules.formatTimeLeft(at(-1), NOW), 'Expired');
});

test('Given_PastExpiry_When_ComputingTimeLeft_Then_ReturnsZeroAndExpired', () => {
  const left = rules.timeLeft(at(-1), NOW);

  assert.deepEqual(left, { expired: true, totalMs: 0, hours: 0, minutes: 0, seconds: 0 });
});

// ---------- reserving: R2, R3, R4, R5 ----------

test('Given_ActiveListingOfAnotherSeller_When_CheckingReserve_Then_IsAllowed', () => {
  const result = rules.canReserve({ listing: listing(), memberId: MEMBER, reservations: [], now: NOW });

  assert.deepEqual(result, { allowed: true, reason: null });
});

test('Given_NoMemberSelected_When_CheckingReserve_Then_DeniedWithMemberNotSelected', () => {
  const result = rules.canReserve({ listing: listing(), memberId: null, reservations: [], now: NOW });

  assert.equal(result.reason, 'Member.NotSelected');
});

test('Given_OwnListing_When_CheckingReserve_Then_DeniedWithOwnListing', () => {
  const result = rules.canReserve({ listing: listing({ sellerId: MEMBER }), memberId: MEMBER, reservations: [], now: NOW });

  assert.equal(result.reason, 'Reservation.OwnListing');
});

test('Given_SoldListing_When_CheckingReserve_Then_DeniedWithSold', () => {
  const result = rules.canReserve({ listing: listing({ status: 'Sold' }), memberId: MEMBER, reservations: [], now: NOW });

  assert.equal(result.reason, 'Listing.Sold');
});

test('Given_DraftListing_When_CheckingReserve_Then_DeniedWithNotAvailable', () => {
  const result = rules.canReserve({ listing: listing({ status: 'Draft' }), memberId: MEMBER, reservations: [], now: NOW });

  assert.equal(result.reason, 'Listing.NotAvailable');
});

test('Given_ReservedListing_When_CheckingReserve_Then_DeniedWithNotAvailable', () => {
  const result = rules.canReserve({ listing: listing({ status: 'Reserved' }), memberId: MEMBER, reservations: [], now: NOW });

  assert.equal(result.reason, 'Listing.NotAvailable');
});

test('Given_ThreeActiveReservations_When_CheckingReserve_Then_DeniedWithLimitReached', () => {
  const result = rules.canReserve({ listing: listing(), memberId: MEMBER, reservations: activeReservations(3), now: NOW });

  assert.equal(result.reason, 'Reservation.LimitReached');
});

test('Given_TwoActiveReservations_When_CheckingReserve_Then_IsAllowed', () => {
  const result = rules.canReserve({ listing: listing(), memberId: MEMBER, reservations: activeReservations(2), now: NOW });

  assert.equal(result.allowed, true);
});

test('Given_ThreeReservationsButOneExpired_When_CheckingReserve_Then_IsAllowed', () => {
  const reservations = activeReservations(2).concat(reservation({ id: 'old', expiresAt: at(-1) }));

  const result = rules.canReserve({ listing: listing(), memberId: MEMBER, reservations: reservations, now: NOW });

  assert.equal(result.allowed, true);
});

test('Given_LimitReachedAndSoldListing_When_CheckingReserve_Then_LimitComesFirstLikeTheApi', () => {
  const result = rules.canReserve({
    listing: listing({ status: 'Sold' }), memberId: MEMBER, reservations: activeReservations(3), now: NOW
  });

  assert.equal(result.reason, 'Reservation.LimitReached');
});

// ---------- cancelling ----------

test('Given_OwnActiveReservation_When_CheckingCancel_Then_IsAllowed', () => {
  const result = rules.canCancel({ reservation: reservation(), memberId: MEMBER, now: NOW });

  assert.deepEqual(result, { allowed: true, reason: null });
});

test('Given_ReservationOfAnotherBuyer_When_CheckingCancel_Then_DeniedWithNotOwner', () => {
  const result = rules.canCancel({ reservation: reservation({ buyerId: OTHER }), memberId: MEMBER, now: NOW });

  assert.equal(result.reason, 'Reservation.NotOwner');
});

test('Given_ExpiredReservation_When_CheckingCancel_Then_DeniedWithNotActive', () => {
  const result = rules.canCancel({ reservation: reservation({ expiresAt: at(-1) }), memberId: MEMBER, now: NOW });

  assert.equal(result.reason, 'Reservation.NotActive');
});

test('Given_CancelledReservation_When_CheckingCancel_Then_DeniedWithNotActive', () => {
  const result = rules.canCancel({ reservation: reservation({ status: 'Cancelled' }), memberId: MEMBER, now: NOW });

  assert.equal(result.reason, 'Reservation.NotActive');
});

// ---------- seller actions ----------

test('Given_DraftListing_When_GettingSellerActions_Then_CanEditPublishDelete', () => {
  assert.deepEqual(rules.sellerActions({ status: 'Draft' }), { edit: true, publish: true, delete: true, confirmSale: false });
});

test('Given_ActiveListing_When_GettingSellerActions_Then_CanEditDelete', () => {
  assert.deepEqual(rules.sellerActions({ status: 'Active' }), { edit: true, publish: false, delete: true, confirmSale: false });
});

test('Given_ReservedListing_When_GettingSellerActions_Then_CanOnlyConfirmSale', () => {
  assert.deepEqual(rules.sellerActions({ status: 'Reserved' }), { edit: false, publish: false, delete: false, confirmSale: true });
});

test('Given_SoldListing_When_GettingSellerActions_Then_NothingIsAllowed', () => {
  assert.deepEqual(rules.sellerActions({ status: 'Sold' }), { edit: false, publish: false, delete: false, confirmSale: false });
});

test('Given_UnknownStatus_When_GettingSellerActions_Then_NothingIsAllowed', () => {
  assert.deepEqual(rules.sellerActions({ status: 'Whatever' }), { edit: false, publish: false, delete: false, confirmSale: false });
});

// ---------- listing form ----------

const VALID_FORM = { title: 'Calculus book', askingPrice: '100', originalPrice: '200', ageInMonths: '12' };

test('Given_ValidFormValuesAsStrings_When_Validating_Then_IsValid', () => {
  assert.deepEqual(rules.validateListingForm(VALID_FORM), { valid: true, errors: {} });
});

test('Given_TitleOfTwoCharacters_When_Validating_Then_TitleError', () => {
  const result = rules.validateListingForm(Object.assign({}, VALID_FORM, { title: 'ab' }));

  assert.equal(result.valid, false);
  assert.ok(result.errors.title);
});

test('Given_TitleOfOneHundredOneCharacters_When_Validating_Then_TitleError', () => {
  const result = rules.validateListingForm(Object.assign({}, VALID_FORM, { title: 'a'.repeat(101) }));

  assert.ok(result.errors.title);
});

test('Given_TitleWithOnlySpaces_When_Validating_Then_TitleError', () => {
  const result = rules.validateListingForm(Object.assign({}, VALID_FORM, { title: '     ' }));

  assert.ok(result.errors.title);
});

test('Given_TitleOfBoundaryLengths_When_Validating_Then_IsValid', () => {
  assert.equal(rules.validateListingForm(Object.assign({}, VALID_FORM, { title: 'abc' })).valid, true);
  assert.equal(rules.validateListingForm(Object.assign({}, VALID_FORM, { title: 'a'.repeat(100) })).valid, true);
});

test('Given_ZeroAskingPrice_When_Validating_Then_AskingPriceError', () => {
  const result = rules.validateListingForm(Object.assign({}, VALID_FORM, { askingPrice: '0' }));

  assert.ok(result.errors.askingPrice);
});

test('Given_NonNumericAskingPrice_When_Validating_Then_AskingPriceError', () => {
  const result = rules.validateListingForm(Object.assign({}, VALID_FORM, { askingPrice: 'abc' }));

  assert.ok(result.errors.askingPrice);
});

test('Given_NegativeOriginalPrice_When_Validating_Then_OriginalPriceError', () => {
  const result = rules.validateListingForm(Object.assign({}, VALID_FORM, { originalPrice: '-1' }));

  assert.ok(result.errors.originalPrice);
});

test('Given_PriceAboveOneMillion_When_Validating_Then_AskingPriceError', () => {
  const result = rules.validateListingForm(Object.assign({}, VALID_FORM, { askingPrice: '1000000.01' }));

  assert.ok(result.errors.askingPrice);
});

test('Given_AgeOutOfRange_When_Validating_Then_AgeError', () => {
  assert.ok(rules.validateListingForm(Object.assign({}, VALID_FORM, { ageInMonths: '-1' })).errors.ageInMonths);
  assert.ok(rules.validateListingForm(Object.assign({}, VALID_FORM, { ageInMonths: '601' })).errors.ageInMonths);
});

test('Given_AgeBoundaries_When_Validating_Then_IsValid', () => {
  assert.equal(rules.validateListingForm(Object.assign({}, VALID_FORM, { ageInMonths: '0' })).valid, true);
  assert.equal(rules.validateListingForm(Object.assign({}, VALID_FORM, { ageInMonths: '600' })).valid, true);
});

test('Given_FractionalAge_When_Validating_Then_AgeError', () => {
  const result = rules.validateListingForm(Object.assign({}, VALID_FORM, { ageInMonths: '1.5' }));

  assert.ok(result.errors.ageInMonths);
});

test('Given_EmptyForm_When_Validating_Then_AllFieldsHaveErrors', () => {
  const result = rules.validateListingForm({ title: '', askingPrice: '', originalPrice: '', ageInMonths: '' });

  assert.deepEqual(Object.keys(result.errors).sort(), ['ageInMonths', 'askingPrice', 'originalPrice', 'title']);
});

// ---------- error messages ----------

test('Given_KnownErrorCode_When_GettingMessage_Then_ReturnsFriendlyText', () => {
  assert.match(rules.errorMessage('Reservation.LimitReached', 'api text', 400), /3 active reservations/);
});

test('Given_UnknownCodeWithApiMessage_When_GettingMessage_Then_ReturnsApiMessage', () => {
  assert.equal(rules.errorMessage('Something.New', 'API says no', 400), 'API says no');
});

test('Given_UnknownCodeWithoutMessage_When_GettingMessage_Then_FallsBackToHttpStatus', () => {
  assert.equal(rules.errorMessage('Something.New', undefined, 409), 'This action conflicts with the current state. Refresh and try again.');
});

test('Given_NothingKnown_When_GettingMessage_Then_ReturnsGenericText', () => {
  assert.equal(rules.errorMessage(undefined, undefined, 500), 'Something went wrong. Please try again.');
});

test('Given_ConcurrencyConflict_When_GettingMessage_Then_MentionsSomeoneElse', () => {
  assert.match(rules.errorMessage('Listing.ConcurrencyConflict', '', 409), /Someone else/);
});
