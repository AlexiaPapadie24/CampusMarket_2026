/*
 * HTTP calls for the reservation screens (T7).
 * If the team's shared js/api.js is extended later, these calls can move there:
 * only the CONFIG block below depends on the project's conventions.
 */
(function (root) {
  'use strict';

  const CONFIG = {
    apiBase: 'http://localhost:5080/api/v1',
    memberStorageKey: 'currentMemberId',   // the same key as the Listings screens
    routes: {
      members: '/members',
      listing: function (id) { return '/listings/' + encodeURIComponent(id); },
      reserve: function (listingId) { return '/listings/' + encodeURIComponent(listingId) + '/reservations'; },
      cancel: function (reservationId) { return '/reservations/' + encodeURIComponent(reservationId) + '/cancel'; },
      memberReservations: function (memberId) { return '/members/' + encodeURIComponent(memberId) + '/reservations'; }
    }
  };

  function currentMemberId() {
    return root.localStorage.getItem(CONFIG.memberStorageKey) || root.sessionStorage.getItem(CONFIG.memberStorageKey) || null;
  }

  function setCurrentMemberId(memberId) {
    if (memberId) {
      root.localStorage.setItem(CONFIG.memberStorageKey, memberId);
    } else {
      root.localStorage.removeItem(CONFIG.memberStorageKey);
    }
  }

  /** The API may return a plain array or a page object; always give back an array. */
  function asList(data) {
    if (Array.isArray(data)) return data;
    if (data && typeof data === 'object') {
      const keys = ['items', 'reservations', 'members', 'data'];
      for (let i = 0; i < keys.length; i++) {
        if (Array.isArray(data[keys[i]])) return data[keys[i]];
      }
    }
    return [];
  }

  /** Always resolves to { ok, status, data } or { ok:false, status, error:{ code, message } }; never throws. */
  async function request(method, path, body) {
    let response;
    try {
      response = await root.fetch(CONFIG.apiBase + path, {
        method: method,
        headers: body === undefined ? undefined : { 'Content-Type': 'application/json' },
        body: body === undefined ? undefined : JSON.stringify(body)
      });
    } catch (networkError) {
      return { ok: false, status: 0, error: { code: 'Network.Unreachable', message: 'Cannot reach the API. Is it running on ' + CONFIG.apiBase + '?' } };
    }

    const text = await response.text();
    let payload = null;
    if (text) {
      try { payload = JSON.parse(text); } catch (parseError) { payload = null; }
    }

    if (response.ok) {
      return { ok: true, status: response.status, data: payload };
    }

    const source = payload || {};
    return {
      ok: false,
      status: response.status,
      error: { code: source.code || null, message: source.message || source.detail || source.title || null }
    };
  }

  root.ReservationsApi = Object.freeze({
    config: CONFIG,
    currentMemberId: currentMemberId,
    setCurrentMemberId: setCurrentMemberId,
    asList: asList,
    getMembers: function () { return request('GET', CONFIG.routes.members); },
    getListing: function (id) { return request('GET', CONFIG.routes.listing(id)); },
    getMyReservations: function (memberId) { return request('GET', CONFIG.routes.memberReservations(memberId)); },
    reserveListing: function (listingId, buyerId) { return request('POST', CONFIG.routes.reserve(listingId), { buyerId: buyerId }); },
    cancelReservation: function (reservationId, buyerId) { return request('POST', CONFIG.routes.cancel(reservationId), { buyerId: buyerId }); }
  });
})(typeof self !== 'undefined' ? self : this);
