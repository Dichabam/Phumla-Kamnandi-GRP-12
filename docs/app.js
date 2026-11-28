(() => {
  'use strict';

  const STORAGE_KEY = 'phumla-kamnandi-demo-bookings-v1';
  const ROOM_NUMBERS = Array.from({ length: 10 }, (_, index) => 101 + index);
  const today = startOfDay(new Date());
  const currency = new Intl.NumberFormat('en-ZA', { style: 'currency', currency: 'ZAR' });
  const shortDate = new Intl.DateTimeFormat('en-ZA', { day: 'numeric', month: 'short' });
  const weekday = new Intl.DateTimeFormat('en-ZA', { weekday: 'short' });
  const fullDate = new Intl.DateTimeFormat('en-ZA', { weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' });
  const $ = (selector) => document.querySelector(selector);
  const pages = ['overview', 'bookings', 'rooms', 'reports'];
  let bookings = loadBookings();
  let toastTimer;
  let lastFocusedElement;
  let formIsFullscreen = false;

  function startOfDay(date) {
    return new Date(date.getFullYear(), date.getMonth(), date.getDate());
  }

  function addDays(date, amount) {
    const result = startOfDay(date);
    result.setDate(result.getDate() + amount);
    return result;
  }

  function toISODate(date) {
    const year = date.getFullYear();
    const month = String(date.getMonth() + 1).padStart(2, '0');
    const day = String(date.getDate()).padStart(2, '0');
    return `${year}-${month}-${day}`;
  }

  function fromISODate(value) {
    if (!value || !/^\d{4}-\d{2}-\d{2}$/.test(value)) return null;
    const [year, month, day] = value.split('-').map(Number);
    const parsed = new Date(year, month - 1, day);
    return parsed.getFullYear() === year && parsed.getMonth() === month - 1 && parsed.getDate() === day ? parsed : null;
  }

  function nightsBetween(checkIn, checkOut) {
    const start = fromISODate(checkIn);
    const end = fromISODate(checkOut);
    return start && end ? Math.round((end - start) / 86400000) : 0;
  }

  function formatMoney(amount) {
    return currency.format(Number(amount) || 0);
  }

  function formatRange(checkIn, checkOut) {
    const start = fromISODate(checkIn);
    const end = fromISODate(checkOut);
    if (!start || !end) return 'Dates to be confirmed';
    const year = end.getFullYear();
    const endText = `${shortDate.format(end)} ${year}`;
    return `${shortDate.format(start)} – ${endText}`;
  }

  function seasonRate(date) {
    if (date.getMonth() === 11) {
      if (date.getDate() <= 7) return 550;
      if (date.getDate() <= 15) return 750;
      return 995;
    }
    if ([5, 6, 7].includes(date.getMonth())) return 995;
    if ([0, 3].includes(date.getMonth())) return 750;
    return 550;
  }

  function calculateTotal(checkIn, checkOut, adults, children, singleOccupancy) {
    const nights = nightsBetween(checkIn, checkOut);
    if (nights <= 0) return 0;
    const start = fromISODate(checkIn);
    let total = 0;
    for (let offset = 0; offset < nights; offset += 1) {
      const rate = seasonRate(addDays(start, offset));
      let nightly = rate;
      if (singleOccupancy) nightly += rate * 0.5;
      if (adults > 2) nightly += (adults - 2) * rate;
      nightly += children * rate * 0.5;
      total += nightly;
    }
    return total;
  }

  function makeSampleBooking(reference, guestName, guestEmail, roomNumber, checkInOffset, checkOutOffset, adults, children, status, request) {
    const checkIn = toISODate(addDays(today, checkInOffset));
    const checkOut = toISODate(addDays(today, checkOutOffset));
    const totalAmount = calculateTotal(checkIn, checkOut, adults, children, false);
    const confirmed = status === 'Confirmed';
    return {
      reference,
      guestName,
      guestEmail,
      roomNumber,
      checkIn,
      checkOut,
      adults,
      children,
      singleOccupancy: false,
      specialRequests: request,
      status,
      paymentStatus: confirmed ? 'Paid' : 'Pending',
      totalAmount,
      depositAmount: totalAmount * 0.1,
      depositPaid: confirmed ? totalAmount * 0.1 : 0,
      createdAt: toISODate(addDays(today, Math.min(-1, checkInOffset - 3)))
    };
  }

  function sampleBookings() {
    return [
      makeSampleBooking('PKH-DEMO-4108', 'Lerato Maseko', 'lerato.maseko@example.com', 101, 1, 4, 2, 1, 'Confirmed', 'A quiet room away from the entrance.'),
      makeSampleBooking('PKH-DEMO-4112', 'Ayanda Gqoba', 'ayanda.gqoba@example.com', 103, 2, 5, 1, 0, 'Unconfirmed', 'Late arrival, around 20:00.'),
      makeSampleBooking('PKH-DEMO-4120', 'Thandeka Ndlovu', 'thandeka.ndlovu@example.com', 104, 0, 2, 2, 2, 'Confirmed', ''),
      makeSampleBooking('PKH-DEMO-4077', 'Oliver Dlamini', 'oliver.dlamini@example.com', 106, -4, -2, 2, 0, 'Cancelled', ''),
      makeSampleBooking('PKH-DEMO-4131', 'Mia Jacobs', 'mia.jacobs@example.com', 108, 5, 7, 2, 0, 'Confirmed', 'Vegetarian breakfast, please.'),
      makeSampleBooking('PKH-DEMO-4144', 'Jason Naidoo', 'jason.naidoo@example.com', 110, 8, 10, 3, 0, 'Unconfirmed', '')
    ];
  }

  function loadBookings() {
    try {
      const stored = localStorage.getItem(STORAGE_KEY);
      if (stored) {
        const parsed = JSON.parse(stored);
        if (Array.isArray(parsed) && parsed.every((booking) => booking && booking.reference && booking.checkIn && booking.checkOut)) {
          return parsed;
        }
      }
    } catch (_) {
      // Use the sample set when browser storage is unavailable or unreadable.
    }
    return sampleBookings();
  }

  function saveBookings() {
    try {
      localStorage.setItem(STORAGE_KEY, JSON.stringify(bookings));
      return true;
    } catch (_) {
      showToast('This browser could not save the demo changes. They may reset after refresh.');
      return false;
    }
  }

  function escapeHtml(value) {
    return String(value == null ? '' : value).replace(/[&<>"']/g, (character) => ({
      '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;'
    }[character]));
  }

  function initials(name) {
    return String(name || 'Guest').trim().split(/\s+/).slice(0, 2).map((part) => part.charAt(0).toUpperCase()).join('') || 'G';
  }

  function createReference() {
    let reference;
    do {
      reference = `PKH-DEMO-${Date.now().toString(36).toUpperCase()}-${Math.random().toString(36).slice(2, 6).toUpperCase()}`;
    } while (bookings.some((booking) => booking.reference === reference));
    return reference;
  }

  function activeBookings() {
    const todayISO = toISODate(today);
    return bookings.filter((booking) => booking.status !== 'Cancelled' && booking.checkIn <= todayISO && booking.checkOut > todayISO);
  }

  function reservedRoomsOn(date) {
    const dateISO = toISODate(date);
    return new Set(bookings
      .filter((booking) => booking.status !== 'Cancelled' && booking.checkIn <= dateISO && booking.checkOut > dateISO)
      .map((booking) => String(booking.roomNumber)));
  }

  function renderAll() {
    renderOverview();
    renderBookings();
    renderRooms();
    renderReports();
    $('#navBookingCount').textContent = String(bookings.filter((booking) => booking.status !== 'Cancelled').length);
  }

  function renderOverview() {
    const inHouse = activeBookings();
    const arrivalsToday = bookings.filter((booking) => booking.status !== 'Cancelled' && booking.checkIn === toISODate(today));
    const pending = bookings.filter((booking) => booking.status === 'Unconfirmed');
    const deposits = bookings.filter((booking) => booking.paymentStatus === 'Paid').reduce((sum, booking) => sum + Number(booking.depositPaid || 0), 0);
    const stats = [
      { label: 'Occupied tonight', value: inHouse.length, note: `of ${ROOM_NUMBERS.length} rooms`, icon: '⌂' },
      { label: 'Arrivals today', value: arrivalsToday.length, note: 'Guests expected today', icon: '↘' },
      { label: 'Awaiting deposit', value: pending.length, note: 'Bookings to follow up', icon: '◷' },
      { label: 'Deposits received', value: formatMoney(deposits), note: 'Recorded in this demo', icon: 'R' }
    ];
    $('#overviewStats').innerHTML = stats.map((stat) => `
      <article class="stat-card"><div class="stat-top"><span>${escapeHtml(stat.label)}</span><span class="stat-icon" aria-hidden="true">${escapeHtml(stat.icon)}</span></div>
      <div class="stat-value">${escapeHtml(stat.value)}${stat.note.startsWith('of ') ? `<small>${escapeHtml(stat.note)}</small>` : ''}</div>
      ${stat.note.startsWith('of ') ? '' : `<div class="stat-foot">${escapeHtml(stat.note)}</div>`}</article>`).join('');

    const upcoming = bookings
      .filter((booking) => booking.status !== 'Cancelled' && booking.checkIn >= toISODate(today) && booking.checkIn <= toISODate(addDays(today, 7)))
      .sort((a, b) => a.checkIn.localeCompare(b.checkIn))
      .slice(0, 4);
    $('#arrivalList').innerHTML = upcoming.length ? upcoming.map((booking) => {
      const date = fromISODate(booking.checkIn);
      const day = date && toISODate(date) === toISODate(today) ? 'Today' : shortDate.format(date);
      return `<div class="arrival-item"><div class="arrival-day"><strong>${escapeHtml(date ? String(date.getDate()).padStart(2, '0') : '—')}</strong><small>${escapeHtml(day === 'Today' ? 'TODAY' : weekday.format(date))}</small></div>
        <div class="arrival-main"><strong>${escapeHtml(booking.guestName)}</strong><small>${escapeHtml(booking.adults)} adults${booking.children ? ` · ${escapeHtml(booking.children)} children` : ''} · ${escapeHtml(booking.reference)}</small></div><span class="arrival-room">Room ${escapeHtml(booking.roomNumber)}</span></div>`;
    }).join('') : '<div class="empty-arrivals">No upcoming arrivals in the next week.</div>';

    const week = Array.from({ length: 7 }, (_, index) => {
      const date = addDays(today, index);
      return { date, count: reservedRoomsOn(date).size };
    });
    const average = week.reduce((sum, day) => sum + day.count, 0) / (week.length * ROOM_NUMBERS.length) * 100;
    $('#weekOccupancyValue').textContent = `${Math.round(average)}%`;
    $('#weekChart').innerHTML = week.map(({ date, count }) => `
      <div class="chart-column"><div class="chart-track" title="${escapeHtml(date.toLocaleDateString('en-ZA'))}: ${count} rooms reserved"><div class="chart-bar" style="height:${Math.max(5, count / ROOM_NUMBERS.length * 100)}%"></div></div><span class="chart-day">${escapeHtml(weekday.format(date))}</span></div>`).join('');
  }

  function statusClass(status) {
    if (status === 'Confirmed') return 'status-confirmed';
    if (status === 'Cancelled') return 'status-cancelled';
    return 'status-unconfirmed';
  }

  function renderBookings() {
    const term = ($('#bookingSearch').value || '').trim().toLocaleLowerCase();
    const status = $('#statusFilter').value;
    const visible = bookings
      .filter((booking) => status === 'all' || booking.status === status)
      .filter((booking) => !term || [booking.reference, booking.guestName, booking.guestEmail, booking.roomNumber, booking.status].some((value) => String(value || '').toLocaleLowerCase().includes(term)))
      .sort((a, b) => b.createdAt.localeCompare(a.createdAt));

    $('#bookingRows').innerHTML = visible.map((booking) => {
      const count = Number(booking.adults || 0) + Number(booking.children || 0);
      const canManage = ['Unconfirmed', 'Confirmed'].includes(booking.status) && booking.checkOut > toISODate(today);
      const editButton = !canManage ? '' : `<button class="row-action" type="button" data-edit="${escapeHtml(booking.reference)}">Edit</button>`;
      const confirmButton = canManage && booking.status === 'Unconfirmed' ? `<button class="row-action" type="button" data-confirm="${escapeHtml(booking.reference)}">Record deposit</button>` : '';
      const cancelButton = !canManage ? '' : `<button class="row-action row-action-danger" type="button" data-cancel="${escapeHtml(booking.reference)}">Cancel</button>`;
      return `<tr>
        <td><div class="guest-cell"><span class="guest-avatar">${escapeHtml(initials(booking.guestName))}</span><span class="guest-details"><strong>${escapeHtml(booking.guestName)}</strong><small>${escapeHtml(booking.reference)}</small></span></div></td>
        <td><span class="stay-cell"><strong>${escapeHtml(formatRange(booking.checkIn, booking.checkOut))}</strong><small>${escapeHtml(nightsBetween(booking.checkIn, booking.checkOut))} nights</small></span></td>
        <td><span class="room-number">${escapeHtml(booking.roomNumber)}</span></td><td>${escapeHtml(count)} guests</td><td>${escapeHtml(formatMoney(booking.totalAmount))}</td>
        <td><span class="status-pill ${statusClass(booking.status)}">${escapeHtml(booking.status === 'Unconfirmed' ? 'Awaiting deposit' : booking.status)}</span></td>
        <td><div class="row-actions">${confirmButton}${editButton}${cancelButton}</div></td>
      </tr>`;
    }).join('');

    $('#emptyBookings').hidden = visible.length > 0;
    $('#bookingCountLabel').textContent = `${visible.length} ${visible.length === 1 ? 'booking' : 'bookings'}`;
  }

  function renderRooms() {
    const todayISO = toISODate(today);
    const occupied = activeBookings();
    const upcoming = bookings.filter((booking) => booking.status !== 'Cancelled' && booking.checkIn > todayISO && booking.checkIn <= toISODate(addDays(today, 7)));
    const busyRooms = new Set(occupied.map((booking) => String(booking.roomNumber)));
    const arrivingRooms = new Set(upcoming.map((booking) => String(booking.roomNumber)));
    $('#roomSummary').textContent = `${ROOM_NUMBERS.length - busyRooms.size} ready · ${busyRooms.size} occupied`;

    $('#roomGrid').innerHTML = ROOM_NUMBERS.map((number) => {
      const active = occupied.find((booking) => String(booking.roomNumber) === String(number));
      const next = upcoming.find((booking) => String(booking.roomNumber) === String(number));
      const state = active ? 'Occupied' : next ? 'Arriving soon' : 'Ready';
      const guest = active ? `${active.guestName} · out ${shortDate.format(fromISODate(active.checkOut))}` : next ? `${next.guestName} · in ${shortDate.format(fromISODate(next.checkIn))}` : 'Available for a new stay';
      return `<article class="room-card"><div class="room-card-top"><div><div class="room-card-number">${number}</div><div class="room-type">Garden room · up to 4 guests</div></div><span class="room-icon" aria-hidden="true">⌂</span></div>
        <div class="room-card-bottom"><span class="room-state ${active ? 'occupied' : next ? 'incoming' : ''}"><i></i>${state}</span><span class="room-guest">${escapeHtml(guest)}</span></div></article>`;
    }).join('');
  }

  function renderReports() {
    const live = bookings.filter((booking) => booking.status !== 'Cancelled');
    const confirmed = live.filter((booking) => booking.status === 'Confirmed');
    const totalRevenue = confirmed.reduce((sum, booking) => sum + Number(booking.totalAmount || 0), 0);
    const received = bookings.filter((booking) => booking.paymentStatus === 'Paid').reduce((sum, booking) => sum + Number(booking.depositPaid || 0), 0);
    const week = Array.from({ length: 7 }, (_, index) => ({ date: addDays(today, index), count: reservedRoomsOn(addDays(today, index)).size }));
    const average = week.reduce((sum, day) => sum + day.count, 0) / (week.length * ROOM_NUMBERS.length) * 100;
    const cards = [
      { label: 'Active bookings', value: String(live.length), note: 'Cancelled stays excluded' },
      { label: 'Confirmed booking value', value: formatMoney(totalRevenue), note: 'Total value of confirmed stays' },
      { label: 'Deposits received', value: formatMoney(received), note: 'Recorded as paid in this demo' },
      { label: 'Average occupancy', value: `${Math.round(average)}%`, note: 'Next seven days' }
    ];
    $('#reportStats').innerHTML = cards.map((card) => `<article class="report-card"><span>${escapeHtml(card.label)}</span><strong>${escapeHtml(card.value)}</strong><small>${escapeHtml(card.note)}</small></article>`).join('');
    $('#reportChart').innerHTML = week.map(({ date, count }) => `<div class="report-column"><div class="report-track" title="${escapeHtml(date.toLocaleDateString('en-ZA'))}: ${count} rooms reserved"><div class="report-bar" style="height:${Math.max(4, count / ROOM_NUMBERS.length * 100)}%"></div></div><span class="report-day">${escapeHtml(weekday.format(date))} ${date.getDate()}</span></div>`).join('');
  }

  function showPage(pageName) {
    if (!pages.includes(pageName)) return;
    pages.forEach((page) => {
      const section = $(`#page-${page}`);
      section.hidden = page !== pageName;
      section.classList.toggle('is-visible', page === pageName);
      const link = $(`.nav-link[data-page="${page}"]`);
      link.classList.toggle('is-active', page === pageName);
      if (page === pageName) link.setAttribute('aria-current', 'page');
      else link.removeAttribute('aria-current');
    });
  }

  function showToast(message) {
    const toast = $('#toast');
    toast.textContent = message;
    toast.classList.add('is-visible');
    window.clearTimeout(toastTimer);
    toastTimer = window.setTimeout(() => toast.classList.remove('is-visible'), 2800);
  }

  function isRoomAvailable(roomNumber, checkIn, checkOut, ignoreReference) {
    return !bookings.some((booking) => booking.reference !== ignoreReference && booking.status !== 'Cancelled' &&
      String(booking.roomNumber) === String(roomNumber) && booking.checkIn < checkOut && booking.checkOut > checkIn);
  }

  function populateRoomOptions(selectedRoom) {
    const checkIn = $('#checkIn').value;
    const checkOut = $('#checkOut').value;
    const ignoreReference = $('#bookingReference').value;
    const select = $('#roomNumber');
    select.innerHTML = '';
    ROOM_NUMBERS.forEach((roomNumber) => {
      const available = isRoomAvailable(roomNumber, checkIn, checkOut, ignoreReference);
      const option = document.createElement('option');
      option.value = String(roomNumber);
      option.textContent = available ? `Room ${roomNumber}` : `Room ${roomNumber} · dates overlap`;
      option.disabled = !available;
      select.append(option);
    });
    const requested = String(selectedRoom || '');
    if (requested && Array.from(select.options).some((option) => option.value === requested && !option.disabled)) {
      select.value = requested;
    } else {
      const firstAvailable = Array.from(select.options).find((option) => !option.disabled);
      if (firstAvailable) select.value = firstAvailable.value;
    }
  }

  function updatePriceSummary() {
    const checkIn = $('#checkIn').value;
    const nights = nightsBetween(checkIn, $('#checkOut').value);
    const adults = Number($('#adultCount').value) || 0;
    const children = Number($('#childCount').value) || 0;
    const total = calculateTotal(checkIn, $('#checkOut').value, adults, children, $('#singleOccupancy').checked);
    $('#nightCount').textContent = nights > 0 ? `${nights} ${nights === 1 ? 'night' : 'nights'}` : 'Choose your dates';
    $('#estimatedTotal').textContent = formatMoney(total);
    $('#estimatedDeposit').textContent = formatMoney(total * 0.1);
  }

  function setFormFullscreen(enabled) {
    formIsFullscreen = enabled;
    $('#bookingBackdrop').classList.toggle('is-fullscreen', enabled);
    $('#bookingWindow').classList.toggle('is-fullscreen', enabled);
    $('#expandForm').setAttribute('aria-label', enabled ? 'Exit fullscreen' : 'Enter fullscreen');
    $('#expandForm').title = enabled ? 'Exit fullscreen' : 'Enter fullscreen';
    $('#expandForm').textContent = enabled ? '▣' : '□';
  }

  function openBookingForm(booking) {
    lastFocusedElement = document.activeElement;
    const editing = Boolean(booking);
    $('#bookingReference').value = editing ? booking.reference : '';
    $('#formTitle').textContent = editing ? 'Update booking' : 'Create a booking';
    $('#formHeading').textContent = editing ? 'Update guest reservation' : 'New guest reservation';
    $('#saveBooking').innerHTML = editing ? 'Save changes <span aria-hidden="true">→</span>' : 'Save booking <span aria-hidden="true">→</span>';
    $('#guestName').value = editing ? booking.guestName : '';
    $('#guestEmail').value = editing ? booking.guestEmail : '';
    $('#checkIn').min = toISODate(today);
    $('#checkIn').value = editing ? booking.checkIn : toISODate(addDays(today, 1));
    $('#checkOut').value = editing ? booking.checkOut : toISODate(addDays(today, 3));
    $('#adultCount').value = editing ? booking.adults : 2;
    $('#childCount').value = editing ? booking.children : 0;
    $('#singleOccupancy').checked = editing ? Boolean(booking.singleOccupancy) : false;
    $('#specialRequests').value = editing ? booking.specialRequests || '' : '';
    $('#formError').hidden = true;
    setFormFullscreen(false);
    $('#bookingBackdrop').hidden = false;
    $('#restoreForm').hidden = true;
    document.body.classList.add('dialog-open');
    updateCheckOutMinimum();
    populateRoomOptions(editing ? booking.roomNumber : null);
    updatePriceSummary();
    $('#bookingWindow').focus();
    $('#guestName').focus();
  }

  function updateCheckOutMinimum() {
    const start = fromISODate($('#checkIn').value);
    if (!start) return;
    const minimum = toISODate(addDays(start, 1));
    $('#checkOut').min = minimum;
    if (!$('#checkOut').value || $('#checkOut').value < minimum) $('#checkOut').value = minimum;
  }

  function closeBookingForm() {
    $('#bookingBackdrop').hidden = true;
    $('#restoreForm').hidden = true;
    document.body.classList.remove('dialog-open');
    setFormFullscreen(false);
    if (lastFocusedElement && typeof lastFocusedElement.focus === 'function') lastFocusedElement.focus();
  }

  function minimizeBookingForm() {
    $('#bookingBackdrop').hidden = true;
    $('#restoreForm').hidden = false;
    document.body.classList.remove('dialog-open');
    setFormFullscreen(false);
    $('#restoreForm').focus();
  }

  function restoreBookingForm() {
    $('#bookingBackdrop').hidden = false;
    $('#restoreForm').hidden = true;
    document.body.classList.add('dialog-open');
    $('#bookingWindow').focus();
  }

  function formError(message) {
    $('#formError').textContent = message;
    $('#formError').hidden = false;
  }

  function saveBooking(event) {
    event.preventDefault();
    const form = $('#bookingForm');
    if (!form.reportValidity()) return;

    const checkIn = $('#checkIn').value;
    const checkOut = $('#checkOut').value;
    const adults = Number($('#adultCount').value);
    const children = Number($('#childCount').value);
    const roomNumber = $('#roomNumber').value;
    const reference = $('#bookingReference').value;
    const existing = bookings.find((booking) => booking.reference === reference);
    const start = fromISODate(checkIn);
    const end = fromISODate(checkOut);

    if (!start || !end || start < today) return formError('Check-in must be today or later.');
    if (end <= start) return formError('Check-out must be after check-in.');
    if (adults < 1 || children < 0 || adults + children > 4) return formError('A room needs at least one adult and can host up to four guests.');
    if (!isRoomAvailable(roomNumber, checkIn, checkOut, reference)) return formError('That room is already reserved for some of those dates. Choose another room.');

    const totalAmount = calculateTotal(checkIn, checkOut, adults, children, $('#singleOccupancy').checked);
    const depositAmount = totalAmount * 0.1;
    let nextStatus = existing ? existing.status : 'Unconfirmed';
    let nextPaymentStatus = existing ? existing.paymentStatus : 'Pending';
    const depositPaid = existing ? Number(existing.depositPaid || 0) : 0;
    if (nextStatus === 'Confirmed' && depositPaid < depositAmount) {
      nextStatus = 'Unconfirmed';
      nextPaymentStatus = 'Pending';
    }

    const saved = {
      reference: existing ? existing.reference : createReference(),
      guestName: $('#guestName').value.trim(),
      guestEmail: $('#guestEmail').value.trim(),
      roomNumber: Number(roomNumber),
      checkIn,
      checkOut,
      adults,
      children,
      singleOccupancy: $('#singleOccupancy').checked,
      specialRequests: $('#specialRequests').value.trim(),
      status: nextStatus,
      paymentStatus: nextPaymentStatus,
      totalAmount,
      depositAmount,
      depositPaid,
      createdAt: existing ? existing.createdAt : toISODate(today)
    };
    if (existing) bookings = bookings.map((booking) => booking.reference === reference ? saved : booking);
    else bookings.unshift(saved);
    saveBookings();
    closeBookingForm();
    renderAll();
    showToast(existing ? 'Booking details updated.' : 'Booking saved to this browser.');
  }

  function handleBookingAction(event) {
    const edit = event.target.closest('[data-edit]');
    if (edit) {
      const booking = bookings.find((item) => item.reference === edit.dataset.edit);
      if (booking) openBookingForm(booking);
      return;
    }

    const cancel = event.target.closest('[data-cancel]');
    if (cancel) {
      const booking = bookings.find((item) => item.reference === cancel.dataset.cancel);
      if (!booking || !window.confirm(`Cancel the reservation for ${booking.guestName}?`)) return;
      booking.status = 'Cancelled';
      if (booking.paymentStatus === 'Paid' && fromISODate(booking.checkIn) > addDays(today, 7)) booking.paymentStatus = 'Refunded';
      saveBookings();
      renderAll();
      showToast('Booking cancelled.');
      return;
    }

    const confirm = event.target.closest('[data-confirm]');
    if (confirm) {
      const booking = bookings.find((item) => item.reference === confirm.dataset.confirm);
      if (!booking || !window.confirm('Record the sample deposit and confirm this demo booking? No payment will be taken.')) return;
      booking.depositPaid = booking.depositAmount;
      booking.paymentStatus = 'Paid';
      booking.status = 'Confirmed';
      saveBookings();
      renderAll();
      showToast('Demo deposit recorded; booking confirmed.');
    }
  }

  function toggleAppFullscreen() {
    if (document.fullscreenElement) {
      document.exitFullscreen?.().catch(() => showToast('Fullscreen could not be closed by the browser.'));
    } else if (document.documentElement.requestFullscreen) {
      document.documentElement.requestFullscreen().catch(() => showToast('Fullscreen is unavailable in this browser.'));
    } else {
      showToast('Fullscreen is unavailable in this browser.');
    }
  }

  function connectEvents() {
    document.addEventListener('click', (event) => {
      if (event.target.closest('.brand')) {
        event.preventDefault();
        showPage('overview');
      }
      const pageButton = event.target.closest('[data-page], [data-go-page]');
      if (pageButton) {
        showPage(pageButton.dataset.page || pageButton.dataset.goPage);
      }
      if (event.target.closest('[data-open-booking]')) openBookingForm(null);
    });

    $('#bookingRows').addEventListener('click', handleBookingAction);
    $('#bookingSearch').addEventListener('input', renderBookings);
    $('#statusFilter').addEventListener('change', renderBookings);
    $('#bookingForm').addEventListener('submit', saveBooking);
    $('#cancelForm').addEventListener('click', closeBookingForm);
    $('#closeForm').addEventListener('click', closeBookingForm);
    $('#minimizeForm').addEventListener('click', minimizeBookingForm);
    $('#restoreForm').addEventListener('click', restoreBookingForm);
    $('#expandForm').addEventListener('click', () => setFormFullscreen(!formIsFullscreen));
    $('#bookingBackdrop').addEventListener('click', (event) => {
      if (event.target === $('#bookingBackdrop')) closeBookingForm();
    });
    $('#checkIn').addEventListener('change', () => {
      updateCheckOutMinimum();
      populateRoomOptions($('#roomNumber').value);
      updatePriceSummary();
    });
    $('#checkOut').addEventListener('change', () => {
      populateRoomOptions($('#roomNumber').value);
      updatePriceSummary();
    });
    $('#roomNumber').addEventListener('change', () => updatePriceSummary());
    $('#adultCount').addEventListener('input', updatePriceSummary);
    $('#childCount').addEventListener('input', updatePriceSummary);
    $('#singleOccupancy').addEventListener('change', updatePriceSummary);
    $('#fullscreenButton').addEventListener('click', toggleAppFullscreen);
    document.addEventListener('fullscreenchange', () => {
      const fullscreen = Boolean(document.fullscreenElement);
      $('#fullscreenButton').setAttribute('aria-label', fullscreen ? 'Exit fullscreen' : 'Enter fullscreen');
      $('#fullscreenButton').title = fullscreen ? 'Exit fullscreen' : 'Enter fullscreen';
      $('#fullscreenButton').innerHTML = fullscreen
        ? '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M4 8V4h4M16 4h4v4M20 16v4h-4M8 20H4v-4" /></svg>'
        : '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M8 4H4v4M16 4h4v4M20 16v4h-4M4 16v4h4" /></svg>';
    });
    $('#resetDemo').addEventListener('click', () => {
      if (!window.confirm('Restore the original sample bookings? Your changes in this browser will be replaced.')) return;
      bookings = sampleBookings();
      saveBookings();
      renderAll();
      showToast('Sample bookings restored.');
    });
    document.addEventListener('keydown', (event) => {
      if (event.key === 'Escape' && !$('#bookingBackdrop').hidden && !formIsFullscreen) closeBookingForm();
    });
  }

  function initialize() {
    $('#topbarDate').textContent = fullDate.format(new Date());
    connectEvents();
    renderAll();
  }

  initialize();
})();
