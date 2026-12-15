/* Visualizzatore della mappa a tasselli (stile Google Maps) per le terre di Ultima Adventures. */
"use strict";
const Mappa = (() => {
  const TILE = 256;
  let cv, ctx, info = null, s = 1, cx = 0, cy = 0;           // s = pixel di schermo per casella; (cx, cy) = centro in caselle
  const cache = new Map();                                    // url -> Image
  let marcatori = [], luoghi = [], oggetti = [], pin = [], evid = null, pinSel = null, tipiPin = {}, nascosti = new Set();
  let livelli = { giocatori: true, luoghi: false, case: false, griglia: false, segnaposti: true };
  let suClick = null, suMarcatore = null, suMovimento = null, suMenu = null, suPin = null, mirino = false;
  let disegnoProgrammato = false, tocco = false;


  function init(canvas, opz = {}) {
    cv = canvas; ctx = cv.getContext("2d");
    suClick = opz.suClick; suMarcatore = opz.suMarcatore; suMovimento = opz.suMovimento; suMenu = opz.suMenu; suPin = opz.suPin;
    tipiPin = opz.tipiPin || {};
    new ResizeObserver(() => ridisegna()).observe(cv);
    const punti = new Map(); let trascina = null, mosso = false, pinch = null, lungo = null;
    const menu = (e) => {
      if (!suMenu || !info) return;
      const r = cv.getBoundingClientRect(), w = schermoAMondo(e.clientX - r.left, e.clientY - r.top);
      suMenu({ x: Math.round(w.x), y: Math.round(w.y) }, e.clientX, e.clientY);
    };
    cv.addEventListener("contextmenu", e => { e.preventDefault(); menu(e); });
    cv.addEventListener("pointerdown", e => {
      if (e.button === 2) return;
      cv.setPointerCapture(e.pointerId); punti.set(e.pointerId, [e.clientX, e.clientY]); mosso = false;
      clearTimeout(lungo);
      if (e.pointerType === "touch" && punti.size === 1) { const c = { clientX: e.clientX, clientY: e.clientY }; lungo = setTimeout(() => { if (!mosso) { mosso = true; menu(c); } }, 650); }
      tocco = e.pointerType === "touch";
      if (punti.size === 1) trascina = { x: e.clientX, y: e.clientY, cx, cy };
      if (punti.size === 2) { const [a, b] = [...punti.values()]; pinch = { d: Math.hypot(a[0] - b[0], a[1] - b[1]), s }; trascina = null; mosso = true; clearTimeout(lungo); }
      if (!mirino) cv.classList.add("trascina");
    });
    cv.addEventListener("pointermove", e => {
      const r = cv.getBoundingClientRect();
      if (suMovimento && info) { const w = schermoAMondo(e.clientX - r.left, e.clientY - r.top); suMovimento(w); }
      if (!punti.has(e.pointerId)) return;
      punti.set(e.pointerId, [e.clientX, e.clientY]);
      if (punti.size === 2 && pinch) {
        const [a, b] = [...punti.values()], d = Math.hypot(a[0] - b[0], a[1] - b[1]);
        zoomA(pinch.s * d / pinch.d, (a[0] + b[0]) / 2 - r.left, (a[1] + b[1]) / 2 - r.top); mosso = true; return;
      }
      if (trascina) {
        const dx = e.clientX - trascina.x, dy = e.clientY - trascina.y;
        if (Math.abs(dx) + Math.abs(dy) > (tocco ? 10 : 3)) mosso = true;   // un dito trema: soglia più alta per i tocchi
        else if (!mosso) return;                                            // tocco breve: la mappa non si sposta
        cx = trascina.cx - dx / s; cy = trascina.cy - dy / s; limita(); ridisegna();
      }
    });
    const fine = e => {
      clearTimeout(lungo);
      if (!punti.has(e.pointerId)) return;
      const r = cv.getBoundingClientRect();
      if (punti.size === 1 && !mosso && info) clic(e.clientX - r.left, e.clientY - r.top);
      punti.delete(e.pointerId); if (punti.size < 2) pinch = null;
      // fine del pizzico con un dito ancora giù: si riparte da dove è ora, altrimenti la mappa salta
      if (punti.size === 1) { const [p] = [...punti.values()]; trascina = { x: p[0], y: p[1], cx, cy }; }
      if (punti.size === 0) { trascina = null; cv.classList.remove("trascina"); }
    };
    cv.addEventListener("pointerup", fine); cv.addEventListener("pointercancel", fine);
    cv.addEventListener("wheel", e => {
      e.preventDefault(); const r = cv.getBoundingClientRect();
      zoomA(s * (e.deltaY < 0 ? 1.25 : 0.8), e.clientX - r.left, e.clientY - r.top);
    }, { passive: false });
    cv.addEventListener("dblclick", e => { const r = cv.getBoundingClientRect(); zoomA(s * 2, e.clientX - r.left, e.clientY - r.top); });
  }

  const W = () => cv.clientWidth, H = () => cv.clientHeight;
  const sMin = () => info ? Math.min(W() / info.larghezza, H() / info.altezza) * 0.9 : 0.1;
  const sMax = 8;
  function limita() {
    if (!info) return;
    s = Math.max(sMin(), Math.min(sMax, s));
    cx = Math.max(0, Math.min(info.larghezza, cx)); cy = Math.max(0, Math.min(info.altezza, cy));
  }
  function schermoAMondo(x, y) { return { x: cx + (x - W() / 2) / s, y: cy + (y - H() / 2) / s }; }
  function mondoASchermo(x, y) { return { x: (x - cx) * s + W() / 2, y: (y - cy) * s + H() / 2 }; }
  function zoomA(nuova, px, py) {
    const prima = schermoAMondo(px, py); s = nuova; limita();
    const dopo = schermoAMondo(px, py); cx += prima.x - dopo.x; cy += prima.y - dopo.y; limita(); ridisegna();
  }

  function imposta(nuovaInfo) {
    info = nuovaInfo; adatta();
  }
  function adatta() { if (!info) return; s = sMin(); cx = info.larghezza / 2; cy = info.altezza / 2; ridisegna(); }
  function centra(x, y, scala) { cx = x; cy = y; if (scala) s = scala; limita(); ridisegna(); }

  function tassello(z, tx, ty) {
    const url = `mappe/${info.id}/${z}/${tx}_${ty}.png`;
    let im = cache.get(url);
    if (!im) {
      im = new Image(); im.decoding = "async"; im.onload = () => ridisegna(); im.onerror = () => { im.rotto = true; };
      im.src = url; cache.set(url, im);
      if (cache.size > 900) { const k = cache.keys().next().value; cache.delete(k); }
    }
    return im;
  }

  function ridisegna() {
    if (disegnoProgrammato) return;
    disegnoProgrammato = true;
    requestAnimationFrame(() => { disegnoProgrammato = false; disegna(); });
  }

  function disegna() {
    if (!cv) return;
    const dpr = window.devicePixelRatio || 1, w = W(), h = H();
    if (cv.width !== Math.round(w * dpr) || cv.height !== Math.round(h * dpr)) { cv.width = Math.round(w * dpr); cv.height = Math.round(h * dpr); }
    ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
    ctx.fillStyle = "#000"; ctx.fillRect(0, 0, w, h);
    if (!info) return;
    const zn = info.zoom_nativo;
    const z = Math.max(0, Math.min(zn, zn + Math.ceil(Math.log2(s) - 1e-6)));
    const f = Math.pow(2, zn - z);                       // caselle per pixel del tassello
    const mondoT = TILE * f;                             // caselle coperte da un tassello
    const a = schermoAMondo(0, 0), b = schermoAMondo(w, h);
    const nx = Math.ceil(info.larghezza / mondoT), ny = Math.ceil(info.altezza / mondoT);
    ctx.imageSmoothingEnabled = s * f < 1.5;
    for (let ty = Math.max(0, Math.floor(a.y / mondoT)); ty <= Math.min(ny - 1, Math.floor(b.y / mondoT)); ty++)
      for (let tx = Math.max(0, Math.floor(a.x / mondoT)); tx <= Math.min(nx - 1, Math.floor(b.x / mondoT)); tx++) {
        const p = mondoASchermo(tx * mondoT, ty * mondoT), lato = mondoT * s;
        const im = tassello(z, tx, ty);
        if (im.complete && !im.rotto && im.naturalWidth) { ctx.drawImage(im, p.x, p.y, lato + 0.6, lato + 0.6); continue; }
        // in attesa: usa il tassello del livello inferiore già caricato, se c'è
        for (let zz = z - 1, k = 2; zz >= 0; zz--, k *= 2) {
          const px = Math.floor(tx / k), py = Math.floor(ty / k), pim = cache.get(`mappe/${info.id}/${zz}/${px}_${py}.png`);
          if (pim && pim.complete && pim.naturalWidth) {
            const sub = TILE / k; ctx.drawImage(pim, (tx % k) * sub, (ty % k) * sub, sub, sub, p.x, p.y, lato + 0.6, lato + 0.6); break;
          }
        }
      }
    // griglia
    if (livelli.griglia) {
      const passo = s > 2 ? 64 : s > 0.6 ? 256 : 1024;
      ctx.strokeStyle = "rgba(255,255,255,.12)"; ctx.fillStyle = "rgba(255,255,255,.45)"; ctx.lineWidth = 1; ctx.font = "10px monospace";
      for (let x = Math.ceil(a.x / passo) * passo; x < b.x; x += passo) { const p = mondoASchermo(x, 0); ctx.beginPath(); ctx.moveTo(p.x, 0); ctx.lineTo(p.x, h); ctx.stroke(); ctx.fillText(x, p.x + 3, 12); }
      for (let y = Math.ceil(a.y / passo) * passo; y < b.y; y += passo) { const p = mondoASchermo(0, y); ctx.beginPath(); ctx.moveTo(0, p.y); ctx.lineTo(w, p.y); ctx.stroke(); ctx.fillText(y, 3, p.y - 3); }
    }
    // case e barche
    if (livelli.case) for (const o of oggetti) {
      const p = mondoASchermo(o.x, o.y); if (p.x < -10 || p.y < -10 || p.x > w + 10 || p.y > h + 10) continue;
      ctx.fillStyle = o.tipo === "casa" ? "#e0a84f" : "#6aa8e8"; ctx.strokeStyle = "#000";
      ctx.beginPath(); ctx.rect(p.x - 4, p.y - 4, 8, 8); ctx.fill(); ctx.stroke();
    }
    // luoghi
    if (livelli.luoghi && s >= 0.25) {
      ctx.font = "600 12px system-ui, sans-serif"; ctx.textAlign = "center";
      for (const l of luoghi) {
        const p = mondoASchermo(l.x, l.y); if (p.x < -60 || p.y < -20 || p.x > w + 60 || p.y > h + 20) continue;
        ctx.lineWidth = 3; ctx.strokeStyle = "rgba(0,0,0,.85)"; ctx.strokeText(l.nome, p.x, p.y);
        ctx.fillStyle = "#f3e6cf"; ctx.fillText(l.nome, p.x, p.y);
      }
      ctx.textAlign = "start";
    }
    // segnaposti e aree
    if (livelli.segnaposti) {
      const vis = pin.filter(q => !nascosti.has(q.tipo));
      for (const q of vis) if (q.raggio > 0) {
        const t = tipiPin[q.tipo] || {}, p = mondoASchermo(q.x, q.y), r = q.raggio * s;
        if (p.x + r < 0 || p.y + r < 0 || p.x - r > w || p.y - r > h || r < 2) continue;
        ctx.beginPath(); ctx.arc(p.x, p.y, r, 0, Math.PI * 2);
        ctx.fillStyle = (t.colore || "#e0a84f") + "22"; ctx.fill();
        ctx.setLineDash([6, 4]); ctx.lineWidth = 2; ctx.strokeStyle = (t.colore || "#e0a84f") + "cc"; ctx.stroke(); ctx.setLineDash([]);
      }
      for (const q of vis) {
        const p = mondoASchermo(q.x, q.y); if (p.x < -40 || p.y < -10 || p.x > w + 40 || p.y > h + 40) continue;
        disegnaPin(p.x, p.y, tipiPin[q.tipo] || {}, pinSel === q.id);
        if (s >= 0.6 || pinSel === q.id) {
          ctx.font = "600 12px system-ui, sans-serif"; ctx.textAlign = "center"; ctx.lineWidth = 3; ctx.strokeStyle = "rgba(0,0,0,.9)";
          ctx.strokeText(q.titolo, p.x, p.y + 15); ctx.fillStyle = "#fff4dc"; ctx.fillText(q.titolo, p.x, p.y + 15); ctx.textAlign = "start";
        }
      }
    }
    // giocatori
    if (livelli.giocatori) for (const m of marcatori) {
      const p = mondoASchermo(m.x, m.y); if (p.x < -20 || p.y < -20 || p.x > w + 20 || p.y > h + 20) continue;
      const sel = evid === m.id;
      if (m.mio) {   // personaggio dell'account collegato al pannello: alone pulsante
        const t = (Date.now() / 600) % 1;
        ctx.beginPath(); ctx.arc(p.x, p.y, 10 + t * 12, 0, Math.PI * 2); ctx.lineWidth = 2; ctx.strokeStyle = `rgba(243,199,125,${1 - t})`; ctx.stroke();
        ctx.beginPath(); ctx.arc(p.x, p.y, 11, 0, Math.PI * 2); ctx.strokeStyle = "#f3c77d"; ctx.stroke();
        animazione = true;
      }
      ctx.beginPath(); ctx.arc(p.x, p.y, sel ? 9 : 7, 0, Math.PI * 2);
      ctx.fillStyle = m.colore; ctx.fill(); ctx.lineWidth = 2.5; ctx.strokeStyle = sel ? "#fff" : "#000"; ctx.stroke();
      ctx.font = "600 12px system-ui, sans-serif"; ctx.lineWidth = 3; ctx.strokeStyle = "rgba(0,0,0,.9)";
      ctx.strokeText(m.etichetta, p.x + 13, p.y + 4); ctx.fillStyle = m.mio ? "#f3c77d" : "#fff"; ctx.fillText(m.etichetta, p.x + 13, p.y + 4);
    }
    if (animazione && cv.offsetParent && !document.hidden) setTimeout(ridisegna, 60);
    animazione = false;
  }
  let animazione = false;

  function disegnaPin(x, y, t, sel) {
    const r = sel ? 12 : 10, cy = y - r - 10;
    ctx.save();
    ctx.shadowColor = "rgba(0,0,0,.6)"; ctx.shadowBlur = 4; ctx.shadowOffsetY = 1;
    ctx.beginPath();
    ctx.moveTo(x, y);
    ctx.bezierCurveTo(x - r * 0.35, y - 6, x - r, cy + r * 0.6, x - r, cy);
    ctx.arc(x, cy, r, Math.PI, 0);
    ctx.bezierCurveTo(x + r, cy + r * 0.6, x + r * 0.35, y - 6, x, y);
    ctx.fillStyle = t.colore || "#e0a84f"; ctx.fill();
    ctx.shadowColor = "transparent";
    ctx.lineWidth = sel ? 2.5 : 1.5; ctx.strokeStyle = sel ? "#fff" : "rgba(0,0,0,.75)"; ctx.stroke();
    ctx.fillStyle = "#fff"; ctx.font = `700 ${sel ? 13 : 11}px system-ui, sans-serif`; ctx.textAlign = "center"; ctx.textBaseline = "middle";
    ctx.fillText(t.simbolo || "•", x, cy + 0.5);
    ctx.restore();
  }

  function pinSotto(x, y) {
    if (!livelli.segnaposti) return null;
    for (let i = pin.length - 1; i >= 0; i--) {
      const q = pin[i]; if (nascosti.has(q.tipo)) continue;
      const p = mondoASchermo(q.x, q.y);
      const t = tocco ? 10 : 0;     // bersagli più grandi per le dita
      if (Math.hypot(p.x - x, p.y - 20 - y) < 13 + t || Math.hypot(p.x - x, p.y - y) < 6 + t) return q;
    }
    return null;
  }

  function clic(x, y) {
    if (!mirino) { const q = pinSotto(x, y); if (q) { pinSel = q.id; evid = null; ridisegna(); if (suPin) suPin(q); return; } }
    if (livelli.giocatori && !mirino) for (const m of marcatori) {
      const p = mondoASchermo(m.x, m.y);
      if (Math.hypot(p.x - x, p.y - y) < (tocco ? 22 : 11)) { evid = m.id; pinSel = null; ridisegna(); if (suMarcatore) suMarcatore(m); return; }
    }
    const w = schermoAMondo(x, y);
    if (suClick) suClick({ x: Math.round(w.x), y: Math.round(w.y) });
  }

  return {
    init, imposta, adatta, centra, ridisegna,
    marcatori: l => { marcatori = l; ridisegna(); },
    luoghi: l => { luoghi = l; ridisegna(); },
    oggetti: l => { oggetti = l; ridisegna(); },
    segnaposti: l => { pin = l; ridisegna(); },
    selezionaPin: id => { pinSel = id; ridisegna(); },
    nascondiTipo: (t, v) => { v ? nascosti.add(t) : nascosti.delete(t); ridisegna(); },
    livello: (k, v) => { livelli[k] = v; ridisegna(); },
    evidenzia: id => { evid = id; ridisegna(); },
    mirino: v => { mirino = v; cv.classList.toggle("mirino", v); },
    zoom: f => zoomA(s * f, W() / 2, H() / 2),
    get info() { return info; }, get scala() { return s; },
  };
})();
