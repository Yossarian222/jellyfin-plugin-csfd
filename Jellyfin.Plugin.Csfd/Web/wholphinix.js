/*
 * Wholphinix vzhľad pre Jellyfin web (servuje ČSFD plugin na /Csfd/Web/wholphinix.js, načíta ho JavaScript Injector).
 *
 * Platí vo všetkých klientoch s Jellyfin webom: Jellyfin Media Player, prehliadač, oficiálna appka v mobile/tablete.
 * Na jednom zariadení ho vypneš v konzole: localStorage.setItem('wholphinix-theme', 'off') (removeItem = znova zapnúť).
 *
 * Pridáva: tmavú tému s ČSFD červenou, ČSFD % na kartách, ČSFD hodnotenie a zaujímavosti v detaile,
 * riadky TV tipy dňa / Rebríčky ČSFD / Chcem vidieť na domovskej stránke, deň a dátum nad hodinami.
 */
(function () {
    'use strict';

    if (window.__wholphinix) return;
    window.__wholphinix = true;

    const override = (() => { try { return localStorage.getItem('wholphinix-theme'); } catch (e) { return null; } })();
    if (override === 'off') return;

    const RED = '#ba0305';
    const DARK_RED = '#8a0f12';

    // ---------------------------------------------------------------- téma
    const css = `
html.wholphinix:not(.transparentDocument), html.wholphinix:not(.transparentDocument) body,
.wholphinix:not(.transparentDocument) .backgroundContainer:not(.backgroundContainer-transparent) { background-color: #0b0b0d !important; }
/* Pri prehrávaní musí byť stránka priehľadná: JMP kreslí video (mpv) POD webovú vrstvu */
html.wholphinix.transparentDocument, html.wholphinix.transparentDocument body,
.wholphinix .backgroundContainer-transparent:not(.withBackdrop) { background: none !important; background-color: transparent !important; }
.wholphinix { --wx-red: ${RED}; --wx-dark-red: ${DARK_RED}; }
.wholphinix .skinHeader, .wholphinix .skinHeader.semiTransparent { background: linear-gradient(#0b0b0dee, #0b0b0d00) !important; backdrop-filter: none !important; }
.wholphinix .mainDrawer { background: #111114 !important; }
.wholphinix .navMenuOption-selected, .wholphinix .emby-tab-button-active { color: #fff !important; background: ${RED}33 !important; }
.wholphinix .emby-tab-button-active::after, .wholphinix .emby-tab-button:focus::after { background: ${RED} !important; }
.wholphinix .button-submit, .wholphinix .btnPlay.detailButton, .wholphinix .emby-button.raised.button-submit { background: ${RED} !important; color: #fff !important; }
.wholphinix .cardScalable, .wholphinix .cardImageContainer, .wholphinix .cardOverlayContainer { border-radius: 12px !important; overflow: hidden; }
.wholphinix .cardBox { border-radius: 12px !important; transition: transform .15s ease, box-shadow .15s ease; }
.wholphinix .card:hover .cardBox, .wholphinix .card:focus .cardBox { transform: scale(1.04); box-shadow: 0 6px 22px #000c, 0 0 0 2px #fff; }
.wholphinix .cardText { color: #ddd; }
.wholphinix .cardText-secondary { color: #999 !important; }
.wholphinix .sectionTitle { font-weight: 600; letter-spacing: .2px; }
.wholphinix .backdropImage { filter: brightness(.45) !important; }
.wholphinix .mediaInfoItem, .wholphinix .mediaInfoText, .wholphinix .itemMiscInfo .mediaInfoItem.mediaInfoText {
  background: ${DARK_RED} !important; color: #fff !important; border-radius: 6px; padding: .15em .55em !important; }
.wholphinix .itemMiscInfo-primary .mediaInfoItem { background: transparent !important; padding: 0 !important; }
.wholphinix .starRatingContainer, .wholphinix .mediaInfoCriticRating { display: none !important; }

.wx-badge { position: absolute; top: .45em; left: .45em; z-index: 5; padding: .12em .5em; border-radius: 6px;
  font: 700 .85em/1.4 system-ui, sans-serif; color: #fff; box-shadow: 0 1px 4px #000a; pointer-events: none; }
.wx-good { background: ${RED}; } .wx-mid { background: #535353; } .wx-bad { background: #1d1d1d; }
.wx-rank { left: auto; right: .45em; background: #000c; }

.wx-detail { margin: 1.2em 0; max-width: 60em; }
.wx-rating { display: inline-flex; align-items: baseline; gap: .5em; font: 800 1.6em system-ui, sans-serif; padding: .15em .6em;
  border-radius: 8px; color: #fff; margin-bottom: .6em; }
.wx-rating small { font-size: .5em; font-weight: 500; opacity: .85; }
.wx-crew { color: #ccc; margin: .25em 0; } .wx-crew b { color: #fff; font-weight: 600; }
.wx-trivia { margin: .9em 0 0; padding: 0; list-style: none; }
.wx-trivia li { margin: 0 0 .6em; padding: .55em .8em; background: #ffffff0d; border-left: 3px solid ${RED}; border-radius: 0 8px 8px 0;
  color: #ddd; line-height: 1.45; }
.wx-trivia-title { margin: 1em 0 .2em; font-weight: 600; color: #fff; }

.wx-section { margin: 0 0 1.4em; }
.wx-section .sectionTitle { margin-bottom: .4em; }
.wx-row { display: flex; gap: 1.1em; overflow-x: auto; overflow-y: hidden; padding-top: .6em; padding-bottom: 1em; scrollbar-width: thin; }
.wx-card { display: block; flex: 0 0 auto; width: clamp(8.5em, 8.6vw, 15em); text-decoration: none; color: #ddd; cursor: pointer; }
/* padding-top miesto aspect-ratio: JMP beží na starom QtWebEngine (Chromium 87), aspect-ratio nepozná */
.wx-card .wx-poster { position: relative; height: 0; padding-top: 150%; border-radius: 12px; background: #1a1a1d center/cover no-repeat;
  transition: transform .15s ease, box-shadow .15s ease; }
.wx-card:hover .wx-poster, .wx-card:focus .wx-poster { transform: scale(1.04); box-shadow: 0 6px 22px #000c, 0 0 0 2px #fff; }
.wx-card.wx-missing .wx-poster { box-shadow: 0 0 0 3px ${RED}; }
.wx-card .wx-title { margin-top: .45em; font-size: .9em; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
.wx-card .wx-sub { font-size: .78em; color: #999; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }

.wx-date { text-align: right; color: #ddd; pointer-events: none; margin: 0 .9em 0 .6em; white-space: nowrap; align-self: center;
  font: 500 .8em/1.2 system-ui, sans-serif; }
.wx-date.wx-floating { position: fixed; top: .35em; right: 1.2em; z-index: 1001; text-shadow: 0 1px 3px #000; }
.wx-date b { display: block; font-size: 1.45em; font-weight: 600; color: #fff; }
@media (max-width: 760px) { .wx-date { display: none; } .wx-card { width: 7.2em; } .wx-section h2 { font-size: 1.15em; } }
.wholphinix .videoPlayerContainer ~ .wx-date, .wholphinix.wx-playing .wx-date { display: none; }
`;
    document.documentElement.classList.add('wholphinix');
    const style = document.createElement('style');
    style.id = 'wholphinix-style';
    style.textContent = css;
    document.head.appendChild(style);

    // ---------------------------------------------------------------- API
    const api = () => window.ApiClient;
    const ready = () => api() && api().accessToken && api().accessToken() && api().getCurrentUserId && api().getCurrentUserId();
    const url = (path) => api().getUrl(path.replace(/^\//, ''));
    async function get(path) {
        const r = await fetch(url(path), { headers: { Authorization: `MediaBrowser Token="${api().accessToken()}"` } });
        if (!r.ok) throw new Error(`${path}: HTTP ${r.status}`);
        return r.json();
    }
    const cache = new Map();
    function cached(key, ttlMs, fn) {
        const hit = cache.get(key);
        if (hit && Date.now() - hit.at < ttlMs) return hit.value;
        const value = fn().catch((e) => { cache.delete(key); throw e; });
        cache.set(key, { at: Date.now(), value });
        return value;
    }
    const esc = (s) => String(s ?? '').replace(/[&<>"]/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));
    const ratingClass = (pct) => (pct >= 70 ? 'wx-good' : pct >= 30 ? 'wx-mid' : 'wx-bad');
    const percent = (item) => (item && item.CommunityRating != null ? Math.round(item.CommunityRating * 10) : null);
    const csfdId = (item) => item && item.ProviderIds && (item.ProviderIds.Csfd || item.ProviderIds.csfd);
    const ranks = () => cached('ranks', 6 * 3600e3, () => get('/Csfd/Ranks'));

    // ---------------------------------------------------------------- ČSFD % na kartách
    const pending = new Set();
    let batchTimer = null;
    const itemInfo = new Map(); // id → {pct, csfd}

    function scanCards(root) {
        root.querySelectorAll('.card[data-id]:not([data-wx])').forEach((card) => {
            const type = card.getAttribute('data-type');
            if (type && type !== 'Movie' && type !== 'Series') { card.setAttribute('data-wx', '-'); return; }
            card.setAttribute('data-wx', '1');
            const id = card.getAttribute('data-id');
            if (itemInfo.has(id)) decorate(card, itemInfo.get(id)); else pending.add(id);
        });
        if (pending.size && !batchTimer) batchTimer = setTimeout(flushCards, 150);
    }

    async function flushCards() {
        batchTimer = null;
        const ids = [...pending].slice(0, 60);
        ids.forEach((id) => pending.delete(id));
        if (pending.size) batchTimer = setTimeout(flushCards, 150);
        try {
            const [res, rankMap] = await Promise.all([
                get(`/Items?userId=${api().getCurrentUserId()}&ids=${ids.join(',')}&fields=ProviderIds&enableImages=false`),
                ranks().catch(() => ({})),
            ]);
            for (const item of res.Items || []) {
                const c = csfdId(item);
                itemInfo.set(item.Id, { pct: percent(item), rank: c ? rankMap[c] : undefined });
            }
            ids.forEach((id) => {
                document.querySelectorAll(`.card[data-id="${id}"]`).forEach((card) => decorate(card, itemInfo.get(id)));
            });
        } catch (e) {
            console.warn('[wholphinix]', e);
        }
    }

    function decorate(card, info) {
        if (!info) return;
        const box = card.querySelector('.cardScalable') || card.querySelector('.cardImageContainer');
        if (!box || box.querySelector('.wx-badge')) return;
        if (info.pct != null) box.insertAdjacentHTML('beforeend', `<span class="wx-badge ${ratingClass(info.pct)}">${info.pct} %</span>`);
        if (info.rank) box.insertAdjacentHTML('beforeend', `<span class="wx-badge wx-rank">#${info.rank}</span>`);
    }

    // ---------------------------------------------------------------- detail
    let detailDoneFor = null;

    function currentDetailId() {
        const m = /[#?&]id=([0-9a-f-]{32,36})/i.exec(location.hash + location.search);
        return /details/i.test(location.hash + location.pathname) && m ? m[1] : null;
    }

    async function decorateDetail() {
        const id = currentDetailId();
        if (!id || id === detailDoneFor) return;
        const page = document.querySelector('.itemDetailPage:not(.hide)') || document.querySelector('#itemDetailPage');
        const anchor = page && (page.querySelector('.overview-container') || page.querySelector('.itemOverview') ||
            page.querySelector('.detailPageWrapperContainer .overview') || page.querySelector('.detailPagePrimaryContent'));
        if (!anchor) return;
        detailDoneFor = id;
        page.querySelectorAll('.wx-detail').forEach((n) => n.remove());
        try {
            const item = await get(`/Users/${api().getCurrentUserId()}/Items/${id}`);
            if (item.Type !== 'Movie' && item.Type !== 'Series') return;
            const pct = percent(item);
            const c = csfdId(item);
            const rankMap = await ranks().catch(() => ({}));
            const people = item.People || [];
            const directors = people.filter((p) => p.Type === 'Director').slice(0, 2).map((p) => p.Name);
            const actors = people.filter((p) => p.Type === 'Actor').slice(0, 4).map((p) => p.Name);
            const box = document.createElement('div');
            box.className = 'wx-detail';
            box.innerHTML =
                (pct != null
                    ? `<div class="wx-rating ${ratingClass(pct)}">${pct} %<small>ČSFD${c && rankMap[c] ? ` · ${rankMap[c]}. v rebríčku` : ''}</small></div>`
                    : '') +
                (directors.length ? `<div class="wx-crew"><b>Réžia:</b> ${esc(directors.join(', '))}</div>` : '') +
                (actors.length ? `<div class="wx-crew"><b>Hrajú:</b> ${esc(actors.join(', '))}</div>` : '');
            anchor.insertAdjacentElement('afterend', box);
            if (c) {
                const trivia = await cached(`trivia:${c}`, 3600e3, () => get(`/Csfd/Trivia/${c}?limit=4`));
                if (trivia && trivia.length && detailDoneFor === id) {
                    box.insertAdjacentHTML('beforeend',
                        `<div class="wx-trivia-title">Zaujímavosti</div><ul class="wx-trivia">${trivia.map((t) => `<li>${esc(t)}</li>`).join('')}</ul>`);
                }
            }
        } catch (e) {
            console.warn('[wholphinix] detail', e);
            detailDoneFor = null;
        }
    }

    // ---------------------------------------------------------------- domovská stránka
    function posterUrl(entry) {
        if (entry.ItemId) return url(`/Items/${entry.ItemId}/Images/Primary?maxHeight=420&quality=90`);
        return entry.Poster || entry.Thumbnail || entry.Photo || '';
    }

    function cardHtml(entry, sub) {
        const pct = entry.RatingPercent;
        const href = entry.ItemId ? `#/details?id=${entry.ItemId}&serverId=${api().serverId()}` : null;
        const inner =
            `<div class="wx-poster" style="background-image:url('${esc(posterUrl(entry))}')">` +
            (pct != null ? `<span class="wx-badge ${ratingClass(pct)}">${pct} %</span>` : '') + '</div>' +
            `<div class="wx-title">${esc(entry.Title)}${entry.Year ? ` (${entry.Year})` : ''}</div>` +
            `<div class="wx-sub">${esc(sub || '')}</div>`;
        return href
            ? `<a class="wx-card" href="${href}" title="${esc(entry.Title)}">${inner}</a>`
            : `<div class="wx-card wx-missing" title="${esc(entry.Title)} – nie je v knižnici">${inner}</div>`;
    }

    function section(id, title, cards) {
        if (!cards.length) return '';
        return `<div class="wx-section verticalSection" data-wx-section="${id}"><h2 class="sectionTitle sectionTitle-cards padded-left">${esc(title)}</h2><div class="wx-row padded-left padded-right">${cards.join('')}</div></div>`;
    }

    async function topRanked() {
        const rankMap = await ranks();
        const res = await get(`/Items?userId=${api().getCurrentUserId()}&recursive=true&includeItemTypes=Movie,Series&fields=ProviderIds&enableImages=false`);
        return (res.Items || [])
            .map((i) => ({ item: i, rank: rankMap[csfdId(i)] }))
            .filter((x) => x.rank)
            .sort((a, b) => a.rank - b.rank)
            .slice(0, 25)
            .map(({ item, rank }) => ({ ItemId: item.Id, Title: item.Name, Year: item.ProductionYear, RatingPercent: percent(item), rank,
                kind: item.Type === 'Series' ? 'seriál' : 'film' }));
    }

    let homeBuilding = false;
    async function decorateHome() {
        const container = document.querySelector('.homePage:not(.hide) .homeSectionsContainer, .homePage:not(.hide) .sections');
        if (!container || container.querySelector('[data-wx-section]') || homeBuilding) return;
        homeBuilding = true;
        try {
            const [tips, top, wish] = await Promise.all([
                cached('tips', 30 * 60e3, () => get('/Csfd/TvTips?limit=12&missing=4')).catch(() => []),
                cached('top', 6 * 3600e3, topRanked).catch(() => []),
                cached('wish', 30 * 60e3, () => get('/Csfd/Watchlist?limit=20&missing=0')).catch(() => []),
            ]);
            if (container.querySelector('[data-wx-section]')) return;
            const html =
                section('tips', 'TV tipy dňa', tips.map((t) => cardHtml(t, [t.Time, t.Channel].filter(Boolean).join(' · ')))) +
                section('wish', 'Chcem vidieť', wish.map((t) => cardHtml(t, ''))) +
                section('top', 'Rebríčky ČSFD', top.map((t) => cardHtml(t, `${t.rank}. ${t.kind}`)));
            container.insertAdjacentHTML('afterbegin', html);
        } catch (e) {
            console.warn('[wholphinix] home', e);
        } finally {
            homeBuilding = false;
        }
    }

    // ---------------------------------------------------------------- deň a dátum nad hodinami
    const dateBox = document.createElement('div');
    dateBox.className = 'wx-date';
    function placeClock() {
        // V hlavičke vedľa ikon (nič neprekrýva); bez hlavičky plávajúce vpravo hore
        const header = document.querySelector('.skinHeader .headerRight');
        if (header) {
            if (dateBox.parentNode !== header) { dateBox.classList.remove('wx-floating'); header.insertBefore(dateBox, header.firstChild); }
        } else if (!dateBox.parentNode) {
            dateBox.classList.add('wx-floating');
            document.body.appendChild(dateBox);
        }
    }
    function tickClock() {
        placeClock();
        const now = new Date();
        const day = now.toLocaleDateString('sk-SK', { weekday: 'long' });
        const date = now.toLocaleDateString('sk-SK', { day: 'numeric', month: 'numeric', year: 'numeric' });
        const time = now.toLocaleTimeString('sk-SK', { hour: '2-digit', minute: '2-digit' });
        dateBox.innerHTML = `${esc(day)} ${esc(date)}<b>${esc(time)}</b>`;
        document.documentElement.classList.toggle('wx-playing', !!document.querySelector('.videoPlayerContainer:not(.hide)'));
    }
    tickClock();
    setInterval(tickClock, 15e3);

    // ---------------------------------------------------------------- spúšťanie
    let scheduled = false;
    function run() {
        scheduled = false;
        if (!ready()) return;
        placeClock();
        scanCards(document);
        decorateDetail();
        decorateHome();
    }
    function schedule() {
        if (!scheduled) { scheduled = true; setTimeout(run, 120); }
    }
    new MutationObserver(schedule).observe(document.body, { childList: true, subtree: true });
    window.addEventListener('hashchange', () => { detailDoneFor = null; schedule(); });
    window.addEventListener('popstate', () => { detailDoneFor = null; schedule(); });
    schedule();
})();
