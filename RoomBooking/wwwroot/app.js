'use strict';
const $ = id => document.getElementById(id);
const DOW = ['日', '月', '火', '水', '木', '金', '土'];
const HOUR_PX = 64; // style.css の --hour と合わせる
const REFRESH_MS = 30000;

let config;
let shown;              // 表示中の日付 "yyyy-MM-dd"
let reservations = [];
let editing = null;     // 編集中の予約。新規なら null
let loadSeq = 0;
const form = $('form');
const f = form.elements;

// ---- 日付と時刻 -------------------------------------------------
const pad = n => String(n).padStart(2, '0');
const iso = d => `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
const parse = s => { const [y, m, d] = s.split('-').map(Number); return new Date(y, m - 1, d); };
const addDays = (s, n) => { const d = parse(s); d.setDate(d.getDate() + n); return iso(d); };
const today = () => iso(new Date());
const label = s => { const d = parse(s); return `${d.getMonth() + 1}/${d.getDate()}(${DOW[d.getDay()]})`; };
const mondayOf = s => addDays(s, -((parse(s).getDay() + 6) % 7));
const toMin = t => { const [h, m] = t.split(':').map(Number); return h * 60 + m; };
const toTime = m => `${pad(Math.floor(m / 60))}:${pad(m % 60)}`;
const openMin = () => config.openHour * 60;
const closeMin = () => config.closeHour * 60;

function el(tag, className, text) {
  const e = document.createElement(tag);
  if (className) e.className = className;
  if (text != null) e.textContent = text;
  return e;
}

// ---- 通信 -------------------------------------------------------
async function api(method, url, body) {
  let res;
  try {
    res = await fetch(url, {
      method,
      headers: body ? { 'Content-Type': 'application/json' } : {},
      body: body && JSON.stringify(body)
    });
  } catch {
    throw { message: 'サーバーに接続できません。' };
  }
  const data = await res.json().catch(() => null);
  if (!res.ok) throw data?.message ? data : { message: '処理に失敗しました。入力内容を確認してください。' };
  return data;
}

// ---- カレンダー -------------------------------------------------
/** 列の一覧。日表示は会議室ごと、週表示は1室の曜日ごと。 */
function columns() {
  const view = $('view').value;
  if (view === 'day')
    return config.rooms.map(r => ({ roomId: r.id, date: shown, title: r.name }));
  const monday = mondayOf(shown);
  return DOW.map((_, i) => {
    const date = addDays(monday, i);
    return { roomId: Number(view), date, title: label(date), isToday: date === today() };
  });
}

async function load() {
  const seq = ++loadSeq;
  const cols = columns();
  try {
    const data = await api('GET', `/api/reservations?from=${cols[0].date}&to=${cols.at(-1).date}`);
    if (seq !== loadSeq) return; // 後から出した読み込みを優先
    reservations = data;
    $('error').hidden = true;
  } catch (e) {
    if (seq !== loadSeq) return;
    reservations = [];
    $('error').textContent = `${e.message} 予約状況を表示できません。`;
    $('error').hidden = false;
  }
  render();
}

function render() {
  const cols = columns();
  $('date').value = shown;
  $('range').textContent = $('view').value === 'day'
    ? `${parse(shown).getFullYear()}年 ${label(shown)}`
    : `${parse(cols[0].date).getFullYear()}年 ${cols[0].title}〜${cols.at(-1).title}`;

  const grid = el('div', 'grid');
  grid.style.setProperty('--cols', cols.length);
  grid.style.setProperty('--min', cols.length > 3 ? '105px' : '95px');
  grid.append(el('div', 'head corner'));
  for (const c of cols) grid.append(el('div', 'head' + (c.isToday ? ' is-today' : ''), c.title));

  const height = `${(config.closeHour - config.openHour) * HOUR_PX}px`;
  const times = el('div', 'times');
  times.style.height = height;
  for (let h = config.openHour; h < config.closeHour; h++) {
    const s = el('span', '', `${h}:00`);
    s.style.top = `${(h - config.openHour) * HOUR_PX}px`;
    times.append(s);
  }
  grid.append(times);
  for (const c of cols) grid.append(renderColumn(c, height));
  $('calendar').replaceChildren(grid);
}

const place = (e, start, end) => {
  e.style.top = `${(start - openMin()) / 60 * HOUR_PX + 1}px`;
  e.style.height = `${(end - start) / 60 * HOUR_PX - 2}px`;
};

function renderColumn(c, height) {
  const past = c.date < today();
  const col = el('div', 'col' + (past ? ' past' : ''));
  col.style.height = height;
  const items = reservations.filter(r => r.roomId === c.roomId && r.date === c.date);

  for (const r of items) {
    const start = toMin(r.start), end = toMin(r.end);
    const roomIndex = config.rooms.findIndex(x => x.id === r.roomId);
    const b = el('button', `event room${roomIndex % 4}` + (end - start < 30 ? ' short' : ''));
    const time = `${toTime(start)}–${toTime(end)}`;
    b.append(el('b', '', (r.seriesId ? '↻ ' : '') + r.title));
    if (end - start >= 45) b.append(el('div', '', time));
    if (end - start >= 60) b.append(el('div', '', r.organizer));
    b.title = `${time} ${r.title}(${r.organizer})${r.seriesId ? ' 定期予約' : ''}`;
    b.setAttribute('aria-label', b.title);
    b.onclick = () => openDialog(r);
    place(b, start, end);
    col.append(b);
  }

  const now = new Date(), nowMin = now.getHours() * 60 + now.getMinutes();
  if (c.date === today() && nowMin >= openMin() && nowMin <= closeMin()) {
    const line = el('div', 'now');
    line.style.top = `${(nowMin - openMin()) / 60 * HOUR_PX}px`;
    col.append(line);
  }
  if (!past) enableSelection(col, c, items);
  return col;
}

/** 空き枠のクリック(1時間)またはドラッグで予約画面を開く。タッチはスクロールと競合するためタップのみ。 */
function enableSelection(col, c, items) {
  const minuteAt = e => {
    const y = e.clientY - col.getBoundingClientRect().top;
    const m = openMin() + Math.floor(y / HOUR_PX * 4) * 15;
    return Math.max(openMin(), Math.min(closeMin() - 15, m));
  };
  // origin を含む空き時間の範囲
  const freeAround = m => ({
    from: Math.max(openMin(), ...items.map(r => toMin(r.end)).filter(x => x <= m)),
    to: Math.min(closeMin(), ...items.map(r => toMin(r.start)).filter(x => x > m))
  });
  const open = (start, end) => openDialog({ roomId: c.roomId, date: c.date, start: toTime(start), end: toTime(end) }, true);
  const openAt = m => open(m, Math.min(m + 60, freeAround(m).to));

  let mouse = false;
  col.addEventListener('pointerdown', e => {
    mouse = e.pointerType === 'mouse';
    if (!mouse || e.button !== 0 || e.target !== col) return;
    const origin = minuteAt(e), free = freeAround(origin);
    let start = origin, end = origin + 15, moved = false;
    const ghost = el('div', 'ghost');
    const draw = () => { place(ghost, start, end); ghost.textContent = `${toTime(start)}–${toTime(end)}`; };
    draw();
    col.append(ghost);
    col.setPointerCapture(e.pointerId);
    selecting = true;

    const move = ev => {
      const m = minuteAt(ev);
      if (m !== origin) moved = true;
      start = Math.max(free.from, Math.min(origin, m));
      end = Math.min(free.to, Math.max(origin, m) + 15);
      draw();
    };
    const finish = ev => {
      col.removeEventListener('pointermove', move);
      col.removeEventListener('pointerup', finish);
      col.removeEventListener('pointercancel', finish);
      ghost.remove();
      selecting = false;
      if (ev.type === 'pointerup') moved ? open(start, end) : openAt(origin);
    };
    col.addEventListener('pointermove', move);
    col.addEventListener('pointerup', finish);
    col.addEventListener('pointercancel', finish);
  });
  col.addEventListener('click', e => { if (!mouse && e.target === col) openAt(minuteAt(e)); });
}
let selecting = false;

// ---- 予約ダイアログ ---------------------------------------------
function openDialog(r, isNew = false) {
  editing = isNew ? null : r;
  const past = !isNew && r.date < today();
  form.reset();
  $('dialog-title').textContent = isNew ? '新しい予約' : past ? '予約の内容(終了済み)' : '予約の内容・変更';
  f.title.value = r.title ?? '';
  f.organizer.value = r.organizer ?? localStorage.getItem('organizer') ?? '';
  f.roomId.value = r.roomId;
  f.date.min = isNew || !past ? today() : '';
  f.date.value = r.date;
  f.start.value = r.start.slice(0, 5);
  f.end.value = r.end.slice(0, 5);
  $('series-note').hidden = isNew || !r.seriesId || past;
  $('repeat-box').hidden = !isNew;
  $('delete').hidden = isNew;
  $('save').textContent = isNew ? '予約する' : '変更を保存';
  $('save').hidden = past;
  f.until.value = addDays(r.date, 90);
  resetDays();
  updateRepeat();
  showDelete(false);
  showMessage(null);
  $('dialog').showModal();
  if (isNew) f.title.focus();
}

function openNew() {
  // 直近の15分区切りから。営業時間外なら開始時刻に合わせる。
  const now = new Date();
  const date = shown < today() ? today() : shown;
  let start = date === today() ? Math.ceil((now.getHours() * 60 + now.getMinutes()) / 15) * 15 : openMin();
  start = Math.max(openMin(), start);
  if (start >= closeMin()) start = openMin();
  const view = $('view').value;
  openDialog({
    roomId: view === 'day' ? config.rooms[0].id : Number(view),
    date, start: toTime(start), end: toTime(Math.min(start + 60, closeMin()))
  }, true);
}

function resetDays() {
  if (!f.date.value) return;
  const dow = parse(f.date.value).getDay();
  for (const c of $('days').querySelectorAll('input')) c.checked = Number(c.value) === dow;
}

function updateRepeat() {
  const type = f.repeat.value;
  $('weekly').hidden = type !== 'weekly';
  $('until').hidden = !type;
  if (!f.date.value) return;
  const d = parse(f.date.value);
  const nth = Math.floor((d.getDate() - 1) / 7) + 1;
  const option = v => f.repeat.querySelector(`option[value=${v}]`);
  option('monthlyDate').textContent = `毎月${d.getDate()}日` + (d.getDate() > 28 ? '(ない月は月末)' : '');
  option('monthlyWeekday').textContent = `毎月第${nth}${DOW[d.getDay()]}曜日` + (nth === 5 ? '(ない月は飛ばす)' : '');
  f.until.min = f.date.value;
  const max = new Date(d); max.setFullYear(max.getFullYear() + 1);
  if (max.getDate() !== d.getDate()) max.setDate(0); // 2/29 → 2/28
  f.until.max = iso(max);
}

function showDelete(on) {
  $('main-actions').hidden = on;
  $('delete-actions').hidden = !on;
  if (!on) return;
  const series = !!editing.seriesId;
  $('delete-question').textContent = series ? '定期予約です。どこまで削除しますか？' : 'この予約を削除しますか？';
  const buttons = $('delete-actions').querySelectorAll('[data-scope]');
  buttons[0].textContent = series ? 'この回だけ' : '削除する';
  for (const b of buttons) if (b.classList.contains('series')) b.hidden = !series;
}

function showMessage(error) {
  const box = $('message');
  box.replaceChildren();
  box.hidden = !error;
  if (!error) return;
  box.append(el('div', '', error.message));
  if (error.conflicts?.length) {
    const ul = el('ul');
    for (const c of error.conflicts)
      ul.append(el('li', '', `${label(c.date)} ${c.start.slice(0, 5)}–${c.end.slice(0, 5)} ${c.title}(${c.organizer})`));
    box.append(ul);
  }
  if (error.canSkip) {
    const b = el('button', '', '空いている日だけ予約する');
    b.type = 'button';
    b.onclick = () => save(true);
    box.append(b);
  }
  box.scrollIntoView({ block: 'nearest' });
}

function readForm(skipConflicts) {
  const need = (ok, message) => { if (!ok) throw { message }; };
  need(f.title.value.trim(), '用件を入力してください。');
  need(f.organizer.value.trim(), '予約者を入力してください。');
  need(f.date.value, '日付を入力してください。');
  need(f.start.value < f.end.value, '終了時刻は開始時刻より後にしてください。');
  const body = {
    title: f.title.value, organizer: f.organizer.value, roomId: Number(f.roomId.value),
    date: f.date.value, start: f.start.value + ':00', end: f.end.value + ':00', skipConflicts
  };
  if (!editing && f.repeat.value) {
    need(f.until.value, '繰り返しの終了日を入力してください。');
    body.recurrence = {
      type: f.repeat.value, until: f.until.value, interval: Number(f.interval.value),
      daysOfWeek: [...$('days').querySelectorAll(':checked')].map(c => Number(c.value))
    };
  }
  return body;
}

let busy = false;
async function submit(action) {
  if (busy) return; // 二重送信の防止
  busy = true;
  for (const b of form.querySelectorAll('button')) b.disabled = true;
  try {
    const message = await action();
    $('dialog').close();
    toast(message);
    load();
  } catch (e) {
    if (!e.message || e instanceof Error) console.error(e);
    showDelete(false);
    showMessage(e);
  } finally {
    busy = false;
    for (const b of form.querySelectorAll('button')) b.disabled = false;
  }
}

const save = (skip = false) => submit(async () => {
  const body = readForm(skip);
  if (editing) {
    await api('PUT', `/api/reservations/${editing.id}`, body);
    return '変更しました。';
  }
  const res = await api('POST', '/api/reservations', body);
  localStorage.setItem('organizer', body.organizer.trim());
  if (!body.recurrence) return '予約しました。';
  return `${res.created}回分を予約しました。` + (res.skipped.length ? `(${res.skipped.length}回は予約済みのため除外)` : '');
});

const remove = scope => submit(async () => {
  const res = await api('DELETE', `/api/reservations/${editing.id}?scope=${scope}`);
  return `${res.deleted}件の予約を削除しました。`;
});

let toastTimer;
function toast(message) {
  $('toast').textContent = message;
  clearTimeout(toastTimer);
  toastTimer = setTimeout(() => $('toast').textContent = '', 5000);
}

// ---- 起動 -------------------------------------------------------
async function init() {
  try {
    config = await api('GET', '/api/config');
  } catch (e) {
    $('error').textContent = `${e.message} 再読み込みしてください。`;
    $('error').hidden = false;
    return;
  }
  $('view').append(new Option('日表示(全室)', 'day'));
  for (const r of config.rooms) {
    $('view').append(new Option(`週表示: ${r.name}`, r.id));
    f.roomId.append(new Option(r.name, r.id));
  }
  for (let m = openMin(); m <= closeMin(); m += 15) {
    if (m < closeMin()) f.start.append(new Option(toTime(m), toTime(m)));
    if (m > openMin()) f.end.append(new Option(toTime(m), toTime(m)));
  }
  for (const i of [1, 2, 3, 4, 5, 6, 0]) {
    const l = el('label'), c = el('input');
    c.type = 'checkbox'; c.value = i;
    l.append(c, el('span', '', DOW[i]));
    $('days').append(l);
  }

  const go = date => { shown = date; load(); };
  const step = () => $('view').value === 'day' ? 1 : 7;
  $('prev').onclick = () => go(addDays(shown, -step()));
  $('next').onclick = () => go(addDays(shown, step()));
  $('today').onclick = () => go(today());
  $('date').onchange = e => e.target.value ? go(e.target.value) : render();
  $('view').onchange = load;
  $('new').onclick = openNew;
  $('cancel').onclick = () => $('dialog').close();
  $('delete').onclick = () => { showMessage(null); showDelete(true); };
  $('delete-back').onclick = () => showDelete(false);
  for (const b of $('delete-actions').querySelectorAll('[data-scope]')) b.onclick = () => remove(b.dataset.scope);
  form.onsubmit = e => { e.preventDefault(); save(); };
  form.addEventListener('input', () => showMessage(null));
  f.repeat.onchange = updateRepeat;
  f.date.onchange = () => { resetDays(); updateRepeat(); if (f.date.value) f.until.value = addDays(f.date.value, 90); };
  // 開始をずらしたら、長さを保って終了もずらす
  let lastStart;
  f.start.onfocus = () => lastStart = toMin(f.start.value);
  f.start.onchange = () => {
    const start = toMin(f.start.value);
    const length = Math.max(15, toMin(f.end.value) - (lastStart ?? start));
    f.end.value = toTime(Math.min(closeMin(), start + length));
    lastStart = start;
  };

  // 他の人の予約を反映
  const refresh = () => { if (!document.hidden && !$('dialog').open && !selecting) load(); };
  setInterval(refresh, REFRESH_MS);
  document.addEventListener('visibilitychange', refresh);
  go(today());
}
init();
