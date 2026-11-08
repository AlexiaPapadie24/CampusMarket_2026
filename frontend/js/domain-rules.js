/*
 * Domain rules mirrored in the UI (T8).
 *
 * The API stays the authority: these helpers only decide what to show or enable,
 * so the user does not send requests that would fail anyway. Every rule here comes
 * from the domain (Listing, Reservation, Money) and the README business rules.
 *
 * Works in the browser (window.DomainRules) and in Node (require) for the tests.
 */
(function (root, factory) {
  if (typeof module === 'object' && module.exports) {
    module.exports = factory();
  } else {
    root.DomainRules = factory();
  }
})(typeof self !== 'undefined' ? self : this, function () {
  'use strict';

  const RESERVATION_HOURS = 48;          // R6
  const MAX_ACTIVE_RESERVATIONS = 3;     // R5
  const TITLE_MIN = 3;
  const TITLE_MAX = 100;
  const AGE_MAX_MONTHS = 600;
  const MONEY_MAX = 1000000;

  // What a seller can do with a listing, by status (lifecycle of the Listing aggregate).
  const SELLER_ACTIONS = Object.freeze({
    Draft:    Object.freeze({ edit: true,  publish: true,  delete: true,  confirmSale: false }),
    Active:   Object.freeze({ edit: true,  publish: false, delete: true,  confirmSale: false }),
    Reserved: Object.freeze({ edit: false, publish: false, delete: false, confirmSale: true  }),
    Sold:     Object.freeze({ edit: false, publish: false, delete: false, confirmSale: false })
  });
  const NO_ACTIONS = Object.freeze({ edit: false, publish: false, delete: false, confirmSale: false });

  // Friendly text for the stable error codes returned by the API ({ code, message }).
  const ERROR_MESSAGES = Object.freeze({
    'Member.NotSelected': 'Select a member (Acting as) to reserve.',
    'Listing.NotFound': 'This listing does not exist.',
    'Member.NotFound': 'This member does not exist.',
    'Reservation.NotFound': 'This reservation does not exist.',
    'Listing.NotAvailable': 'This listing is not available for reservation (it is not active, or it is reserved by someone else).',
    'Listing.Sold': 'This listing has already been sold.',
    'Reservation.OwnListing': 'You cannot reserve your own listing.',
    'Reservation.LimitReached': 'You already hold ' + MAX_ACTIVE_RESERVATIONS + ' active reservations. Cancel one to reserve another listing.',
    'Reservation.NotActive': 'This reservation is no longer active.',
    'Reservation.NotOwner': 'Only the buyer who made the reservation can cancel it.',
    'Listing.ConcurrencyConflict': 'Someone else reserved this listing at the same moment. Please refresh and check its status.',
    'Listing.NotReserved': 'This listing is not reserved.',
    'Listing.NotEditable': 'A reserved or sold listing cannot be modified or deleted.'
  });

  const HTTP_FALLBACKS = Object.freeze({
    400: 'The request is not valid.',
    403: 'You are not allowed to do this.',
    404: 'Not found.',
    409: 'This action conflicts with the current state. Refresh and try again.'
  });

  function toDate(value) {
    const date = value instanceof Date ? value : new Date(value);
    return Number.isNaN(date.getTime()) ? null : date;
  }

  // An empty form field is "no value", not 0 (Number('') is 0).
  function toNumber(value) {
    if (value === null || value === undefined) return NaN;
    if (typeof value === 'string' && value.trim() === '') return NaN;
    return Number(value);
  }

  function deny(reason) {
    return { allowed: false, reason: reason };
  }

  function allow() {
    return { allowed: true, reason: null };
  }

  /** R6: a reservation is active only while Status is Active and now is before ExpiresAt. */
  function isReservationActive(reservation, now) {
    if (!reservation || reservation.status !== 'Active') return false;
    const expiresAt = toDate(reservation.expiresAt);
    return expiresAt !== null && now < expiresAt;
  }

  /** The status to show: an Active reservation past its expiry is shown as Expired. */
  function effectiveStatus(reservation, now) {
    if (reservation.status === 'Active' && !isReservationActive(reservation, now)) return 'Expired';
    return reservation.status;
  }

  function countActiveReservations(reservations, now) {
    return (reservations || []).filter(function (r) { return isReservationActive(r, now); }).length;
  }

  function timeLeft(expiresAt, now) {
    const end = toDate(expiresAt);
    const remaining = end === null ? 0 : end.getTime() - now.getTime();
    const totalMs = Math.max(0, remaining);
    const totalSeconds = Math.floor(totalMs / 1000);
    return {
      expired: remaining <= 0,
      totalMs: totalMs,
      hours: Math.floor(totalSeconds / 3600),
      minutes: Math.floor((totalSeconds % 3600) / 60),
      seconds: totalSeconds % 60
    };
  }

  function pad(number) {
    return String(number).padStart(2, '0');
  }

  function formatTimeLeft(expiresAt, now) {
    const left = timeLeft(expiresAt, now);
    if (left.expired) return 'Expired';
    return left.hours + 'h ' + pad(left.minutes) + 'm ' + pad(left.seconds) + 's';
  }

  /**
   * Can this member reserve this listing? Same order as the API:
   * R5 is checked first by the ReserveListing handler, then R4, R3 and R2 in Listing.Reserve.
   * A Reserved listing whose hold has already expired is released lazily by the server on the
   * next write request; the UI cannot see that, so it keeps the button disabled for Reserved.
   */
  function canReserve(input) {
    const listing = input.listing;
    const memberId = input.memberId;
    const now = input.now || new Date();

    if (!memberId) return deny('Member.NotSelected');
    if (!listing) return deny('Listing.NotFound');
    if (countActiveReservations(input.reservations, now) >= MAX_ACTIVE_RESERVATIONS) return deny('Reservation.LimitReached');
    if (listing.status === 'Sold') return deny('Listing.Sold');
    if (listing.sellerId === memberId) return deny('Reservation.OwnListing');
    if (listing.status !== 'Active') return deny('Listing.NotAvailable');
    return allow();
  }

  /** Only the buyer who made the reservation can cancel it, and only while it is active. */
  function canCancel(input) {
    const reservation = input.reservation;
    const now = input.now || new Date();

    if (!reservation) return deny('Reservation.NotFound');
    if (reservation.buyerId !== input.memberId) return deny('Reservation.NotOwner');
    if (!isReservationActive(reservation, now)) return deny('Reservation.NotActive');
    return allow();
  }

  function sellerActions(listing) {
    return (listing && SELLER_ACTIONS[listing.status]) || NO_ACTIONS;
  }

  /** Listing form rules: the same limits as Listing.CreateDraft and Money.Create. */
  function validateListingForm(values) {
    const errors = {};
    const title = String(values.title === undefined || values.title === null ? '' : values.title).trim();
    const askingPrice = toNumber(values.askingPrice);
    const originalPrice = toNumber(values.originalPrice);
    const ageInMonths = toNumber(values.ageInMonths);

    if (title.length < TITLE_MIN || title.length > TITLE_MAX) {
      errors.title = 'Title must be between ' + TITLE_MIN + ' and ' + TITLE_MAX + ' characters.';
    }
    if (!Number.isFinite(askingPrice) || askingPrice <= 0 || askingPrice > MONEY_MAX) {
      errors.askingPrice = 'Asking price must be greater than 0 and at most ' + MONEY_MAX + '.';
    }
    if (!Number.isFinite(originalPrice) || originalPrice < 0 || originalPrice > MONEY_MAX) {
      errors.originalPrice = 'Original price must be between 0 and ' + MONEY_MAX + '.';
    }
    if (!Number.isInteger(ageInMonths) || ageInMonths < 0 || ageInMonths > AGE_MAX_MONTHS) {
      errors.ageInMonths = 'Age must be a whole number between 0 and ' + AGE_MAX_MONTHS + ' months.';
    }

    return { valid: Object.keys(errors).length === 0, errors: errors };
  }

  /** Text to show for an API error: friendly text by code, then the API message, then by HTTP status. */
  function errorMessage(code, apiMessage, httpStatus) {
    return ERROR_MESSAGES[code] || apiMessage || HTTP_FALLBACKS[httpStatus] || 'Something went wrong. Please try again.';
  }

  return Object.freeze({
    RESERVATION_HOURS: RESERVATION_HOURS,
    MAX_ACTIVE_RESERVATIONS: MAX_ACTIVE_RESERVATIONS,
    isReservationActive: isReservationActive,
    effectiveStatus: effectiveStatus,
    countActiveReservations: countActiveReservations,
    timeLeft: timeLeft,
    formatTimeLeft: formatTimeLeft,
    canReserve: canReserve,
    canCancel: canCancel,
    sellerActions: sellerActions,
    validateListingForm: validateListingForm,
    errorMessage: errorMessage
  });
});
