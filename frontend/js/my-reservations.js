/*
 * "My reservations" page (T7): list, 48h countdown, cancel.
 * Data from the API is always written with textContent, never as HTML.
 */
(function () {
  'use strict';

  const rules = window.DomainRules;
  const api = window.ReservationsApi;

  const memberSelect = document.getElementById('member-select');
  const summary = document.getElementById('summary');
  const message = document.getElementById('message');
  const list = document.getElementById('reservation-list');

  let reservations = [];
  const titles = new Map();
  let renderedStatuses = new Map();
  let timer = null;

  function element(tag, className, text) {
    const node = document.createElement(tag);
    if (className) node.className = className;
    if (text !== undefined) node.textContent = text;
    return node;
  }

  function showMessage(text, isError) {
    message.textContent = text || '';
    message.className = text ? (isError ? 'res-error' : 'res-success') : '';
  }

  function formatDate(value) {
    const date = new Date(value);
    return Number.isNaN(date.getTime()) ? '' : date.toLocaleString();
  }

  async function loadMembers() {
    const result = await api.getMembers();
    const members = result.ok ? api.asList(result.data) : [];
    const selected = api.currentMemberId();

    memberSelect.replaceChildren(new Option('Select a member…', ''));
    members.forEach(function (member) {
      const label = member.name ? member.name + (member.email ? ' (' + member.email + ')' : '') : member.id;
      memberSelect.appendChild(new Option(label, member.id, false, member.id === selected));
    });

    if (!result.ok) showMessage(rules.errorMessage(result.error.code, result.error.message, result.status), true);
  }

  async function loadReservations() {
    const memberId = api.currentMemberId();
    if (!memberId) {
      reservations = [];
      showMessage('Select a member to see their reservations.', false);
      render();
      return;
    }

    const result = await api.getMyReservations(memberId);
    if (!result.ok) {
      reservations = [];
      showMessage(rules.errorMessage(result.error.code, result.error.message, result.status), true);
      render();
      return;
    }

    reservations = api.asList(result.data);
    showMessage('', false);
    await loadTitles();
    render();
  }

  async function loadTitles() {
    const missing = Array.from(new Set(reservations.map(function (r) { return r.listingId; })))
      .filter(function (id) { return id && !titles.has(id); });

    await Promise.all(missing.map(async function (id) {
      const result = await api.getListing(id);
      titles.set(id, result.ok && result.data && result.data.title ? result.data.title : 'Listing ' + String(id).slice(0, 8));
    }));
  }

  function sorted(now) {
    return reservations.slice().sort(function (a, b) {
      const activeA = rules.isReservationActive(a, now) ? 0 : 1;
      const activeB = rules.isReservationActive(b, now) ? 0 : 1;
      if (activeA !== activeB) return activeA - activeB;
      return new Date(b.createdAt) - new Date(a.createdAt);
    });
  }

  function render() {
    const now = new Date();
    const memberId = api.currentMemberId();
    list.replaceChildren();
    renderedStatuses = new Map();

    const active = rules.countActiveReservations(reservations, now);
    summary.textContent = memberId
      ? 'Active reservations: ' + active + ' of ' + rules.MAX_ACTIVE_RESERVATIONS
      : '';

    if (memberId && reservations.length === 0 && !message.textContent) {
      list.appendChild(element('li', 'res-empty', 'You have no reservations yet. Browse the listings and reserve one.'));
    }

    sorted(now).forEach(function (reservation) {
      const status = rules.effectiveStatus(reservation, now);
      renderedStatuses.set(reservation.id, status);

      const item = element('li', 'res-card res-' + status.toLowerCase());
      const heading = element('h2');
      const link = element('a', null, titles.get(reservation.listingId) || 'Listing');
      link.href = 'listing.html?id=' + encodeURIComponent(reservation.listingId);
      heading.appendChild(link);
      item.appendChild(heading);

      item.appendChild(element('span', 'res-badge', status));
      item.appendChild(element('p', null, 'Reserved on ' + formatDate(reservation.createdAt)));
      item.appendChild(element('p', null, 'Expires on ' + formatDate(reservation.expiresAt)));

      if (status === 'Active') {
        const countdown = element('p', 'res-countdown');
        countdown.dataset.expires = reservation.expiresAt;
        countdown.textContent = 'Time left: ' + rules.formatTimeLeft(reservation.expiresAt, now);
        item.appendChild(countdown);
      }

      const decision = rules.canCancel({ reservation: reservation, memberId: memberId, now: now });
      if (decision.allowed) {
        const button = element('button', 'res-button res-secondary', 'Cancel reservation');
        button.type = 'button';
        button.addEventListener('click', function () { onCancel(reservation, button); });
        item.appendChild(button);
      }

      list.appendChild(item);
    });

    startTimer();
  }

  function startTimer() {
    if (timer !== null) window.clearInterval(timer);
    timer = window.setInterval(tick, 1000);
  }

  function tick() {
    const now = new Date();

    const statusChanged = reservations.some(function (reservation) {
      return renderedStatuses.get(reservation.id) !== rules.effectiveStatus(reservation, now);
    });
    if (statusChanged) {
      render();
      return;
    }

    list.querySelectorAll('.res-countdown').forEach(function (node) {
      node.textContent = 'Time left: ' + rules.formatTimeLeft(node.dataset.expires, now);
    });
  }

  async function onCancel(reservation, button) {
    if (!window.confirm('Cancel this reservation? The listing becomes available to other buyers.')) return;

    button.disabled = true;
    const result = await api.cancelReservation(reservation.id, api.currentMemberId());
    if (result.ok) {
      showMessage('Reservation cancelled.', false);
    } else {
      showMessage(rules.errorMessage(result.error.code, result.error.message, result.status), true);
    }
    await loadReservations();
    if (result.ok) showMessage('Reservation cancelled.', false);
  }

  memberSelect.addEventListener('change', function () {
    api.setCurrentMemberId(memberSelect.value);
    loadReservations();
  });

  loadMembers().then(loadReservations);
})();
