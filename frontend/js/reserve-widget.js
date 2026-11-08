/*
 * "Reserve" panel for listing.html?id=... (T7).
 * Add to listing.html, before </body>:
 *   <div id="reserve-panel"></div>            (optional: if missing, the panel is appended to <main>)
 *   <script src="js/domain-rules.js"></script>
 *   <script src="js/reservations-api.js"></script>
 *   <script src="js/reserve-widget.js"></script>
 * Data from the API is always written with textContent, never as HTML.
 */
(function () {
  'use strict';

  const rules = window.DomainRules;
  const api = window.ReservationsApi;
  const listingId = new URLSearchParams(window.location.search).get('id');
  if (!listingId) return;

  const panel = document.getElementById('reserve-panel') || createPanel();
  panel.classList.add('res-panel');

  function createPanel() {
    const section = document.createElement('section');
    section.id = 'reserve-panel';
    (document.querySelector('main') || document.body).appendChild(section);
    return section;
  }

  function element(tag, className, text) {
    const node = document.createElement(tag);
    if (className) node.className = className;
    if (text !== undefined) node.textContent = text;
    return node;
  }

  function render(state, notice) {
    panel.replaceChildren();
    panel.appendChild(element('h2', null, 'Reserve this listing'));
    panel.appendChild(element('p', 'res-hint',
      'A reservation holds the item for ' + rules.RESERVATION_HOURS + ' hours. You can hold up to ' +
      rules.MAX_ACTIVE_RESERVATIONS + ' active reservations at once.'));

    const button = element('button', 'res-button', 'Reserve for ' + rules.RESERVATION_HOURS + ' hours');
    button.type = 'button';
    button.disabled = !state.decision.allowed;
    button.addEventListener('click', function () { onReserve(button, state); });
    panel.appendChild(button);

    if (!state.decision.allowed) {
      panel.appendChild(element('p', 'res-reason', rules.errorMessage(state.decision.reason)));
    }

    const message = element('p', 'res-message');
    message.setAttribute('role', 'status');
    message.setAttribute('aria-live', 'polite');
    if (notice) {
      message.textContent = notice.text;
      message.classList.add(notice.isError ? 'res-error' : 'res-success');
      if (!notice.isError) {
        const link = element('a', null, ' View my reservations');
        link.href = 'my-reservations.html';
        message.appendChild(link);
      }
    }
    panel.appendChild(message);
  }

  async function loadState() {
    const memberId = api.currentMemberId();
    const listingResult = await api.getListing(listingId);
    if (!listingResult.ok) {
      return { decision: { allowed: false, reason: listingResult.error.code || 'Listing.NotFound' }, memberId: memberId };
    }

    let reservations = [];
    if (memberId) {
      const mine = await api.getMyReservations(memberId);
      reservations = mine.ok ? api.asList(mine.data) : [];
    }

    return {
      memberId: memberId,
      decision: rules.canReserve({ listing: listingResult.data, memberId: memberId, reservations: reservations, now: new Date() })
    };
  }

  async function onReserve(button, state) {
    button.disabled = true;
    const result = await api.reserveListing(listingId, state.memberId);

    let notice;
    if (result.ok) {
      const expires = result.data && result.data.expiresAt ? new Date(result.data.expiresAt) : null;
      notice = {
        isError: false,
        text: expires && !Number.isNaN(expires.getTime())
          ? 'Reserved. Your reservation expires on ' + expires.toLocaleString() + '.'
          : 'Reserved for ' + rules.RESERVATION_HOURS + ' hours.'
      };
    } else {
      notice = { isError: true, text: rules.errorMessage(result.error.code, result.error.message, result.status) };
    }

    // Reload the state so the button matches what the server now says (for example after a 409).
    render(await loadState(), notice);
  }

  loadState().then(function (state) { render(state); });
})();
