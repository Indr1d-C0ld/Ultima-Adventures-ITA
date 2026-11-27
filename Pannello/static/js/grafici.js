/* Grafici su canvas, senza librerie: linee nel tempo e barre. */
"use strict";
const Grafici = (() => {
  const COL = { griglia: "#2c251d", testo: "#8f826f", asse: "#3a3127" };

  function prepara(box) {
    let cv = box.querySelector("canvas"), tip = box.querySelector(".tip");
    if (!cv) { cv = document.createElement("canvas"); box.appendChild(cv); }
    if (!tip) { tip = document.createElement("div"); tip.className = "tip"; box.appendChild(tip); }
    const dpr = window.devicePixelRatio || 1, w = box.clientWidth, h = box.clientHeight;
    cv.width = w * dpr; cv.height = h * dpr;
    const ctx = cv.getContext("2d"); ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
    ctx.font = "11px system-ui, sans-serif";
    return { cv, ctx, w, h, tip };
  }

  function arrotonda(max) {
    if (max <= 0) return 1;
    const p = Math.pow(10, Math.floor(Math.log10(max))), n = max / p;
    return (n <= 1 ? 1 : n <= 2 ? 2 : n <= 5 ? 5 : 10) * p;
  }

  function fmtOra(ts, span) {
    const d = new Date(ts * 1000);
    if (span > 3 * 86400) return d.toLocaleDateString("it-IT", { day: "2-digit", month: "2-digit" });
    return d.toLocaleTimeString("it-IT", { hour: "2-digit", minute: "2-digit" });
  }

  /* serie: [{nome, colore, punti:[[ts, valore]], unita}] */
  function linee(box, serie, opz = {}) {
    const { cv, ctx, w, h, tip } = prepara(box);
    const m = { l: 44, r: 12, t: 10, b: 24 };
    const tutti = serie.flatMap(s => s.punti);
    if (!tutti.length) { ctx.fillStyle = COL.testo; ctx.fillText("Nessun dato nel periodo", w / 2 - 60, h / 2); return; }
    const x0 = Math.min(...tutti.map(p => p[0])), x1 = Math.max(...tutti.map(p => p[0])) || x0 + 1;
    let ymax = arrotonda(opz.max ?? Math.max(1, ...tutti.map(p => p[1] || 0)) * 1.1);
    if (opz.intero) ymax = Math.max(4, Math.ceil(ymax / 4) * 4);
    const X = t => m.l + (t - x0) / Math.max(1, x1 - x0) * (w - m.l - m.r);
    const Y = v => h - m.b - (v / ymax) * (h - m.t - m.b);
    ctx.strokeStyle = COL.griglia; ctx.fillStyle = COL.testo; ctx.lineWidth = 1;
    for (let i = 0; i <= 4; i++) {
      const v = ymax * i / 4, y = Y(v);
      ctx.beginPath(); ctx.moveTo(m.l, y); ctx.lineTo(w - m.r, y); ctx.stroke();
      ctx.fillText(opz.fmt ? opz.fmt(v) : (Math.round(v * 10) / 10).toString(), 4, y + 4);
    }
    const nT = Math.max(2, Math.floor((w - m.l) / 90));
    for (let i = 0; i <= nT; i++) {
      const t = x0 + (x1 - x0) * i / nT, x = X(t), s = fmtOra(t, x1 - x0);
      ctx.fillText(s, Math.min(w - ctx.measureText(s).width - 2, Math.max(m.l, x - 16)), h - 6);
    }
    for (const s of serie) {
      if (!s.punti.length) continue;
      ctx.strokeStyle = s.colore; ctx.lineWidth = 2; ctx.lineJoin = "round";
      ctx.beginPath();
      s.punti.forEach((p, i) => { const x = X(p[0]), y = Y(p[1] || 0); i ? ctx.lineTo(x, y) : ctx.moveTo(x, y); });
      ctx.stroke();
      if (s.riempi) {
        ctx.lineTo(X(s.punti[s.punti.length - 1][0]), Y(0)); ctx.lineTo(X(s.punti[0][0]), Y(0)); ctx.closePath();
        const g = ctx.createLinearGradient(0, m.t, 0, h - m.b); g.addColorStop(0, s.colore + "55"); g.addColorStop(1, s.colore + "05");
        ctx.fillStyle = g; ctx.fill();
      }
    }
    cv.onmousemove = ev => {
      const r = cv.getBoundingClientRect(), mx = ev.clientX - r.left;
      const t = x0 + (mx - m.l) / (w - m.l - m.r) * (x1 - x0);
      let righe = [];
      for (const s of serie) {
        let best = null;
        for (const p of s.punti) if (!best || Math.abs(p[0] - t) < Math.abs(best[0] - t)) best = p;
        if (best) righe.push(`<span style="color:${s.colore}">●</span> ${s.nome}: <b>${opz.fmt ? opz.fmt(best[1]) : best[1]}</b>${s.unita || ""}`);
      }
      tip.innerHTML = new Date(t * 1000).toLocaleString("it-IT", { dateStyle: "short", timeStyle: "short" }) + "<br>" + righe.join("<br>");
      tip.style.display = "block";
      tip.style.left = Math.min(w - tip.offsetWidth - 4, mx + 12) + "px"; tip.style.top = "8px";
    };
    cv.onmouseleave = () => { tip.style.display = "none"; };
  }

  /* barre: [{etichetta, valore, colore?}] */
  function barre(box, dati, opz = {}) {
    const { cv, ctx, w, h, tip } = prepara(box);
    if (!dati.length) { ctx.fillStyle = COL.testo; ctx.fillText("Nessun dato", w / 2 - 30, h / 2); return; }
    // etichette ruotate di 45°: il margine sotto segue la più lunga (fino a 130 px)
    const lungh = opz.ruota ? Math.max(...dati.map(d => ctx.measureText(String(d.etichetta)).width)) : 0;
    const m = { l: 36, r: 8, t: 8, b: opz.ruota ? Math.min(130, Math.round(lungh * 0.72) + 14) : 22 };
    const max = arrotonda(Math.max(1, ...dati.map(d => d.valore)) * 1.05);
    const bw = (w - m.l - m.r) / dati.length;
    ctx.fillStyle = COL.testo; ctx.strokeStyle = COL.griglia;
    for (let i = 0; i <= 4; i++) {
      const v = max * i / 4, y = h - m.b - v / max * (h - m.t - m.b);
      ctx.beginPath(); ctx.moveTo(m.l, y); ctx.lineTo(w - m.r, y); ctx.stroke();
      ctx.fillText(Math.round(v).toString(), 2, y + 4);
    }
    dati.forEach((d, i) => {
      const bh = d.valore / max * (h - m.t - m.b), x = m.l + i * bw + bw * .15, y = h - m.b - bh;
      ctx.fillStyle = d.colore || opz.colore || "#e0a84f";
      ctx.fillRect(x, y, bw * .7, bh);
      ctx.fillStyle = COL.testo;
      if (opz.ruota) { ctx.save(); ctx.translate(x + bw * .35, h - m.b + 6); ctx.rotate(-Math.PI / 4); ctx.textAlign = "right"; ctx.fillText(d.etichetta, 0, 0); ctx.restore(); }
      else if (dati.length <= 31 || i % Math.ceil(dati.length / 24) === 0) { const s = String(d.etichetta); ctx.fillText(s, x + bw * .35 - ctx.measureText(s).width / 2, h - 6); }
    });
    cv.onmousemove = ev => {
      const r = cv.getBoundingClientRect(), i = Math.floor((ev.clientX - r.left - m.l) / bw);
      if (i < 0 || i >= dati.length) { tip.style.display = "none"; return; }
      tip.innerHTML = `${dati[i].etichetta}: <b>${dati[i].valore}</b>`;
      tip.style.display = "block"; tip.style.left = Math.min(w - 120, ev.clientX - r.left + 10) + "px"; tip.style.top = "6px";
    };
    cv.onmouseleave = () => { tip.style.display = "none"; };
  }

  return { linee, barre };
})();
