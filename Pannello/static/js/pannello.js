/* Pannello di amministrazione di Ultima Adventures: logica dell'interfaccia. */
"use strict";

// ============================================================================ utilità
const $ = (s, r = document) => r.querySelector(s);
const $$ = (s, r = document) => [...r.querySelectorAll(s)];
const esc = v => String(v ?? "").replace(/[&<>"']/g, c => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]));
const num = (v, d = 0) => v == null || isNaN(v) ? "—" : Number(v).toLocaleString("it-IT", { minimumFractionDigits: d, maximumFractionDigits: d });
const MB = v => v == null ? "—" : v >= 1024 ? num(v / 1024, 2) + " GB" : num(v, 0) + " MB";
const byte = b => b >= 1073741824 ? num(b / 1073741824, 2) + " GB" : b >= 1048576 ? num(b / 1048576, 1) + " MB" : num(b / 1024, 0) + " KB";
function durata(s) {
  if (s == null) return "—";
  s = Math.max(0, Math.floor(s));
  const g = Math.floor(s / 86400), o = Math.floor(s % 86400 / 3600), m = Math.floor(s % 3600 / 60);
  return g ? `${g} g ${o} h` : o ? `${o} h ${m} min` : m ? `${m} min` : `${s} s`;
}
const ore = h => h == null ? "—" : h < 1 ? Math.round(h * 60) + " min" : num(h, 1) + " h";
function data(v, soloGiorno) {
  if (!v) return "—";
  const d = typeof v === "number" ? new Date(v * 1000) : new Date(v);
  if (isNaN(d) || d.getFullYear() < 2000) return "—";
  return soloGiorno ? d.toLocaleDateString("it-IT") : d.toLocaleString("it-IT", { dateStyle: "short", timeStyle: "short" });
}
function fa(v) {
  const d = typeof v === "number" ? v * 1000 : Date.parse(v);
  if (!d || isNaN(d)) return "—";
  const s = (Date.now() - d) / 1000;
  return s < 60 ? "adesso" : s < 3600 ? `${Math.floor(s / 60)} min fa` : s < 86400 ? `${Math.floor(s / 3600)} h fa` : `${Math.floor(s / 86400)} g fa`;
}
function tra(v) {
  const s = ((typeof v === "number" ? v : Date.parse(v)) - Date.now()) / 1000;
  return isNaN(s) ? "" : s <= 0 ? "a momenti" : "tra " + durata(s);
}
const pct = (a, b) => b ? Math.max(0, Math.min(100, a / b * 100)) : 0;

const LIVELLI = ["Player", "Counselor", "GameMaster", "Seer", "Administrator", "Developer", "Owner"];
const LIVELLI_IT = { Player: "Giocatore", Counselor: "Consigliere", GameMaster: "Game Master", Seer: "Veggente", Administrator: "Amministratore", Developer: "Sviluppatore", Owner: "Proprietario" };
const livTag = l => `<span class="tag ${l === "Player" ? "" : LIVELLI.indexOf(l) >= 4 ? "oro" : "blu"}">${esc(LIVELLI_IT[l] || l)}</span>`;
const COLORI_ANNUNCIO = [["0x35", "Giallo"], ["0x22", "Rosso"], ["0x59", "Azzurro"], ["0x3F", "Verde"], ["0x481", "Bianco"], ["0x2B", "Arancio"], ["0x10", "Viola"]];

// ============================================================================ API
class ErroreApi extends Error {}
async function api(percorso, { metodo, corpo, silenzioso } = {}) {
  const opz = { method: metodo || (corpo ? "POST" : "GET"), credentials: "same-origin", headers: {} };
  if (corpo !== undefined) { opz.headers["Content-Type"] = "application/json"; opz.body = JSON.stringify(corpo); }
  let r;
  try { r = await fetch(percorso, opz); }
  catch (e) { if (!silenzioso) avviso("Pannello non raggiungibile", true); throw new ErroreApi("rete"); }
  if (r.status === 401 && !percorso.endsWith("api/login")) { mostraLogin(); throw new ErroreApi("accesso richiesto"); }
  let d = {};
  try { d = await r.json(); } catch { d = { ok: r.ok }; }
  if (!r.ok || d.ok === false) {
    const msg = d.errore || `errore ${r.status}`;
    if (!silenzioso) avviso(msg.charAt(0).toUpperCase() + msg.slice(1), true);
    const e = new ErroreApi(msg); e.dati = d; throw e;
  }
  return d;
}
/* Letture dal gioco: non lanciano mai, restituiscono {ok:false, errore} così le pagine mostrano l'errore
   invece di restare su «Caricamento…». */
async function gioco(p, q = {}) {
  try { return await api("api/admin/gioco/" + p + (Object.keys(q).length ? "?" + new URLSearchParams(q) : ""), { silenzioso: true }); }
  catch (e) {
    const d = e.dati && typeof e.dati === "object" ? e.dati : {};
    return { ...d, ok: false, errore: d.errore || (e.message === "rete" ? "pannello non raggiungibile" : e.message) };
  }
}
/* Stato d'errore con il pulsante «Riprova». */
function mostraErrore(box, msg, riprova, card) {
  if (!box) return;
  const m = String(msg || "non disponibile");
  box.innerHTML = `${card ? '<div class="card">' : ""}<div class="vuoto">${esc(m.charAt(0).toUpperCase() + m.slice(1))}${riprova ? `<div style="margin-top:10px"><button class="btn piccolo" data-riprova>Riprova</button></div>` : ""}</div>${card ? "</div>" : ""}`;
  const b = $("[data-riprova]", box); if (b) b.onclick = () => riprova();
}
async function azione(tipo, dati = {}, ok) {
  try {
    const r = await api("api/admin/azione", { corpo: { tipo, ...dati } });
    avviso(ok || (r.messaggio ? r.messaggio.charAt(0).toUpperCase() + r.messaggio.slice(1) : "Fatto"));
    return r;
  } catch { return null; }
}

// ============================================================================ notifiche, dialoghi, cassetto
function avviso(testo, errore) {
  const n = document.createElement("div");
  n.className = "notifica" + (errore ? " errore" : ""); n.textContent = testo;
  $("#notifiche").appendChild(n);
  setTimeout(() => n.remove(), errore ? 7000 : 4000);
}

/* campi: [{nome, etichetta, tipo: text|number|password|select|textarea|checkbox, valore, opzioni:[[v,t]], min, max, passo, aiuto}] */
function dialogo({ titolo, testo = "", campi = [], conferma = "Conferma", pericolo = false, annulla = "Annulla" }) {
  return new Promise(risolvi => {
    const d = $("#dialogo");
    d.innerHTML = `<h3>${esc(titolo)}</h3>${testo ? `<div class="muted">${testo}</div>` : ""}
      <form><div class="campi">${campi.map(c => {
        const id = "dlg-" + c.nome, v = c.valore ?? "";
        let inp;
        if (c.tipo === "select") inp = `<select id="${id}">${c.opzioni.map(([k, t]) => `<option value="${esc(k)}"${String(k) === String(v) ? " selected" : ""}>${esc(t)}</option>`).join("")}</select>`;
        else if (c.tipo === "textarea") inp = `<textarea id="${id}" rows="${c.righe || 4}">${esc(v)}</textarea>`;
        else if (c.tipo === "checkbox") return `<label style="display:flex;gap:8px;align-items:center;color:var(--fg)"><input type="checkbox" id="${id}"${v ? " checked" : ""}> ${esc(c.etichetta)}</label>`;
        else inp = `<input id="${id}" type="${c.tipo || "text"}" value="${esc(v)}"${c.min != null ? ` min="${c.min}"` : ""}${c.max != null ? ` max="${c.max}"` : ""}${c.passo ? ` step="${c.passo}"` : ""}${c.tipo === "password" ? ' autocomplete="new-password"' : ""}${c.obbligatorio ? " required" : ""}>`;
        return `<label>${esc(c.etichetta)}${inp}${c.aiuto ? `<span class="dim" style="font-size:11.5px">${esc(c.aiuto)}</span>` : ""}</label>`;
      }).join("")}</div>
      <div class="piede">${annulla ? `<button type="button" class="btn" data-x>${esc(annulla)}</button>` : ""}<button class="btn ${pericolo ? "rosso" : "oro"}" type="submit">${esc(conferma)}</button></div></form>`;
    const velo = $("#velo"); velo.classList.add("aperto");
    const chiudi = v => { velo.classList.remove("aperto"); document.removeEventListener("keydown", tasto); risolvi(v); };
    const tasto = e => { if (e.key === "Escape") chiudi(null); };
    document.addEventListener("keydown", tasto);
    if ($("[data-x]", d)) $("[data-x]", d).onclick = () => chiudi(null);
    velo.onclick = e => { if (e.target === velo) chiudi(null); };
    $("form", d).onsubmit = e => {
      e.preventDefault();
      const out = {};
      for (const c of campi) { const el = $("#dlg-" + c.nome); out[c.nome] = c.tipo === "checkbox" ? el.checked : el.value; }
      chiudi(out);
    };
    const primo = $("input,select,textarea", d); (primo || $("button[type=submit]", d)).focus();
  });
}
const conferma = (titolo, testo, pericolo = true, etichetta = "Conferma") => dialogo({ titolo, testo, pericolo, conferma: etichetta }).then(v => v !== null);

const Cassetto = {
  apri(titolo, html) { $("#cas-titolo").textContent = titolo; $("#cas-corpo").innerHTML = html; $("#cassetto").classList.add("aperto"); this.chiave = null; },
  chiudi() { $("#cassetto").classList.remove("aperto"); this.chiave = null; },
  get aperto() { return $("#cassetto").classList.contains("aperto"); },
  chiave: null,
};

// ============================================================================ stato globale
const S = {
  io: null, pagina: null, stato: null, giocatori: [], mappe: [], luoghi: null, pagineAiuto: 0,
  get acceso() { return this.stato && this.stato.stato === "acceso"; },
};
const nomeMappa = id => (S.mappe.find(m => m.id === id) || {}).nome || (id === -1 ? "nessuna" : "mappa " + id);

// ============================================================================ accesso
function mostraLogin() {
  const giaVisibile = !$("#login").hidden;
  S.io = null; fermaCicli();
  if (S.pagina && PAGINE[S.pagina]?.esci) PAGINE[S.pagina].esci();   // ferma i timer della pagina (console)
  S.pagina = null;
  $("#app").hidden = true; $("#login").hidden = false; Cassetto.chiudi();
  $("#velo").classList.remove("aperto"); $("#nav").classList.remove("aperto");
  // il cursore va nel campo nome solo la prima volta: mai mentre si sta scrivendo la password
  if (!giaVisibile && !$("#login").contains(document.activeElement)) setTimeout(() => $("#l-nome").focus(), 50);
}
async function entra() {
  $("#login").hidden = true; $("#app").hidden = false;
  $("#io-nome").textContent = S.io.nome; $("#io-livello").textContent = LIVELLI_IT[S.io.livello] || S.io.livello;
  try { S.mappe = await (await fetch("mappe/mappe.json")).json(); } catch { S.mappe = []; }
  try { S.pubblico = await (await fetch("api/pubblico")).json(); } catch { S.pubblico = {}; }
  await aggiornaStato();
  avviaCicli();
  vai(location.hash.slice(1) || "panoramica");
}
$("#form-login").addEventListener("submit", async e => {
  e.preventDefault();
  const b = $("#form-login button"); b.disabled = true; $("#l-err").textContent = "";
  try {
    const r = await api("api/login", { corpo: { nome: $("#l-nome").value.trim(), password: $("#l-pw").value }, silenzioso: true });
    $("#l-pw").value = ""; S.io = r; entra();
  } catch (err) { $("#l-err").textContent = err.message.charAt(0).toUpperCase() + err.message.slice(1); }
  finally { b.disabled = false; }
});
$("#esci").onclick = async () => { try { await api("api/logout", { corpo: {} }); } catch {} mostraLogin(); };

// ============================================================================ navigazione e cicli
const PAGINE = {};
const TITOLI = { panoramica: "Panoramica", mappa: "Mappa del mondo", console: "Console del server", giocatori: "Giocatori online", account: "Account", moderazione: "Moderazione", mondo: "Stato del mondo", statistiche: "Statistiche", impostazioni: "Impostazioni di gioco", testi: "Testi e guida", backup: "Backup", registro: "Registro delle azioni" };
function vai(nome) {
  // link diretti a un punto della mappa: #mappa/<terra>/<x>/<y>
  const parti = String(nome || "").split("/"), dove = parti[0] === "mappa" && parti.length >= 4 ? parti.slice(1, 4).map(Number) : null;
  if (dove && dove.every(n => Number.isFinite(n))) {
    if (S.pagina !== "mappa") { vai("mappa"); }
    history.replaceState(null, "", "#" + nome);
    PAGINE.mappa.mostra(dove[0], dove[1], dove[2]);
    return;
  }
  if (!TITOLI[nome]) nome = "panoramica";
  if (S.pagina && PAGINE[S.pagina]?.esci) PAGINE[S.pagina].esci();
  S.pagina = nome;
  $$(".pagina").forEach(p => p.classList.toggle("attiva", p.id === "pag-" + nome));
  $$("#nav a.voce").forEach(a => a.classList.toggle("attiva", a.dataset.pag === nome));
  $("#titolo").textContent = TITOLI[nome];
  $("#nav").classList.remove("aperto");
  if (location.hash.slice(1) !== nome) history.replaceState(null, "", "#" + nome);
  PAGINE[nome]?.entra?.();
}
window.addEventListener("hashchange", () => S.io && vai(location.hash.slice(1)));
$("#menu-mobile").onclick = e => { e.stopPropagation(); $("#nav").classList.toggle("aperto"); };
// su telefono il menu laterale si chiude toccando una voce (anche quella già aperta) o fuori dal menu
const chiudiNav = () => $("#nav").classList.toggle("aperto", false);
$$("#nav a.voce").forEach(a => a.addEventListener("click", chiudiNav));
document.addEventListener("click", e => { if ($("#nav").classList.contains("aperto") && !$("#nav").contains(e.target)) chiudiNav(); });
$("#cas-chiudi").onclick = () => Cassetto.chiudi();
document.addEventListener("keydown", e => { if (e.key === "Escape" && !$("#velo").classList.contains("aperto")) { if (S.modo) annullaModo(); else if (!$("#mappa-menu").hidden) $("#mappa-menu").hidden = true; else Cassetto.chiudi(); } });

let cicli = [];
function ciclo(fn, ms) { let attivo = true; const giro = async () => { if (!attivo) return; try { await fn(); } catch {} if (attivo) t = setTimeout(giro, ms); }; let t = setTimeout(giro, ms); cicli.push(() => { attivo = false; clearTimeout(t); }); }
function fermaCicli() { cicli.forEach(f => f()); cicli = []; }
function avviaCicli() {
  fermaCicli();
  ciclo(aggiornaStato, 3000);
  ciclo(async () => {
    if (!S.acceso) { if (S.giocatori.length) { S.giocatori = []; dopoGiocatori(); } return; }
    if (["giocatori", "mappa", "panoramica", "moderazione"].includes(S.pagina) || Cassetto.chiave) {
      const r = await gioco("giocatori"); if (r.ok) { S.giocatori = r.giocatori; dopoGiocatori(); }
    }
  }, 5000);
}
function dopoGiocatori() {
  $("#nav-online").textContent = S.giocatori.length;
  PAGINE[S.pagina]?.giocatori?.();
}

async function aggiornaStato() {
  let r;
  try { r = await api("api/admin/stato", { silenzioso: true }); } catch { $("#agg").textContent = "pannello non raggiungibile"; return; }
  const prima = S.stato?.stato;
  S.stato = r;
  const pill = $("#pill-stato"), nomi = { acceso: "acceso", spento: "spento", avvio: "in avvio", arresto: "in arresto" };
  pill.className = "pill " + r.stato; pill.textContent = nomi[r.stato] || r.stato;
  $("#agg").textContent = "aggiornato " + new Date().toLocaleTimeString("it-IT");
  const g = r.gioco;
  if (g) {
    $("#nav-online").textContent = g.online;
    const np = $("#nav-pagine"); np.hidden = !g.pagine_aiuto; np.textContent = g.pagine_aiuto;
    if (g.pagine_aiuto > S.pagineAiuto && S.pagineAiuto >= 0 && prima) avviso(`Nuova richiesta di aiuto da un giocatore (${g.pagine_aiuto} in coda)`);
    S.pagineAiuto = g.pagine_aiuto;
  } else { $("#nav-pagine").hidden = true; if (r.stato !== "acceso") $("#nav-online").textContent = 0; }
  if (prima && prima !== r.stato) {
    if (r.stato === "acceso") avviso("Il server di gioco è acceso e accetta connessioni");
    if (r.stato === "spento" && prima !== "spento") avviso(r.arresto_voluto ? "Il server di gioco è spento: mondo salvato" : `Il server di gioco si è fermato inaspettatamente (codice ${r.ultimo_codice})`, !r.arresto_voluto);
    PAGINE[S.pagina]?.cambioStato?.();
  }
  PAGINE[S.pagina]?.stato?.();
}

// ============================================================================ controllo del server (condiviso)
async function avviaServer() {
  try { const r = await api("api/admin/avvia", { corpo: {} }); avviso(r.messaggio); aggiornaStato(); } catch {}
}
async function fermaServer(riavvio) {
  const online = S.stato?.gioco?.online || 0;
  const v = await dialogo({
    titolo: riavvio ? "Riavviare il server?" : "Spegnere il server?",
    testo: `Il mondo verrà salvato prima della chiusura.${online ? ` <b>${online}</b> giocator${online === 1 ? "e è" : "i sono"} online.` : ""}`,
    campi: [{ nome: "avviso", etichetta: "Preavviso ai giocatori", tipo: "select", valore: online ? 5 : 0, opzioni: [[0, "Nessuno, subito"], [1, "1 minuto"], [2, "2 minuti"], [5, "5 minuti"], [10, "10 minuti"], [15, "15 minuti"]] }],
    conferma: riavvio ? "Riavvia" : "Spegni", pericolo: true,
  });
  if (!v) return;
  try { const r = await api(riavvio ? "api/admin/riavvia" : "api/admin/ferma", { corpo: { avviso_min: +v.avviso } }); avviso(r.messaggio); aggiornaStato(); } catch {}
}
async function salvaMondo() { await azione("salva"); }
/* Serate a tema: testi pronti che invitano ai sistemi già presenti nel gioco; il premio è ispirazione e/o oro. */
const TEMI_SERATA = {
  libera: ["Serata libera", ""],
  caccia: ["Serata della caccia", "Serata della caccia! Prendete un contratto dei mostri dal mediatore di animali e date la caccia alle creature più pericolose: chi impara stasera, impara più in fretta."],
  gauntlet: ["Serata del Gauntlet", "Serata del Gauntlet! Sfidate le ondate di nemici del Maestro del Gauntlet, da soli o in gruppo, e mostrate chi è il più forte."],
  fortuna: ["Serata della fortuna", "Serata della fortuna! Lady Luck aspetta chi vuole tentare la sorte: un assegno in banca per tutti, il resto lo decidono i dadi."],
  pesca: ["Serata della pesca", "Serata della pesca! Canne in mano: la bacheca delle missioni dei pescatori ha lavoro per tutti, e il mare nasconde relitti e pesci rari."],
};
async function serataATema() {
  const v = await dialogo({
    titolo: "Serata a tema", testo: "Per le ore scelte, chi è in gioco o entra riceve il premio una volta per account. L'annuncio parte subito e il bot lo pubblica nel canale.",
    campi: [
      { nome: "tema", etichetta: "Tema", tipo: "select", valore: "caccia", opzioni: Object.entries(TEMI_SERATA).map(([k, [t]]) => [k, t]) },
      { nome: "testo", etichetta: "Annuncio (vuoto = quello del tema)", tipo: "textarea", righe: 3 },
      { nome: "ore", etichetta: "Durata (ore)", tipo: "number", valore: 3, min: 1, max: 12, passo: 1 },
      { nome: "minuti", etichetta: "Ispirazione a testa (minuti)", tipo: "number", valore: 60, min: 0, max: 240, passo: 5 },
      { nome: "oro", etichetta: "Oro a testa (assegno in banca)", tipo: "number", valore: 0, min: 0, max: 10000, passo: 50 },
    ], conferma: "Avvia la serata" });
  if (!v) return;
  const testo = v.testo.trim() || TEMI_SERATA[v.tema][1];
  if (await azione("serata", { ore: +v.ore, minuti: +v.minuti, oro: +v.oro, testo })) aggiornaStato();
}
async function annuncioRapido() {
  const v = await dialogo({ titolo: "Annuncio a tutti", testo: "Il messaggio appare a tutti i giocatori connessi.", campi: [
    { nome: "testo", etichetta: "Testo", tipo: "textarea", righe: 3 },
    { nome: "colore", etichetta: "Colore", tipo: "select", opzioni: COLORI_ANNUNCIO }], conferma: "Invia" });
  if (v && v.testo.trim()) azione("annuncio", { testo: v.testo.trim(), colore: parseInt(v.colore) });
}

// ============================================================================ PANORAMICA
PAGINE.panoramica = {
  sistema: null, serie: null,
  entra() { this.disegna(); this.extra(); },
  async extra() {
    try { this.sistema = await api("api/admin/sistema", { silenzioso: true }); } catch {}
    try { this.serie = (await api("api/admin/statistiche?periodo=24h", { silenzioso: true })).serie; } catch {}
    if (S.pagina === "panoramica") this.disegna();
  },
  stato() { this.disegna(); },
  cambioStato() { this.extra(); },
  giocatori() { if (S.pagina === "panoramica") this.ultimi(); },
  ultimi() {
    const box = $("#pan-giocatori"); if (!box) return;
    box.innerHTML = S.giocatori.length ? `<div class="tab-wrap"><table class="t"><tr><th>Personaggio</th><th>Luogo</th><th class="num">Ore</th></tr>${S.giocatori.slice(0, 8).map(g =>
      `<tr class="cliccabile" data-s="${g.serial}"><td>${esc(g.nome)} ${g.livello !== "Player" ? livTag(g.livello) : ""}</td><td class="muted">${esc(g.regione || nomeMappa(g.mappa))}</td><td class="num">${ore(g.ore_gioco)}</td></tr>`).join("")}</table></div>`
      : `<div class="vuoto">${S.acceso ? "Nessun giocatore connesso" : "Server spento"}</div>`;
    $$("tr[data-s]", box).forEach(tr => tr.onclick = () => schedaPersonaggio(+tr.dataset.s));
  },
  disegna() {
    const r = S.stato; if (!r) return;
    const g = r.gioco, ris = r.risorse || {}, sis = this.sistema || {};
    const acceso = r.stato === "acceso", transit = r.stato === "avvio" || r.stato === "arresto";
    const controllo = `<div class="card" style="grid-column:1/-1">
      <div class="riga fra">
        <div><div style="font:600 22px var(--serif)">${esc(g?.nome || "Ultima Adventures")}</div>
          <div class="muted">${acceso ? `Acceso da ${durata(r.avviato_il ? Date.now() / 1000 - r.avviato_il : g?.uptime_s)} · ${num(g?.online)} giocatori online` : r.stato === "avvio" ? "Avvio in corso: compilazione degli script e caricamento del mondo (1-2 minuti)…" : r.stato === "arresto" ? "Arresto in corso: salvataggio del mondo…" : "Il server di gioco è spento: i giocatori non possono collegarsi. Si riaccende con «Avvia il server» o al prossimo avvio del pannello."}</div></div>
        <div class="azioni">
          ${acceso || transit ? "" : `<button class="btn verde" id="b-avvia">▶ Avvia il server</button>`}
          ${acceso ? `<button class="btn" id="b-salva">Salva il mondo</button><button class="btn" id="b-annuncio">Annuncio</button><button class="btn" id="b-serata">🎉 Serata a tema</button><button class="btn" id="b-riavvia">↻ Riavvia</button><button class="btn rosso" id="b-ferma">■ Spegni</button>` : ""}
          ${transit ? `<button class="btn" disabled>Attendere…</button>` : ""}
        </div>
      </div>
      ${g?.serata ? `<div class="riga fra" style="margin-top:12px;padding:10px 12px;border:1px solid var(--gold, #e0a84f);border-radius:8px">
        <span>🎉 Serata a tema in corso, finisce ${esc(tra(g.serata.fine))}: ${g.serata.minuti ? `${num(g.serata.minuti)} minuti di ispirazione` : ""}${g.serata.minuti && g.serata.oro ? " e " : ""}${g.serata.oro ? `${num(g.serata.oro)} monete` : ""} a chi entra · ${num(g.serata.beneficiari)} account premiati${g.serata.testo ? `<div class="dim" style="font-size:12px">${esc(g.serata.testo)}</div>` : ""}</span>
        <button class="btn piccolo" id="b-fine-serata">Termina</button></div>` : ""}
      ${r.conto_alla_rovescia ? `<div class="riga fra" style="margin-top:12px;padding:10px 12px;border:1px solid var(--rosso, #c4473c);border-radius:8px">
        <span>${r.conto_alla_rovescia.azione === "riavvio" ? "Riavvio" : "Spegnimento"} programmato ${esc(tra(r.conto_alla_rovescia.alle * 1000))}: i giocatori vengono avvisati ogni minuto.</span>
        <button class="btn piccolo" id="b-annulla-arresto">Annulla</button></div>` : ""}
      ${!acceso && !transit && r.riavvio_previsto ? `<div class="riga fra" style="margin-top:12px;padding:10px 12px;border:1px solid var(--line, #444);border-radius:8px">
        <span>Riavvio automatico ${esc(tra(r.riavvio_previsto * 1000))}.</span><button class="btn piccolo" id="b-annulla-riavvio">Lascia spento</button></div>` : ""}
      </div>`;

    const k = (l, v, s) => `<div class="card kpi"><div class="l">${l}</div><div class="v">${v}</div>${s ? `<div class="s">${s}</div>` : ""}</div>`;
    let kpi = "";
    if (g) {
      kpi = `<div class="griglia g4" style="grid-column:1/-1">
        ${k("Giocatori online", num(g.online), `${num(g.staff_online)} dello staff · ${num(g.connessioni)} connessioni`)}
        ${k("Account", num(g.account), `${num(g.mobili)} creature · ${num(g.oggetti)} oggetti`)}
        ${k("Memoria del gioco", MB(ris.ram_mb ?? g.memoria_processo_mb), `CPU ${num(ris.cpu, 0)}% · ${num(g.thread)} thread`)}
        ${k("Ultimo salvataggio", g.salvando ? "in corso…" : fa(g.ultimo_salvataggio), `automatico ogni ${num(g.salvataggio_minuti)} minuti`)}
      </div>`;
    }
    const eq = g ? (() => {
      const b = g.equilibrio ?? 50000, v = Math.max(0, Math.min(100, b / 1000));
      const desc = b > 90000 ? "Il Caos domina le terre" : b > 55000 ? "Il Caos sta vincendo" : b > 45000 ? "L'equilibrio regge" : b > 20000 ? "L'Ordine sta vincendo" : "L'Ordine regna sulle terre";
      return `<div class="card"><h3>Equilibrio del mondo</h3>
        <div class="riga fra"><span style="font:600 20px var(--serif)">${desc}</span><span class="dim">${num(v, 1)}% verso il Caos</span></div>
        <div class="indicatore"><i style="left:${v}%"></i></div>
        <div class="riga fra dim" style="font-size:12px"><span>Ordine</span><span>Caos</span></div>
        <hr class="sep"><dl class="dl"><dt>Campione dell'Ordine</dt><dd>${esc(g.campione_bene || "—")}</dd><dt>Campione del Caos</dt><dd>${esc(g.campione_male || "—")}</dd>
        <dt>Inclinazione</dt><dd>${num(g.equilibrio_inclinazione, 2)}</dd></dl></div>`;
    })() : "";
    const host = `<div class="card"><h3>Macchina (${esc(sis.host || "server")})</h3><dl class="dl">
      <dt>CPU della macchina</dt><dd>${num(sis.cpu_host, 0)}% · carico ${sis.carico ? sis.carico.map(x => num(x, 2)).join(" / ") : "—"}</dd>
      <dt>Memoria</dt><dd>${MB(sis.ram_host_mb)} di ${MB(sis.ram_host_tot_mb)}<div class="barra" style="margin-top:4px"><i style="width:${pct(sis.ram_host_mb, sis.ram_host_tot_mb)}%"></i></div></dd>
      <dt>Disco libero</dt><dd>${num(sis.disco_libero_gb, 1)} GB di ${num(sis.disco_totale_gb, 1)} GB</dd>
      <dt>Salvataggi</dt><dd>${MB(sis.salvataggi_mb)}</dd>
      <dt>Prestazioni</dt><dd>${g ? num(g.cicli_al_secondo, 0) + " cicli al secondo" : "—"}</dd>
      <dt>Pannello attivo da</dt><dd>${sis.pannello_avviato ? durata(Date.now() / 1000 - sis.pannello_avviato) : "—"}</dd>
      <dt>Macchina accesa da</dt><dd>${sis.avvio_host ? durata(Date.now() / 1000 - sis.avvio_host) : "—"}</dd></dl></div>`;
    const grafico = `<div class="card"><h3>Giocatori nelle ultime 24 ore</h3><div class="grafico" id="pan-graf"></div></div>`;
    const giocatori = `<div class="card"><h3>Chi è in gioco<span class="spazio"></span><a href="#giocatori" class="dim" style="font-size:12px;text-transform:none;letter-spacing:0">tutti →</a></h3><div id="pan-giocatori"></div></div>`;
    const accesso = `<div class="card"><h3>Come collegarsi</h3><div class="muted" style="font-size:13.5px">I giocatori usano il client TazUO con questo indirizzo e porta:</div>
      <div style="font:600 17px var(--mono);margin:10px 0">${esc(S.pubblico?.indirizzo || location.hostname)} : ${esc(S.pubblico?.porta || 2593)}</div>
      <div class="dim" style="font-size:12.5px">Il primo accesso con un nome nuovo crea l'account (si può disattivare in Impostazioni → Account).</div>
      <div style="margin-top:10px;font-size:13px">📖 Manuale del giocatore: <a href="../ultima-adventures/manuale/" target="_blank" rel="noopener">online</a> · <a href="../ultima-adventures/manuale/Manuale-Ultima-Adventures.pdf" download>PDF</a></div></div>`;
    const html = `<div class="griglia g2">${controllo}${kpi}${g ? eq : accesso}${host}${grafico}${giocatori}</div>`;
    const pg = $("#pag-panoramica");
    // evita di ridisegnare il grafico a ogni giro se non serve
    pg.innerHTML = html;
    $("#b-avvia") && ($("#b-avvia").onclick = avviaServer);
    $("#b-ferma") && ($("#b-ferma").onclick = () => fermaServer(false));
    $("#b-riavvia") && ($("#b-riavvia").onclick = () => fermaServer(true));
    $("#b-salva") && ($("#b-salva").onclick = salvaMondo);
    $("#b-annuncio") && ($("#b-annuncio").onclick = annuncioRapido);
    $("#b-serata") && ($("#b-serata").onclick = serataATema);
    $("#b-fine-serata") && ($("#b-fine-serata").onclick = async () => { if (await conferma("Terminare la serata?", "I giocatori vengono avvisati; chi entra da ora non riceve più il premio.", false, "Termina")) { await azione("fine-serata"); aggiornaStato(); } });
    $("#b-annulla-arresto") && ($("#b-annulla-arresto").onclick = async () => { try { const x = await api("api/admin/annulla-arresto", { corpo: {} }); avviso(x.messaggio); aggiornaStato(); } catch {} });
    $("#b-annulla-riavvio") && ($("#b-annulla-riavvio").onclick = async () => { try { const x = await api("api/admin/ferma", { corpo: {} }); avviso(x.messaggio); aggiornaStato(); } catch {} });

    if (this.serie) Grafici.linee($("#pan-graf"), [{ nome: "Online", colore: "#e0a84f", punti: this.serie.map(c => [c.ts, c.online]), riempi: true }], { fmt: v => Math.round(v), intero: true });
    else $("#pan-graf").innerHTML = `<div class="vuoto">Nessun dato</div>`;
    this.ultimi();
  },
};

// ============================================================================ SCHEDA PERSONAGGIO (cassetto)
async function schedaPersonaggio(serial) {
  Cassetto.apri("Personaggio", `<div class="vuoto">Caricamento…</div>`);
  Cassetto.chiave = "p" + serial;
  const r = await gioco("personaggio", { serial });
  if (Cassetto.chiave !== "p" + serial) return;
  if (!r.ok) { mostraErrore($("#cas-corpo"), r.errore, () => schedaPersonaggio(serial)); return; }
  const p = r.personaggio;
  $("#cas-titolo").textContent = p.nome;
  const barra = (l, a, b, cl) => `<div><div class="riga fra" style="font-size:12px"><span class="muted">${l}</span><span>${num(a)} / ${num(b)}</span></div><div class="barra ${cl}"><i style="width:${pct(a, b)}%"></i></div></div>`;
  const tags = [livTag(p.livello), p.online ? `<span class="tag verde">online</span>` : `<span class="tag">offline</span>`,
    !p.vivo ? `<span class="tag rosso">morto</span>` : "", p.congelato ? `<span class="tag blu">congelato</span>` : "",
    p.criminale ? `<span class="tag rosso">criminale</span>` : "", p.uccisioni >= 5 ? `<span class="tag rosso">assassino</span>` : "",
    p.principiante ? `<span class="tag verde">principiante</span>` : "", p.ispirazione_min > 0 ? `<span class="tag oro">ispirato ${Math.round(p.ispirazione_min)} min</span>` : "",
    p.in_prigione ? `<span class="tag rosso">in prigione${p.prigione_fine ? " fino alle " + data(p.prigione_fine) : ""}</span>` : "", p.avatar ? `<span class="tag oro">avatar</span>` : "", p.anima_legata ? `<span class="tag">anima legata</span>` : ""].join(" ");
  const abil = (p.abilita || []).filter(a => a.valore > 0).sort((a, b) => b.valore - a.valore);
  $("#cas-corpo").innerHTML = `
    <div class="riga" style="margin-bottom:10px">${tags}</div>
    ${p.titolo ? `<div class="muted" style="margin-bottom:10px">${esc(p.titolo)}</div>` : ""}
    <div class="griglia" style="gap:8px;margin-bottom:14px">${barra("Punti ferita", p.pf, p.pf_max, "")}${barra("Vigore", p.vigore, p.vigore_max, "vig")}${barra("Mana", p.mana, p.mana_max, "mana")}</div>
    <div class="azioni" style="margin-bottom:8px">
      <button class="btn piccolo" data-a="messaggio">✉ Messaggio</button>
      <button class="btn piccolo" data-a="mappa">⌖ Mostra sulla mappa</button>
      <button class="btn piccolo" data-a="link">🔗 Link alla posizione</button>
      <button class="btn piccolo" data-a="teletrasporta">⇢ Teletrasporta…</button>
      <button class="btn piccolo" data-a="clic-mappa">⇢ Teletrasporta con un clic</button>
      ${mio(p) ? "" : `<button class="btn piccolo" data-a="vai-da">⇢ Vai da lui</button><button class="btn piccolo" data-a="richiama">⇠ Richiamalo da me</button>`}
    </div>
    <div class="azioni" style="margin-bottom:8px">
      ${!p.vivo ? `<button class="btn piccolo verde" data-a="resuscita">Resuscita</button>` : ""}
      <button class="btn piccolo verde" data-a="cura">Cura completa</button>
      <button class="btn piccolo" data-a="ispirazione">Ispirazione…</button>
      <button class="btn piccolo" data-a="oro">Dona oro…</button>
      <button class="btn piccolo" data-a="principiante">Riattiva protezione principiante</button>
    </div>
    <div class="azioni" style="margin-bottom:16px">
      ${p.livello === "Player" ? (p.in_prigione ? `<button class="btn piccolo verde" data-a="libera">Libera dalla prigione</button><button class="btn piccolo" data-a="prigione">Cambia la pena…</button>` : `<button class="btn piccolo rosso" data-a="prigione">⛓ Prigione…</button>`) : ""}
      <button class="btn piccolo" data-a="${p.congelato ? "scongela" : "congela"}">${p.congelato ? "Scongela" : "Congela"}</button>
      ${p.online ? `<button class="btn piccolo rosso" data-a="espelli">Espelli</button>` : ""}
      ${p.account ? `<button class="btn piccolo" data-a="account">Account ${esc(p.account)} →</button>` : ""}
    </div>
    <div class="azioni" style="margin-bottom:16px">
      <button class="btn piccolo" data-a="zaino">🎒 Zaino</button>
      <button class="btn piccolo" data-a="banca">🏦 Banca</button>
      ${p.account ? `<button class="btn piccolo" data-a="nota">📝 Nota di moderazione…</button>` : ""}
    </div>
    <dl class="dl">
      <dt>Account</dt><dd>${esc(p.account || "—")}</dd>
      <dt>Posizione</dt><dd>${esc(nomeMappa(p.mappa))} · ${p.x}, ${p.y}, ${p.z}${p.regione ? `<br><span class="muted">${esc(p.regione)}</span>` : ""}</dd>
      ${p.ip ? `<dt>Indirizzo IP</dt><dd style="font-family:var(--mono)">${esc(p.ip)}</dd>` : ""}
      <dt>Caratteristiche</dt><dd>For ${p.forza} · Des ${p.destrezza} · Int ${p.intelligenza}</dd>
      <dt>Abilità totali</dt><dd>${num(p.abilita_totale, 1)}</dd>
      <dt>Fama / Karma</dt><dd>${num(p.fama)} / ${num(p.karma)}</dd>
      <dt>Uccisioni / Morti</dt><dd>${num(p.uccisioni)} / ${num(p.morti)}</dd>
      <dt>Tempo di gioco</dt><dd>${ore(p.ore_gioco)}</dd>
      <dt>Creato il</dt><dd>${data(p.creato)}</dd>
      <dt>Oro</dt><dd>${num(p.oro_banca)} in banca · ${num(p.zaino_oro)} nello zaino</dd>
      <dt>Zaino</dt><dd>${num(p.zaino_oggetti)} oggetti · peso ${num(p.peso)}</dd>
      <dt>Seguaci</dt><dd>${p.seguaci} / ${p.seguaci_max}</dd>
    </dl>
    <hr class="sep"><h4 style="margin:0 0 8px;font:600 15px var(--serif);color:var(--gold2)">Abilità (${abil.length})</h4>
    ${abil.length ? `<table class="t">${abil.map(a => `<tr><td>${esc(a.nome)}</td><td style="width:45%"><div class="barra vig"><i style="width:${pct(a.valore, Math.max(100, a.tetto))}%"></i></div></td><td class="num">${num(a.valore, 1)}</td><td class="dim" style="font-size:11px">${a.blocco === "Up" ? "↑" : a.blocco === "Down" ? "↓" : "■"}</td></tr>`).join("")}</table>` : `<div class="dim">Nessuna abilità allenata</div>`}
    <hr class="sep"><h4 style="margin:0 0 8px;font:600 15px var(--serif);color:var(--gold2)">Equipaggiamento</h4>
    ${(p.equipaggiamento || []).length ? `<table class="t">${p.equipaggiamento.map(o => `<tr><td>${esc(o.nome)}</td><td class="dim">${esc(o.strato)}</td></tr>`).join("")}</table>` : `<div class="dim">Nulla</div>`}
    <hr class="sep"><h4 style="margin:0 0 8px;font:600 15px var(--serif);color:var(--gold2)">Storico di moderazione</h4><div id="cas-storico"><div class="dim">Caricamento…</div></div>`;
  storicoModerazione($("#cas-storico"), p.account, p.serial);
  $$("[data-a]", $("#cas-corpo")).forEach(b => b.onclick = () => azionePersonaggio(b.dataset.a, p));
}

async function azionePersonaggio(a, p) {
  const s = { serial: p.serial }, ricarica = () => setTimeout(() => Cassetto.chiave === "p" + p.serial && schedaPersonaggio(p.serial), 400);
  switch (a) {
    case "messaggio": {
      const v = await dialogo({ titolo: "Messaggio a " + p.nome, testo: "Appare nel gioco come messaggio e in una finestra.", campi: [{ nome: "testo", etichetta: "Testo", tipo: "textarea", righe: 4 }], conferma: "Invia" });
      if (v && v.testo.trim()) azione("messaggio", { ...s, testo: v.testo.trim() });
      return;
    }
    case "mappa": vai("mappa"); PAGINE.mappa.mostra(p.mappa, p.x, p.y, p.serial); return;
    case "link": copia(linkMappa(p.mappa, p.x, p.y)); return;
    case "zaino": case "banca": mostraContenuto(p, a); return;
    case "nota": aggiungiNota(p.account, p.serial, () => storicoModerazione($("#cas-storico"), p.account, p.serial)); return;
    case "clic-mappa": vai("mappa"); PAGINE.mappa.mostra(p.mappa, p.x, p.y, p.serial); avviaTeletrasporto(p); return;
    case "vai-da": { const io = await mioPersonaggio(); if (io) { await teletrasportaA([io], p.mappa, p.x, p.y, p.z, true); } return; }
    case "richiama": { const io = await mioPersonaggio(); if (io) { await teletrasportaA([p], io.mappa, io.x, io.y, io.z, true); ricarica(); } return; }
    case "prigione": if (await mandaInPrigione([p])) ricarica(); return;
    case "libera": if (await azione("libera", s)) ricarica(); return;
    case "teletrasporta": {
      await caricaLuoghi();
      const luoghi = (S.luoghi || []).slice().sort((x, y) => x.nome.localeCompare(y.nome));
      const v = await dialogo({ titolo: "Teletrasporta " + p.nome, testo: "Scegli un luogo oppure inserisci le coordinate. Gli animali al seguito viaggiano con il personaggio.", campi: [
        { nome: "luogo", etichetta: "Luogo", tipo: "select", opzioni: [["", "— coordinate manuali —"], ...luoghi.map((l, i) => [i, `${l.nome} (${nomeMappa(l.mappa)})`])] },
        { nome: "mappa", etichetta: "Terra", tipo: "select", valore: p.mappa, opzioni: S.mappe.map(m => [m.id, m.nome]) },
        { nome: "x", etichetta: "X", tipo: "number", valore: p.x }, { nome: "y", etichetta: "Y", tipo: "number", valore: p.y },
        { nome: "z", etichetta: "Z (vuoto = altezza del terreno)", tipo: "number", valore: "" }], conferma: "Teletrasporta" });
      if (!v) return;
      const d = v.luogo !== "" ? (l => ({ mappa: l.mappa, x: l.x, y: l.y }))(luoghi[+v.luogo]) : { mappa: +v.mappa, x: +v.x, y: +v.y, ...(v.z !== "" ? { z: +v.z } : {}) };
      if (await azione("teletrasporta", { ...s, ...d })) ricarica();
      return;
    }
    case "resuscita": case "cura": case "congela": case "scongela": case "principiante":
      if (a === "principiante" && !await conferma("Riattivare la protezione?", `Torna principiante <b>${esc(p.nome)}</b>: la protezione resta finché non supera di nuovo le soglie di ore e abilità.`, false)) return;
      if (await azione(a, s)) ricarica(); return;
    case "espelli":
      if (await conferma("Espellere " + p.nome + "?", "Il giocatore viene disconnesso. Potrà ricollegarsi subito: per impedirlo blocca l'account.", true, "Espelli")) { if (await azione("espelli", s)) ricarica(); }
      return;
    case "ispirazione": {
      const v = await dialogo({ titolo: "Ispirazione per " + p.nome, testo: "Mentre è ispirato il personaggio impara le abilità più in fretta.", campi: [{ nome: "minuti", etichetta: "Minuti (0 = rimuovi)", tipo: "number", min: 0, max: 600, valore: 60 }], conferma: "Assegna" });
      if (v) { if (await azione("ispirazione", { ...s, minuti: +v.minuti })) ricarica(); }
      return;
    }
    case "oro": {
      const v = await dialogo({ titolo: "Dona oro a " + p.nome, testo: "Un assegno bancario viene depositato nella sua banca.", campi: [{ nome: "q", etichetta: "Monete d'oro", tipo: "number", min: 1, max: 1000000, valore: 1000 }], conferma: "Deposita" });
      if (v) { if (await azione("oro", { ...s, quantita: +v.q })) ricarica(); }
      return;
    }
    case "account": schedaAccount(p.account); return;
  }
}

/* prigione: uno o più personaggi, con durata e motivo */
const PENE = [[15, "15 minuti"], [60, "1 ora"], [360, "6 ore"], [1440, "1 giorno"], [4320, "3 giorni"], [10080, "1 settimana"], [0, "Senza scadenza (fino alla liberazione)"]];
async function mandaInPrigione(lista) {
  const chi = lista.length === 1 ? `<b>${esc(lista[0].nome)}</b>` : `<b>${lista.length} personaggi</b>`;
  const v = await dialogo({ titolo: "Prigione", testo: `${chi} verrà portato nella prigione dello staff: niente magia, niente combattimento, niente fuga. Allo scadere torna da solo dov'era.`, campi: [
    { nome: "durata", etichetta: "Durata della pena", tipo: "select", valore: 60, opzioni: PENE },
    { nome: "motivo", etichetta: "Motivo (lo legge il giocatore)", tipo: "textarea", righe: 2 }], conferma: "Metti in prigione", pericolo: true });
  if (!v) return false;
  let ok = 0;
  for (const p of lista) { try { await api("api/admin/azione", { corpo: { tipo: "prigione", serial: p.serial, minuti: +v.durata, testo: v.motivo.trim() }, silenzioso: lista.length > 1 }); ok++; } catch {} }
  avviso(lista.length === 1 ? (ok ? `${lista[0].nome} è in prigione` : "Non riuscito") : `${ok} di ${lista.length} personaggi in prigione`, !ok);
  return ok > 0;
}

// ============================================================================ SCHEDA ACCOUNT (cassetto)
async function schedaAccount(nome) {
  Cassetto.apri("Account " + nome, `<div class="vuoto">Caricamento…</div>`);
  Cassetto.chiave = "a" + nome;
  await PAGINE.account.carica(true);
  const a = PAGINE.account.elenco.find(x => x.nome === nome);
  if (!a) { $("#cas-corpo").innerHTML = `<div class="vuoto">Account non trovato</div>`; return; }
  const sola = !S.acceso;
  $("#cas-corpo").innerHTML = `
    <div class="riga" style="margin-bottom:12px">${livTag(a.livello)} ${a.bloccato ? `<span class="tag rosso">bloccato</span>` : ""}</div>
    ${sola ? `<div class="mappa-avviso" style="display:block;position:static;transform:none;margin-bottom:12px">Le modifiche agli account richiedono il server acceso.</div>` : ""}
    <div class="azioni" style="margin-bottom:16px">
      <button class="btn piccolo ${a.bloccato ? "verde" : "rosso"}" data-a="${a.bloccato ? "sblocca" : "blocca"}"${sola ? " disabled" : ""}>${a.bloccato ? "Sblocca l'account" : "Blocca l'account"}</button>
      <button class="btn piccolo" data-a="livello"${sola ? " disabled" : ""}>Livello di accesso…</button>
      <button class="btn piccolo" data-a="password"${sola ? " disabled" : ""}>Nuova password…</button>
      <button class="btn piccolo rosso" data-a="elimina"${sola || LIVELLI.indexOf(a.livello) >= 4 ? " disabled" : ""}>Elimina…</button>
    </div>
    <dl class="dl">
      <dt>Creato il</dt><dd>${data(a.creato)}</dd>
      <dt>Ultimo accesso</dt><dd>${data(a.ultimo_accesso)} <span class="dim">(${fa(a.ultimo_accesso)})</span></dd>
      ${a.ore_totali != null ? `<dt>Tempo di gioco</dt><dd>${ore(a.ore_totali)}</dd>` : ""}
      ${a.ip ? `<dt>Ultimo IP</dt><dd style="font-family:var(--mono)">${esc(a.ip)}</dd>` : ""}
    </dl>
    <hr class="sep"><h4 style="margin:0 0 8px;font:600 15px var(--serif);color:var(--gold2)">Indirizzi usati</h4><div id="cas-ip"><div class="dim">Caricamento…</div></div>
    <hr class="sep"><h4 style="margin:0 0 8px;font:600 15px var(--serif);color:var(--gold2)">Storico di moderazione<span class="spazio"></span><button class="btn piccolo" id="cas-nota">📝 Nota…</button></h4><div id="cas-storico"><div class="dim">Caricamento…</div></div>
    <hr class="sep"><h4 style="margin:0 0 8px;font:600 15px var(--serif);color:var(--gold2)">Personaggi</h4>
    ${a.personaggi ? (a.personaggi.length ? `<table class="t"><tr><th>Nome</th><th>Dove</th><th class="num">Abilità</th><th class="num">Ore</th></tr>${a.personaggi.map(c =>
      `<tr class="cliccabile" data-s="${c.serial}"><td>${esc(c.nome)} ${c.online ? `<span class="tag verde">online</span>` : ""}</td><td class="muted">${esc(nomeMappa(c.mappa))}</td><td class="num">${num(c.abilita_totale, 0)}</td><td class="num">${ore(c.ore_gioco)}</td></tr>`).join("")}</table>`
      : `<div class="dim">Nessun personaggio</div>`) : `<div class="dim">${num(a.n_personaggi)} personaggi (dettagli disponibili con il server acceso)</div>`}`;
  $$("tr[data-s]", $("#cas-corpo")).forEach(tr => tr.onclick = () => schedaPersonaggio(+tr.dataset.s));
  storicoModerazione($("#cas-storico"), a.nome, null);
  $("#cas-nota").onclick = () => aggiungiNota(a.nome, null, () => storicoModerazione($("#cas-storico"), a.nome, null));
  api("api/admin/ip?" + new URLSearchParams({ account: a.nome }), { silenzioso: true }).then(r => {
    const box = $("#cas-ip"); if (!box || Cassetto.chiave !== "a" + nome) return;
    box.innerHTML = r.indirizzi.length ? `<table class="t">${r.indirizzi.map(i => `<tr><td style="font-family:var(--mono)">${esc(i.ip)}</td><td>${i.altri.length
      ? `anche: ${i.altri.map(x => `<a href="#" data-n="${esc(x)}">${esc(x)}</a>`).join(", ")}` : `<span class="dim">solo questo account</span>`}</td></tr>`).join("")}</table>`
      : `<div class="dim">Nessun indirizzo registrato</div>`;
    $$("a[data-n]", box).forEach(x => x.onclick = e => { e.preventDefault(); schedaAccount(x.dataset.n); });
  }).catch(e => { const box = $("#cas-ip"); if (box) box.textContent = e.message; });
  $$("[data-a]", $("#cas-corpo")).forEach(b => b.onclick = async () => {
    const x = { account: a.nome }, ricarica = () => { PAGINE.account.dati = null; schedaAccount(a.nome); PAGINE.account.mostra?.(); };
    switch (b.dataset.a) {
      case "blocca":
        if (await conferma("Bloccare " + a.nome + "?", "L'account non potrà più accedere e i suoi personaggi online vengono disconnessi.", true, "Blocca")) { if (await azione("blocca", x)) ricarica(); }
        break;
      case "sblocca": if (await azione("sblocca", x)) ricarica(); break;
      case "livello": {
        const v = await dialogo({ titolo: "Livello di accesso di " + a.nome, testo: "Vale per tutti i personaggi dell'account.", campi: [{ nome: "l", etichetta: "Livello", tipo: "select", valore: a.livello, opzioni: LIVELLI.map(l => [l, LIVELLI_IT[l]]) }], conferma: "Applica" });
        if (v && v.l !== a.livello) { if (await azione("livello", { ...x, livello: v.l })) ricarica(); }
        break;
      }
      case "password": {
        const v = await dialogo({ titolo: "Nuova password per " + a.nome, testo: "Comunica la nuova password al giocatore per un canale sicuro.", campi: [
          { nome: "p1", etichetta: "Nuova password (almeno 6 caratteri)", tipo: "password" }, { nome: "p2", etichetta: "Ripeti", tipo: "password" }], conferma: "Cambia" });
        if (!v) break;
        if (v.p1.length < 6) { avviso("La password deve avere almeno 6 caratteri", true); break; }
        if (v.p1 !== v.p2) { avviso("Le due password non coincidono", true); break; }
        await azione("password", { ...x, nuova: v.p1 });
        break;
      }
      case "elimina": {
        const v = await dialogo({ titolo: "Eliminare " + a.nome + "?", testo: `Vengono eliminati l'account e <b>tutti i suoi personaggi</b>, con i loro oggetti. Non si può annullare (salvo ripristinare un backup).<br><br>Scrivi il nome dell'account per confermare.`, campi: [{ nome: "n", etichetta: "Nome dell'account" }], conferma: "Elimina definitivamente", pericolo: true });
        if (v && v.n === a.nome) { if (await azione("elimina-account", x)) { Cassetto.chiudi(); PAGINE.account.dati = null; PAGINE.account.mostra?.(); } }
        else if (v) avviso("Il nome non corrisponde: account non eliminato", true);
        break;
      }
    }
  });
}

// ============================================================================ GIOCATORI ONLINE
const ordina = (lista, chiave, dir) => lista.slice().sort((a, b) => { const x = a[chiave], y = b[chiave]; return (typeof x === "string" ? x.localeCompare(y || "") : (x ?? -1e9) - (y ?? -1e9)) * dir; });
function tabella(colonne, righe, stato, onOrd) {
  return `<div class="tab-wrap"><table class="t"><tr>${colonne.map(c => `<th class="${c.k ? "ord" : ""} ${c.num ? "num" : ""}" ${c.k ? `data-k="${c.k}"` : ""}>${c.t}${stato && stato.k === c.k ? (stato.d > 0 ? " ▲" : " ▼") : ""}</th>`).join("")}</tr>${righe}</table></div>`;
}
function collegaOrdinamento(box, stato, ridisegna) {
  $$("th[data-k]", box).forEach(th => th.onclick = () => { const k = th.dataset.k; stato.d = stato.k === k ? -stato.d : (["nome", "account", "regione", "livello"].includes(k) ? 1 : -1); stato.k = k; ridisegna(); });
}
PAGINE.giocatori = {
  ord: { k: "nome", d: 1 }, filtro: "", sel: new Set(),
  entra() {
    $("#pag-giocatori").innerHTML = `<div class="card"><div class="riga fra" style="margin-bottom:12px">
      <input id="g-filtro" placeholder="Filtra per nome, account, luogo o IP…" style="width:min(360px,100%)" value="${esc(this.filtro)}">
      <div class="azioni"><button class="btn" id="g-annuncio">📣 Annuncio a tutti</button><button class="btn" id="g-tutti">✉ Messaggio privato a tutti…</button></div></div>
      <div class="riga" id="g-gruppo" style="margin-bottom:10px;padding:8px 10px;border:1px solid var(--line2);border-radius:8px;background:#211b14" hidden>
        <b id="g-nsel"></b><span class="spazio" style="flex:1"></span>
        <button class="btn piccolo" data-g="messaggio">✉ Messaggio</button><button class="btn piccolo" data-g="clic">⇢ Teletrasporta con un clic</button><button class="btn piccolo" data-g="da-me">⇠ Portali da me</button>
        <button class="btn piccolo verde" data-g="cura">Cura</button><button class="btn piccolo verde" data-g="resuscita">Resuscita</button>
        <button class="btn piccolo rosso" data-g="prigione">⛓ Prigione…</button><button class="btn piccolo" data-g="nessuno">Deseleziona</button></div>
      <div id="g-tab"></div></div>`;
    $("#g-filtro").oninput = e => { this.filtro = e.target.value; this.giocatori(); };
    $("#g-annuncio").onclick = annuncioRapido;
    $("#g-tutti").onclick = () => this.messaggio(S.giocatori);
    $$("#g-gruppo [data-g]").forEach(b => b.onclick = () => this.gruppo(b.dataset.g));
    this.giocatori();
    if (S.acceso) gioco("giocatori").then(r => { if (r.ok) { S.giocatori = r.giocatori; dopoGiocatori(); } });
  },
  selezionati() { return S.giocatori.filter(g => this.sel.has(g.serial)); },
  async messaggio(lista) {
    if (!lista.length) { avviso("Nessun giocatore online", true); return; }
    const v = await dialogo({ titolo: `Messaggio privato a ${lista.length === 1 ? lista[0].nome : lista.length + " giocatori"}`, testo: "Ognuno lo riceve in gioco come messaggio personale e in una finestra.", campi: [{ nome: "t", etichetta: "Testo", tipo: "textarea", righe: 4 }], conferma: "Invia" });
    if (!v || !v.t.trim()) return;
    let ok = 0;
    for (const g of lista) { try { await api("api/admin/azione", { corpo: { tipo: "messaggio", serial: g.serial, testo: v.t.trim() }, silenzioso: true }); ok++; } catch {} }
    avviso(`Messaggio inviato a ${ok} di ${lista.length}`, !ok);
  },
  async gruppo(k) {
    const l = this.selezionati();
    if (k === "nessuno") { this.sel.clear(); this.giocatori(); return; }
    if (!l.length) return;
    if (k === "messaggio") return this.messaggio(l);
    if (k === "clic") { vai("mappa"); avviaTeletrasporto(l); return; }
    if (k === "da-me") { const io = await mioPersonaggio(); if (io) teletrasportaA(l.filter(g => g.serial !== io.serial), io.mappa, io.x, io.y, io.z); return; }
    if (k === "prigione") { const p = l.filter(g => g.livello === "Player"); if (p.length < l.length) avviso("Lo staff non può essere messo in prigione: escluso dalla selezione", true); if (p.length) await mandaInPrigione(p); return; }
    let ok = 0;
    for (const g of l) { try { await api("api/admin/azione", { corpo: { tipo: k, serial: g.serial }, silenzioso: true }); ok++; } catch {} }
    avviso(`${k === "cura" ? "Curati" : "Resuscitati"} ${ok} di ${l.length}${ok < l.length ? " (gli altri non ne avevano bisogno)" : ""}`);
  },
  giocatori() {
    const box = $("#g-tab"); if (!box) return;
    if (!S.acceso) { box.innerHTML = `<div class="vuoto">Il server è spento</div>`; $("#g-gruppo").hidden = true; return; }
    for (const s of [...this.sel]) if (!S.giocatori.some(g => g.serial === s)) this.sel.delete(s);
    const f = this.filtro.toLowerCase();
    const l = ordina(S.giocatori.filter(g => !f || [g.nome, g.account, g.regione, g.ip, nomeMappa(g.mappa)].some(v => (v || "").toLowerCase().includes(f))), this.ord.k, this.ord.d);
    const tutti = l.length && l.every(g => this.sel.has(g.serial));
    box.innerHTML = l.length ? tabella([{ t: `<input type="checkbox" id="g-tuttisel"${tutti ? " checked" : ""} title="Seleziona tutti">` }, { t: "Personaggio", k: "nome" }, { t: "Account", k: "account" }, { t: "Luogo", k: "regione" }, { t: "Salute" }, { t: "Abilità", k: "abilita_totale", num: 1 }, { t: "Ore", k: "ore_gioco", num: 1 }, { t: "IP" }],
      l.map(g => `<tr class="cliccabile" data-s="${g.serial}"><td style="width:28px"><input type="checkbox" data-c="${g.serial}"${this.sel.has(g.serial) ? " checked" : ""}></td>
        <td><b>${esc(g.nome)}</b>${mio(g) ? ' <span class="tag oro">tu</span>' : ""} ${g.livello !== "Player" ? livTag(g.livello) : ""}${!g.vivo ? ` <span class="tag rosso">morto</span>` : ""}${g.in_prigione ? ` <span class="tag rosso">in prigione</span>` : ""}${g.congelato ? ` <span class="tag blu">congelato</span>` : ""}${g.principiante ? ` <span class="tag verde">principiante</span>` : ""}${g.criminale ? ` <span class="tag rosso">criminale</span>` : ""}</td>
        <td>${esc(g.account)}</td><td><span class="muted">${esc(nomeMappa(g.mappa))}</span>${g.regione ? `<br><span style="font-size:12px">${esc(g.regione)}</span>` : ""}</td>
        <td style="min-width:90px"><div class="barra"><i style="width:${pct(g.pf, g.pf_max)}%"></i></div></td>
        <td class="num">${num(g.abilita_totale, 0)}</td><td class="num">${ore(g.ore_gioco)}</td><td class="dim" style="font-family:var(--mono);font-size:12px">${esc(g.ip || "")}</td></tr>`).join(""), this.ord)
      : `<div class="vuoto">${S.giocatori.length ? "Nessun giocatore corrisponde al filtro" : "Nessun giocatore connesso"}</div>`;
    collegaOrdinamento(box, this.ord, () => this.giocatori());
    $$("tr[data-s]", box).forEach(tr => tr.onclick = e => { if (e.target.matches("input")) return; schedaPersonaggio(+tr.dataset.s); });
    $$("input[data-c]", box).forEach(c => c.onchange = () => { c.checked ? this.sel.add(+c.dataset.c) : this.sel.delete(+c.dataset.c); this.barra(); });
    const ts = $("#g-tuttisel", box); if (ts) { ts.onclick = e => e.stopPropagation(); ts.onchange = () => { l.forEach(g => ts.checked ? this.sel.add(g.serial) : this.sel.delete(g.serial)); this.giocatori(); }; }
    this.barra();
  },
  barra() { const n = this.sel.size, b = $("#g-gruppo"); if (!b) return; b.hidden = !n; $("#g-nsel").textContent = `${n} selezionat${n === 1 ? "o" : "i"}`; },
  cambioStato() { this.giocatori(); },
};

// ============================================================================ ACCOUNT
PAGINE.account = {
  dati: null, elenco: [], ord: { k: "ultimo_accesso", d: -1 }, filtro: "", solo: "tutti",
  async carica(forza) {
    if (this.dati && !forza && Date.now() - this.dati.t < 15000) return;
    let r = S.acceso ? await gioco("account") : null;
    if (!r || !r.ok) { try { r = await api("api/admin/account-offline", { silenzioso: true }); } catch { r = { account: [] }; } }
    this.elenco = r.account.map(a => ({ ...a, n_personaggi: a.personaggi ? a.personaggi.length : a.n_personaggi }));
    this.dati = { t: Date.now() };
  },
  async entra() {
    $("#pag-account").innerHTML = `<div class="griglia g4" id="a-kpi" style="margin-bottom:16px"></div><div class="card">
      <div class="riga fra" style="margin-bottom:12px"><div class="riga">
        <input id="a-filtro" placeholder="Cerca account o personaggio…" style="width:min(300px,100%)" value="${esc(this.filtro)}">
        <select id="a-solo"><option value="tutti">Tutti</option><option value="staff">Solo staff</option><option value="bloccati">Solo bloccati</option><option value="recenti">Attivi negli ultimi 30 giorni</option><option value="mai">Senza personaggi</option></select></div>
        <span class="dim" id="a-conta"></span></div><div id="a-tab"><div class="vuoto">Caricamento…</div></div></div>`;
    $("#a-solo").value = this.solo;
    $("#a-filtro").oninput = e => { this.filtro = e.target.value; this.mostra(); };
    $("#a-solo").onchange = e => { this.solo = e.target.value; this.mostra(); };
    await this.carica(true); this.mostra();
  },
  cambioStato() { if (S.pagina === "account") this.carica(true).then(() => this.mostra()); },
  async mostra() {
    if (S.pagina !== "account") return;
    if (!this.dati) await this.carica(true);
    const box = $("#a-tab"); if (!box) return;
    const f = this.filtro.toLowerCase(), mese = Date.now() - 30 * 86400000;
    const l0 = this.elenco;
    const l = ordina(l0.filter(a => {
      if (this.solo === "staff" && a.livello === "Player") return false;
      if (this.solo === "bloccati" && !a.bloccato) return false;
      if (this.solo === "recenti" && !(Date.parse(a.ultimo_accesso) > mese)) return false;
      if (this.solo === "mai" && a.n_personaggi) return false;
      return !f || a.nome.toLowerCase().includes(f) || (a.personaggi || []).some(c => (c.nome || "").toLowerCase().includes(f));
    }).map(a => ({ ...a, _u: Date.parse(a.ultimo_accesso) || 0, _c: Date.parse(a.creato) || 0 })), this.ord.k === "ultimo_accesso" ? "_u" : this.ord.k === "creato" ? "_c" : this.ord.k, this.ord.d);
    $("#a-kpi").innerHTML = [["Account", l0.length], ["Attivi in 30 giorni", l0.filter(a => Date.parse(a.ultimo_accesso) > mese).length], ["Staff", l0.filter(a => a.livello !== "Player").length], ["Bloccati", l0.filter(a => a.bloccato).length]]
      .map(([t, v]) => `<div class="card kpi"><div class="l">${t}</div><div class="v">${num(v)}</div></div>`).join("");
    $("#a-conta").textContent = `${num(l.length)} di ${num(l0.length)}${S.acceso ? "" : " · server spento: dati letti dal file degli account"}`;
    const vis = l.slice(0, 400);
    box.innerHTML = tabella([{ t: "Account", k: "nome" }, { t: "Livello", k: "livello" }, { t: "Personaggi", k: "n_personaggi", num: 1 }, { t: "Creato", k: "creato" }, { t: "Ultimo accesso", k: "ultimo_accesso" }, ...(S.acceso ? [{ t: "Ore", k: "ore_totali", num: 1 }] : [])],
      vis.map(a => `<tr class="cliccabile" data-n="${esc(a.nome)}"><td><b>${esc(a.nome)}</b>${a.bloccato ? ` <span class="tag rosso">bloccato</span>` : ""}${(a.personaggi || []).some(c => c.online) ? ` <span class="tag verde">online</span>` : ""}
        ${a.personaggi && a.personaggi.length ? `<div class="dim" style="font-size:12px">${a.personaggi.map(c => esc(c.nome)).join(", ")}</div>` : ""}</td>
        <td>${livTag(a.livello)}</td><td class="num">${a.n_personaggi}</td><td>${data(a.creato, true)}</td><td>${data(a.ultimo_accesso, true)} <span class="dim">${fa(a.ultimo_accesso)}</span></td>${S.acceso ? `<td class="num">${ore(a.ore_totali)}</td>` : ""}</tr>`).join(""), this.ord)
      + (l.length > vis.length ? `<div class="dim" style="padding:10px">Mostrati i primi ${vis.length}: usa il filtro per restringere.</div>` : "");
    collegaOrdinamento(box, this.ord, () => this.mostra());
    $$("tr[data-n]", box).forEach(tr => tr.onclick = () => schedaAccount(tr.dataset.n));
  },
};

// ============================================================================ MODERAZIONE
PAGINE.moderazione = {
  entra() {
    $("#pag-moderazione").innerHTML = `<div class="griglia g2">
      <div class="card" style="grid-column:1/-1"><h3>Richieste di aiuto dei giocatori<span class="spazio"></span><button class="btn piccolo" id="m-agg">Aggiorna</button></h3><div id="m-pagine"></div></div>
      <div class="card"><h3>Annuncio a tutti</h3>
        <textarea id="m-testo" rows="3" placeholder="Es. Stasera alle 21 evento al castello di Britain!" style="width:100%"></textarea>
        <div class="riga fra" style="margin-top:10px"><select id="m-colore">${COLORI_ANNUNCIO.map(([v, t]) => `<option value="${v}">${t}</option>`).join("")}</select><button class="btn oro" id="m-invia">Invia annuncio</button></div>
        <div class="dim" style="font-size:12px;margin-top:8px">Per un messaggio privato apri la scheda di un giocatore.</div></div>
      <div class="card"><h3>Sorveglianza</h3><div id="m-sorv"></div></div>
      <div class="card" style="grid-column:1/-1"><h3>Prigione<span class="spazio"></span><button class="btn piccolo" id="m-cella">⌖ Vedi la prigione sulla mappa</button><button class="btn piccolo rosso" id="m-imprigiona">⛓ Metti in prigione…</button></h3><div id="m-prigione"></div></div>
      <div class="card" style="grid-column:1/-1"><h3>Account bloccati</h3><div id="m-bloccati"><div class="vuoto">Caricamento…</div></div></div>
      <div class="card" style="grid-column:1/-1"><h3>Account dallo stesso indirizzo</h3><div class="dim" style="font-size:12px;margin-bottom:8px">Indirizzi da cui hanno fatto accesso più account (dai salvataggi del gioco). Famiglie e coinquilini sono normali; servono per riconoscere chi aggira un blocco.</div><div id="m-ip"><div class="vuoto">Caricamento…</div></div></div>
    </div>`;
    $("#m-agg").onclick = () => this.pagine();
    $("#m-invia").onclick = async () => {
      const t = $("#m-testo").value.trim(); if (!t) return;
      if (await azione("annuncio", { testo: t, colore: parseInt($("#m-colore").value) })) $("#m-testo").value = "";
    };
    $("#m-imprigiona").onclick = async () => { const p = await scegliGiocatore("Chi mettere in prigione?"); if (p && await mandaInPrigione([p])) this.prigione(); };
    $("#m-cella").onclick = () => { const c = this.cella; if (c) { vai("mappa"); PAGINE.mappa.mostra(c.mappa, c.x, c.y); } };
    this.pagine(); this.giocatori(); this.bloccati(); this.prigione(); this.ipCondivisi();
  },
  async ipCondivisi() {
    const box = $("#m-ip"); if (!box) return;
    let r; try { r = await api("api/admin/ip", { silenzioso: true }); } catch (e) { mostraErrore(box, e.message, () => this.ipCondivisi()); return; }
    const bloccati = new Set((PAGINE.account.elenco || []).filter(a => a.bloccato).map(a => a.nome));
    box.innerHTML = r.condivisi.length ? `<table class="t"><tr><th>Indirizzo</th><th>Account</th></tr>${r.condivisi.map(c => `<tr><td style="font-family:var(--mono)">${esc(c.ip)}</td>
      <td>${c.account.map(x => `<a href="#" data-n="${esc(x)}">${esc(x)}</a>${bloccati.has(x) ? ` <span class="tag rosso">bloccato</span>` : ""}`).join(", ")}</td></tr>`).join("")}</table>`
      : `<div class="vuoto">Nessun indirizzo condiviso fra più account</div>`;
    $$("a[data-n]", box).forEach(x => x.onclick = e => { e.preventDefault(); schedaAccount(x.dataset.n); });
  },
  cella: null,
  async prigione() {
    const box = $("#m-prigione"); if (!box) return;
    if (!S.acceso) { box.innerHTML = `<div class="vuoto">Il server è spento</div>`; return; }
    const r = await gioco("prigione");
    if (!r.ok) { mostraErrore(box, r.errore, () => this.prigione()); return; }
    this.cella = { mappa: r.mappa, x: r.x, y: r.y };
    box.innerHTML = r.detenuti.length ? `<div class="tab-wrap"><table class="t"><tr><th>Personaggio</th><th>Motivo</th><th>Dal</th><th>Fine della pena</th><th>Da</th><th></th></tr>${r.detenuti.map(d => `<tr>
      <td><a href="#" data-s="${d.serial}">${esc(d.nome)}</a> ${d.online ? `<span class="tag verde">online</span>` : ""}<div class="dim" style="font-size:12px">${esc(d.account || "")} · prima era a ${esc(d.origine)}</div></td>
      <td>${esc(d.motivo || "—")}</td><td>${data(d.inizio)}</td><td>${d.residuo_min >= 0 ? `ancora ${durata(d.residuo_min * 60)} di gioco<div class="dim" style="font-size:12px">la pena scorre solo con l'account in gioco${d.online ? "" : " (ora è fuori gioco)"}</div>` : `<span class="tag rosso">senza scadenza</span>`}</td><td class="muted">${esc(d.autore || "—")}</td>
      <td style="white-space:nowrap;text-align:right"><button class="btn piccolo verde" data-l="${d.serial}">Libera</button></td></tr>`).join("")}</table></div>`
      : `<div class="vuoto">Nessuno è in prigione. La cella è a ${esc(nomeMappa(r.mappa))} ${r.x}, ${r.y}.</div>`;
    $$("a[data-s]", box).forEach(a => a.onclick = e => { e.preventDefault(); schedaPersonaggio(+a.dataset.s); });
    $$("[data-l]", box).forEach(b => b.onclick = async () => { if (await azione("libera", { serial: +b.dataset.l })) this.prigione(); });
  },
  cambioStato() { this.entra(); },
  async pagine() {
    const box = $("#m-pagine"); if (!box) return;
    if (!S.acceso) { box.innerHTML = `<div class="vuoto">Il server è spento</div>`; return; }
    const r = await gioco("pagine");
    if (!r.ok) { mostraErrore(box, r.errore, () => this.pagine()); return; }
    box.innerHTML = r.pagine.length ? `<div class="tab-wrap"><table class="t"><tr><th>Quando</th><th>Da</th><th>Tipo</th><th>Messaggio</th><th></th></tr>${r.pagine.map(p =>
      `<tr><td style="white-space:nowrap">${fa(p.inviata)}</td><td><a href="#" data-s="${p.serial}">${esc(p.mittente || "?")}</a></td><td><span class="tag">${esc(p.tipo)}</span></td>
       <td>${esc(p.messaggio)}${p.gestita_da ? `<div class="dim" style="font-size:12px">presa in carico da ${esc(p.gestita_da)}</div>` : ""}</td>
       <td style="white-space:nowrap"><button class="btn piccolo oro" data-r="${p.serial}" data-i="${esc(p.inviata)}" data-n="${esc(p.mittente || "")}">Rispondi e chiudi</button> <button class="btn piccolo" data-c="${p.serial}" data-i="${esc(p.inviata)}">Chiudi</button></td></tr>`).join("")}</table></div>`
      : `<div class="vuoto">Nessuna richiesta in attesa</div>`;
    $$("a[data-s]", box).forEach(a => a.onclick = e => { e.preventDefault(); schedaPersonaggio(+a.dataset.s); });
    $$("[data-r]", box).forEach(b => b.onclick = async () => {
      const v = await dialogo({ titolo: "Risposta a " + b.dataset.n, testo: "Il giocatore la riceve in gioco; la richiesta viene chiusa.", campi: [{ nome: "t", etichetta: "Risposta", tipo: "textarea", righe: 4 }], conferma: "Invia e chiudi" });
      if (v && v.t.trim()) { if (await azione("rispondi-pagina", { serial: +b.dataset.r, inviata: b.dataset.i, testo: v.t.trim() })) { this.pagine(); aggiornaStato(); } else this.pagine(); }
    });
    $$("[data-c]", box).forEach(b => b.onclick = async () => { await azione("rispondi-pagina", { serial: +b.dataset.c, inviata: b.dataset.i, testo: "" }); this.pagine(); aggiornaStato(); });
  },
  giocatori() {
    const box = $("#m-sorv"); if (!box) return;
    if (!S.acceso) { box.innerHTML = `<div class="vuoto">Il server è spento</div>`; return; }
    const crit = S.giocatori.filter(g => g.congelato || g.criminale || g.uccisioni >= 5 || !g.vivo);
    const perIp = {}; S.giocatori.forEach(g => { if (g.ip) (perIp[g.ip] = perIp[g.ip] || []).push(g); });
    const multi = Object.entries(perIp).filter(([, l]) => l.length > 1);
    box.innerHTML = (crit.length ? `<table class="t">${crit.map(g => `<tr class="cliccabile" data-s="${g.serial}"><td>${esc(g.nome)}</td><td>${[g.congelato && "congelato", g.criminale && "criminale", g.uccisioni >= 5 && `assassino (${g.uccisioni})`, !g.vivo && "morto"].filter(Boolean).map(t => `<span class="tag ${t === "congelato" ? "blu" : t === "morto" ? "" : "rosso"}">${t}</span>`).join(" ")}</td></tr>`).join("")}</table>`
      : `<div class="dim" style="margin-bottom:8px">Nessun giocatore congelato, criminale, assassino o morto.</div>`)
      + `<hr class="sep"><div class="muted" style="font-size:12.5px;margin-bottom:6px">Più personaggi dallo stesso IP</div>`
      + (multi.length ? multi.map(([ip, l]) => `<div style="margin-bottom:6px"><span style="font-family:var(--mono);font-size:12px">${esc(ip)}</span>: ${l.map(g => `<a href="#" data-s="${g.serial}">${esc(g.nome)}</a>`).join(", ")}</div>`).join("") : `<div class="dim">Nessuno</div>`);
    $$("[data-s]", box).forEach(x => x.onclick = e => { e.preventDefault(); schedaPersonaggio(+x.dataset.s); });
  },
  async bloccati() {
    await PAGINE.account.carica();
    const box = $("#m-bloccati"); if (!box) return;
    const l = PAGINE.account.elenco.filter(a => a.bloccato);
    box.innerHTML = l.length ? `<table class="t"><tr><th>Account</th><th>Ultimo accesso</th><th></th></tr>${l.map(a => `<tr><td><a href="#" data-n="${esc(a.nome)}">${esc(a.nome)}</a></td><td>${data(a.ultimo_accesso)}</td><td style="text-align:right"><button class="btn piccolo verde" data-u="${esc(a.nome)}"${S.acceso ? "" : " disabled"}>Sblocca</button></td></tr>`).join("")}</table>` : `<div class="vuoto">Nessun account bloccato</div>`;
    $$("a[data-n]", box).forEach(x => x.onclick = e => { e.preventDefault(); schedaAccount(x.dataset.n); });
    $$("[data-u]", box).forEach(b => b.onclick = async () => { if (await azione("sblocca", { account: b.dataset.u })) { PAGINE.account.dati = null; await PAGINE.account.carica(true); this.bloccati(); } });
  },
};

// ============================================================================ MAPPA
const TIPI_PIN = {
  interesse: { nome: "Punto di interesse", colore: "#d99a2b", simbolo: "★" },
  evento:    { nome: "Evento", colore: "#9b6ad6", simbolo: "⚑" },
  pericolo:  { nome: "Pericolo", colore: "#d2453a", simbolo: "!" },
  tesoro:    { nome: "Tesoro o premio", colore: "#c9a227", simbolo: "◆" },
  dungeon:   { nome: "Dungeon", colore: "#8a5a3c", simbolo: "▼" },
  citta:     { nome: "Città o servizio", colore: "#3f7fd0", simbolo: "⌂" },
  portale:   { nome: "Portale o passaggio", colore: "#2aa198", simbolo: "◎" },
  missione:  { nome: "Missione o PNG", colore: "#4f9d4f", simbolo: "?" },
  problema:  { nome: "Problema da risolvere", colore: "#e0662b", simbolo: "✖" },
  nota:      { nome: "Nota", colore: "#7c7468", simbolo: "✎" },
};
const icoPin = t => `<span class="pin-ico" style="background:${(TIPI_PIN[t] || TIPI_PIN.nota).colore}">${(TIPI_PIN[t] || TIPI_PIN.nota).simbolo}</span>`;
async function caricaLuoghi() {
  if (S.luoghi || !S.acceso) return;
  const r = await gioco("luoghi"); if (r.ok) S.luoghi = r.luoghi;
}
const mio = g => !!(S.io && g.account && g.account.toLowerCase() === S.io.nome.toLowerCase());
const mieiPersonaggi = () => S.giocatori.filter(mio);
function coloreGiocatore(g) {
  if (g.livello !== "Player") return "#e0a84f";
  if (!g.vivo) return "#9a9a9a";
  if (g.uccisioni >= 5) return "#e0473c";
  if (g.criminale) return "#b0b0b0";
  if (g.principiante) return "#6fd38a";
  return "#5aa0f0";
}

/* modalità "clic sulla mappa": teletrasporto, nuovo segnaposto, spostamento di un segnaposto */
function avviaModo(html, fn) {
  S.modo = fn; Mappa.mirino(true);
  const av = $("#mappa-avviso"); av.style.display = "block";
  av.innerHTML = `${html} · <a href="#" id="modo-annulla">annulla</a> (Esc)`;
  $("#modo-annulla").onclick = e => { e.preventDefault(); annullaModo(); };
}
function annullaModo() { S.modo = null; if (PAGINE.mappa.pronta) Mappa.mirino(false); $("#mappa-avviso").style.display = "none"; }
function avviaTeletrasporto(lista) {
  lista = [].concat(lista);
  avviaModo(`Clicca sulla mappa dove trasportare <b>${lista.length === 1 ? esc(lista[0].nome) : lista.length + " personaggi"}</b>`, w => teletrasportaA(lista, PAGINE.mappa.corrente, w.x, w.y));
}

/* teletrasporta uno o più personaggi in un punto; z assente = altezza del terreno */
async function teletrasportaA(lista, mappa, x, y, z, senzaConferma) {
  if (!lista.length) return;
  const chi = lista.length === 1 ? `<b>${esc(lista[0].nome)}</b>` : `<b>${lista.length} personaggi</b>`;
  if (!senzaConferma && !await conferma("Teletrasporto", `Trasportare ${chi} a ${esc(nomeMappa(mappa))} ${x}, ${y}${z != null ? ", " + z : ""}? Gli animali al seguito viaggiano con loro.`, false, "Teletrasporta")) return;
  let ok = 0;
  for (const p of lista) {
    try { await api("api/admin/azione", { corpo: { tipo: "teletrasporta", serial: p.serial, mappa, x, y, ...(z != null ? { z } : {}) }, silenzioso: lista.length > 1 }); ok++; } catch {}
  }
  avviso(lista.length === 1 ? (ok ? `${lista[0].nome} trasportato a ${nomeMappa(mappa)} ${x}, ${y}` : "Teletrasporto non riuscito") : `${ok} di ${lista.length} personaggi trasportati`, !ok);
  setTimeout(() => PAGINE.mappa.aggiornaGiocatori(), 600);
}

/* sceglie un giocatore online (i propri personaggi per primi) */
async function scegliGiocatore(titolo, testo, escludi) {
  const l = S.giocatori.filter(g => g.serial !== escludi).sort((a, b) => (mio(b) - mio(a)) || a.nome.localeCompare(b.nome));
  if (!l.length) { avviso("Nessun giocatore online", true); return null; }
  const v = await dialogo({ titolo, testo, campi: [{ nome: "s", etichetta: "Personaggio", tipo: "select", opzioni: l.map(g => [g.serial, (mio(g) ? "★ " : "") + g.nome + (mio(g) ? " (tuo)" : "") + " — " + nomeMappa(g.mappa)]) }], conferma: "Continua" });
  return v ? l.find(g => g.serial === +v.s) : null;
}
/* il personaggio dell'admin collegato: il primo dei suoi online, oppure scelta se più d'uno */
async function mioPersonaggio() {
  const l = mieiPersonaggi();
  if (l.length === 1) return l[0];
  if (!l.length) { avviso(`Nessun personaggio dell'account ${S.io.nome} è in gioco: entra nel gioco con il client per usare questa funzione`, true); return null; }
  const v = await dialogo({ titolo: "Quale tuo personaggio?", campi: [{ nome: "s", etichetta: "Personaggio", tipo: "select", opzioni: l.map(g => [g.serial, g.nome]) }], conferma: "Continua" });
  return v ? l.find(g => g.serial === +v.s) : null;
}

/* segnaposti */
async function caricaSegnaposti() {
  try { S.segnaposti = (await api("api/admin/segnaposti", { silenzioso: true })).segnaposti; S.segnapostiT = Date.now(); } catch { return; }
  PAGINE.mappa.aggiornaSegnaposti();
}
async function modificaSegnaposto(q, pos) {
  const nuovo = !q;
  q = q || { tipo: "interesse", titolo: "", nota: "", raggio: 0, ...pos };
  const v = await dialogo({
    titolo: nuovo ? "Nuovo segnaposto" : "Modifica segnaposto",
    testo: `${esc(nomeMappa(q.mappa))} · ${q.x}, ${q.y}. I segnaposti sono visibili a tutti gli amministratori del pannello, non ai giocatori.`,
    campi: [
      { nome: "titolo", etichetta: "Titolo", valore: q.titolo, obbligatorio: true },
      { nome: "tipo", etichetta: "Tipo", tipo: "select", valore: q.tipo, opzioni: Object.entries(TIPI_PIN).map(([k, t]) => [k, t.simbolo + "  " + t.nome]) },
      { nome: "nota", etichetta: "Nota", tipo: "textarea", righe: 4, valore: q.nota },
      { nome: "raggio", etichetta: "Area attorno al punto (raggio in caselle, 0 = nessuna)", tipo: "number", min: 0, max: 2000, valore: q.raggio || 0 }],
    conferma: nuovo ? "Aggiungi" : "Salva",
  });
  if (!v || !v.titolo.trim()) return null;
  try {
    const r = await api(nuovo ? "api/admin/segnaposti" : "api/admin/segnaposti/" + q.id, { corpo: { ...(nuovo ? { mappa: q.mappa, x: q.x, y: q.y } : {}), titolo: v.titolo, tipo: v.tipo, nota: v.nota, raggio: +v.raggio || 0 } });
    avviso(nuovo ? "Segnaposto aggiunto" : "Segnaposto aggiornato");
    await caricaSegnaposti();
    return r.segnaposto;
  } catch { return null; }
}
function schedaSegnaposto(q) {
  const t = TIPI_PIN[q.tipo] || TIPI_PIN.nota;
  Cassetto.apri(q.titolo, `<div class="pin-scheda">
    <div class="riga">${icoPin(q.tipo)} <b>${esc(t.nome)}</b></div>
    ${q.nota ? `<div class="nota">${esc(q.nota)}</div>` : `<div class="dim" style="margin:10px 0">Nessuna nota</div>`}
    <dl class="dl"><dt>Posizione</dt><dd>${esc(nomeMappa(q.mappa))} · ${q.x}, ${q.y}</dd>
      ${q.raggio ? `<dt>Area</dt><dd>raggio ${q.raggio} caselle</dd>` : ""}
      <dt>Creato</dt><dd>${data(q.creato)} da ${esc(q.autore || "—")}</dd>
      ${q.modificato ? `<dt>Modificato</dt><dd>${data(q.modificato)} da ${esc(q.modificato_da || "—")}</dd>` : ""}</dl>
    <hr class="sep">
    <div class="azioni" style="margin-bottom:8px"><button class="btn piccolo" data-p="centra">⌖ Centra</button><button class="btn piccolo" data-p="modifica">✎ Modifica</button><button class="btn piccolo" data-p="sposta">✥ Sposta con un clic</button><button class="btn piccolo" data-p="copia">⧉ Copia coordinate</button></div>
    <div class="azioni" style="margin-bottom:8px"><button class="btn piccolo" data-p="io"${S.acceso ? "" : " disabled"}>⇢ Portaci il mio personaggio</button><button class="btn piccolo" data-p="giocatore"${S.acceso ? "" : " disabled"}>⇢ Portaci un giocatore…</button></div>
    <div class="azioni"><button class="btn piccolo rosso" data-p="elimina">Elimina</button></div></div>`);
  Cassetto.chiave = "s" + q.id;
  $$("[data-p]", $("#cas-corpo")).forEach(b => b.onclick = async () => {
    switch (b.dataset.p) {
      case "centra": vai("mappa"); PAGINE.mappa.mostra(q.mappa, q.x, q.y); Mappa.selezionaPin(q.id); break;
      case "modifica": { const n = await modificaSegnaposto(q); if (n) schedaSegnaposto(n); break; }
      case "sposta":
        vai("mappa"); PAGINE.mappa.mostra(q.mappa, q.x, q.y); Cassetto.chiudi();
        avviaModo(`Clicca sul nuovo punto per <b>${esc(q.titolo)}</b>`, async w => {
          try { await api("api/admin/segnaposti/" + q.id, { corpo: { mappa: PAGINE.mappa.corrente, x: w.x, y: w.y } }); avviso("Segnaposto spostato"); caricaSegnaposti(); } catch {}
        });
        break;
      case "copia": copia(`${q.x} ${q.y}`); break;
      case "io": { const p = await mioPersonaggio(); if (p) teletrasportaA([p], q.mappa, q.x, q.y); break; }
      case "giocatore": { const p = await scegliGiocatore("Chi portare a " + q.titolo + "?"); if (p) teletrasportaA([p], q.mappa, q.x, q.y); break; }
      case "elimina":
        if (await conferma("Eliminare il segnaposto?", `<b>${esc(q.titolo)}</b> verrà rimosso per tutti gli amministratori.`, true, "Elimina")) {
          try { await api("api/admin/segnaposti/" + q.id, { corpo: { elimina: true } }); avviso("Segnaposto eliminato"); Cassetto.chiudi(); caricaSegnaposti(); } catch {}
        }
        break;
    }
  });
}
const linkMappa = (id, x, y) => `${location.origin}${location.pathname}#mappa/${id}/${Math.round(x)}/${Math.round(y)}`;

/* Storico di moderazione (azioni del pannello e note) di un account o di un personaggio. */
async function storicoModerazione(box, account, serial) {
  if (!box) return;
  const q = {}; if (account) q.account = account; if (serial) q.serial = serial;
  let r; try { r = await api("api/admin/storico?" + new URLSearchParams(q), { silenzioso: true }); } catch (e) { mostraErrore(box, e.message, () => storicoModerazione(box, account, serial)); return; }
  const testo = v => {
    const d = v.dettagli || {};
    const parti = [];
    if (d.testo) parti.push(esc(d.testo));
    if (d.minuti != null && v.azione === "prigione") parti.push(d.minuti > 0 ? `${num(d.minuti)} minuti` : "senza scadenza");
    if (d.livello) parti.push(esc(LIVELLI_IT[d.livello] || d.livello));
    if (d.quantita) parti.push(`${num(d.quantita)} monete`);
    return parti.join(" · ");
  };
  box.innerHTML = r.voci.length ? `<table class="t">${r.voci.map(v => `<tr><td style="white-space:nowrap" class="dim">${data(v.ts)}</td>
      <td>${v.azione === "nota" ? `<span class="tag oro">nota</span>` : esc(AZIONI_IT[v.azione] || v.azione)}${v.esito !== "ok" ? ` <span class="tag rosso">${esc(v.esito)}</span>` : ""}<div style="font-size:12.5px">${testo(v)}</div></td>
      <td class="dim" style="font-size:12px">${esc(v.utente || "—")}</td></tr>`).join("")}</table>` : `<div class="dim">Nessuna azione registrata</div>`;
}

async function aggiungiNota(account, serial, poi) {
  const v = await dialogo({ titolo: "Nota di moderazione", testo: `Resta nello storico dell'account ${esc(account)}, visibile solo allo staff nel pannello.`,
    campi: [{ nome: "t", etichetta: "Nota", tipo: "textarea", righe: 4 }], conferma: "Aggiungi" });
  if (!v || !v.t.trim()) return;
  try { const r = await api("api/admin/nota", { corpo: { account, serial, testo: v.t.trim() } }); avviso(r.messaggio); poi && poi(); } catch {}
}

/* Zaino o banca di un personaggio, con i contenitori annidati (sola lettura). */
async function mostraContenuto(p, dove) {
  const r = await gioco("contenuto", { serial: p.serial, dove });
  if (!r.ok) { avviso(r.errore, true); return; }
  const righe = r.oggetti.map(o => `<tr><td style="padding-left:${8 + o.livello * 18}px">${o.contenitore ? "📦 " : ""}${esc(o.nome)}${o.valore ? ` <span class="dim">(${num(o.valore)} monete)</span>` : ""}</td>
    <td class="num">${o.quantita > 1 ? num(o.quantita) : ""}</td><td class="dim" style="font-size:11.5px">${o.contenitore ? `${num(o.dentro)} oggetti` : esc(o.tipo)}</td></tr>`).join("");
  await dialogo({ titolo: `${dove === "banca" ? "Banca" : "Zaino"} di ${p.nome}`,
    testo: `${num(r.oggetti.length)} oggetti${r.troncato ? " (mostrati i primi 600)" : ""}${dove === "banca" ? ` · saldo ${num(r.oro_banca)} monete` : ""}. Sola lettura.<div class="tab-wrap" style="max-height:55vh;overflow-y:auto;margin-top:10px"><table class="t">${righe || `<tr><td class="dim">Vuoto</td></tr>`}</table></div>`,
    conferma: "Chiudi", annulla: null });
}

function copia(testo) {
  (navigator.clipboard?.writeText(testo) || Promise.reject()).then(() => avviso("Copiato: " + testo), () => avviso("Coordinate: " + testo));
}

/* menu contestuale della mappa (tasto destro o pressione lunga) */
function menuMappa(w, sx, sy) {
  const m = $("#mappa-menu"), id = PAGINE.mappa.corrente, miei = mieiPersonaggi(), on = S.acceso;
  const voce = (k, testo, dis) => `<button data-m="${k}"${dis ? " disabled style=\"opacity:.4\"" : ""}>${testo}</button>`;
  m.innerHTML = `<div class="t">${esc(nomeMappa(id))} · ${w.x}, ${w.y}</div>
    ${voce("pin", "📍 Aggiungi un segnaposto qui")}
    ${voce("io", `⇢ Porta qui il mio personaggio${miei.length === 1 ? " (" + esc(miei[0].nome) + ")" : ""}`, !on || !miei.length)}
    ${voce("uno", "⇢ Teletrasporta qui un giocatore…", !on || !S.giocatori.length)}
    ${voce("tutti", "⇢ Porta qui tutti i giocatori…", !on || !S.giocatori.length)}
    ${voce("zoom", "⌖ Centra e ingrandisci qui")}
    ${voce("copia", "⧉ Copia le coordinate")}
    ${voce("link", "🔗 Copia il link a questo punto")}`;
  m.hidden = false;
  const r = m.getBoundingClientRect();
  m.style.left = Math.min(sx, innerWidth - r.width - 8) + "px"; m.style.top = Math.min(sy, innerHeight - r.height - 8) + "px";
  const chiudi = () => { m.hidden = true; document.removeEventListener("pointerdown", fuori, true); };
  const fuori = e => { if (!m.contains(e.target)) chiudi(); };
  setTimeout(() => document.addEventListener("pointerdown", fuori, true), 0);
  $$("[data-m]", m).forEach(b => b.onclick = async () => {
    chiudi();
    switch (b.dataset.m) {
      case "pin": { const n = await modificaSegnaposto(null, { mappa: id, x: w.x, y: w.y }); if (n) Mappa.selezionaPin(n.id); break; }
      case "io": { const p = await mioPersonaggio(); if (p) teletrasportaA([p], id, w.x, w.y); break; }
      case "uno": { const p = await scegliGiocatore("Chi teletrasportare qui?", `${esc(nomeMappa(id))} · ${w.x}, ${w.y}`); if (p) teletrasportaA([p], id, w.x, w.y, null, true); break; }
      case "tutti": {
        const v = await dialogo({ titolo: "Portare qui tutti i giocatori?", testo: `${esc(nomeMappa(id))} · ${w.x}, ${w.y}. Utile per raduni ed eventi.`, campi: [
          { nome: "staff", etichetta: "Includi lo staff", tipo: "checkbox", valore: false },
          { nome: "avviso", etichetta: "Avvisali con un messaggio prima del viaggio", tipo: "checkbox", valore: true }], conferma: "Teletrasporta tutti", pericolo: true });
        if (!v) break;
        const l = S.giocatori.filter(g => v.staff || g.livello === "Player");
        if (v.avviso) for (const g of l) await api("api/admin/azione", { corpo: { tipo: "messaggio", serial: g.serial, testo: "Lo staff ti sta trasportando in un luogo speciale!" }, silenzioso: true }).catch(() => {});
        teletrasportaA(l, id, w.x, w.y, null, true);
        break;
      }
      case "zoom": Mappa.centra(w.x, w.y, Math.max(Mappa.scala * 2, 2)); break;
      case "copia": copia(`${w.x} ${w.y}`); break;
      case "link": copia(linkMappa(id, w.x, w.y)); break;
    }
  });
}

PAGINE.mappa = {
  pronta: false, corrente: null, oggetti: {}, scheda: "giocatori",
  async entra() {
    if (!this.pronta) {
      this.pronta = true;
      Mappa.init($("#mappa-canvas"), {
        tipiPin: TIPI_PIN,
        suMovimento: w => { $("#mappa-coord").textContent = `${Math.round(w.x)}, ${Math.round(w.y)} · ${nomeMappa(this.corrente)}`; },
        suMarcatore: m => schedaPersonaggio(m.id),
        suPin: q => schedaSegnaposto(q),
        suMenu: (w, sx, sy) => { if (!S.modo) menuMappa(w, sx, sy); },
        suClick: async w => { if (!S.modo) { $("#mappa-menu").hidden = true; return; } const fn = S.modo; annullaModo(); await fn(w); },
      });
      const sel = $("#mappa-scelta");
      sel.innerHTML = S.mappe.map(m => `<option value="${m.id}">${esc(m.nome)}</option>`).join("");
      sel.onchange = () => this.scegli(+sel.value);
      for (const k of ["giocatori", "luoghi", "case", "griglia", "segnaposti"]) $("#liv-" + k).onchange = e => { Mappa.livello(k, e.target.checked); if (k === "case" && e.target.checked) this.caricaOggetti(); if (k === "luoghi" && e.target.checked) this.caricaLuoghi(); };
      $("#zoom-piu").onclick = () => Mappa.zoom(2); $("#zoom-meno").onclick = () => Mappa.zoom(0.5); $("#zoom-tutto").onclick = () => Mappa.adatta();
      $("#mappa-cerca").onchange = () => this.cerca($("#mappa-cerca").value);
      $("#mappa-cerca").onkeydown = e => { if (e.key === "Enter") this.cerca(e.target.value); };
      $("#pin-nuovo").onclick = () => avviaModo("Clicca sulla mappa dove mettere il nuovo segnaposto", async w => { const n = await modificaSegnaposto(null, { mappa: this.corrente, x: w.x, y: w.y }); if (n) Mappa.selezionaPin(n.id); });
      $("#pin-tipi").innerHTML = Object.entries(TIPI_PIN).map(([k, t]) => `<button data-t="${k}" title="${esc(t.nome)}">${icoPin(k)}${esc(t.nome.split(" ")[0])}</button>`).join("");
      $$("#pin-tipi [data-t]").forEach(b => b.onclick = () => { b.classList.toggle("spento"); Mappa.nascondiTipo(b.dataset.t, b.classList.contains("spento")); });
      $$(".mappa-schede [data-sch]").forEach(b => b.onclick = () => {
        this.scheda = b.dataset.sch;
        $$(".mappa-schede [data-sch]").forEach(x => x.classList.toggle("attiva", x === b));
        $("#mappa-elenco").hidden = this.scheda !== "giocatori"; $("#pin-elenco").hidden = this.scheda !== "segnaposti";
      });
      if (!S.mappe.length) { $("#mappa-avviso").style.display = "block"; $("#mappa-avviso").textContent = "Tasselli della mappa non trovati: esegui strumenti/genera_mappe.py"; return; }
      this.scegli(S.mappe[0].id);
    }
    this.aggiornaGiocatori(); this.caricaLuoghi(); caricaSegnaposti();
  },
  scegli(id) {
    const info = S.mappe.find(m => m.id === id); if (!info) return;
    this.corrente = id; $("#mappa-scelta").value = id;
    if (Mappa.info !== info) Mappa.imposta(info);
    this.giocatori(); this.aggiornaLuoghi(); this.aggiornaSegnaposti();
    if ($("#liv-case").checked) this.caricaOggetti();
  },
  mostra(id, x, y, serial) {
    const vai = () => { if (this.corrente !== id) this.scegli(id); Mappa.centra(x, y, Math.max(Mappa.scala, 2)); if (serial) Mappa.evidenzia(serial); };
    if (!this.pronta) this.entra().then(vai); else vai();
  },
  async aggiornaGiocatori() { if (S.acceso) { const r = await gioco("giocatori"); if (r.ok) { S.giocatori = r.giocatori; dopoGiocatori(); } } this.giocatori(); },
  async caricaLuoghi() { await caricaLuoghi(); this.aggiornaLuoghi(); },
  aggiornaLuoghi() {
    const l = (S.luoghi || []).filter(x => x.mappa === this.corrente);
    Mappa.luoghi(l);
    $("#mappa-luoghi").innerHTML = [...S.giocatori.map(g => `<option value="${esc(g.nome)}">giocatore</option>`),
      ...(S.segnaposti || []).map(q => `<option value="${esc(q.titolo)}">segnaposto</option>`), ...l.map(x => `<option value="${esc(x.nome)}"></option>`)].join("");
  },
  aggiornaSegnaposti() {
    if (!this.pronta) return;
    const tutti = S.segnaposti || [], qui = tutti.filter(q => q.mappa === this.corrente);
    Mappa.segnaposti(qui);
    $("#pin-conta").textContent = tutti.length ? `(${tutti.length})` : "";
    const voce = q => `<div class="g" data-q="${q.id}">${icoPin(q.tipo)}<span style="flex:1;min-width:0;overflow:hidden;text-overflow:ellipsis;white-space:nowrap">${esc(q.titolo)}</span><span class="dim" style="font-size:11px">${q.x},${q.y}</span></div>`;
    const altrove = {}; tutti.filter(q => q.mappa !== this.corrente).forEach(q => (altrove[q.mappa] = altrove[q.mappa] || []).push(q));
    $("#pin-elenco").innerHTML = !tutti.length ? `<div class="dim" style="font-size:12.5px;padding:4px">Nessun segnaposto. Usa «＋ Segnaposto» o il tasto destro sulla mappa.</div>` :
      `<div class="muted" style="font-size:12px;margin-bottom:4px">Qui (${qui.length})</div>${qui.map(voce).join("") || `<div class="dim" style="font-size:12px">nessuno</div>`}`
      + Object.entries(altrove).map(([id, l]) => `<div class="muted" style="font-size:12px;margin:8px 0 4px">${esc(nomeMappa(+id))} (${l.length})</div>${l.map(voce).join("")}`).join("");
    $$("#pin-elenco [data-q]").forEach(d => d.onclick = () => { const q = tutti.find(x => x.id === d.dataset.q); if (q) { this.mostra(q.mappa, q.x, q.y); Mappa.selezionaPin(q.id); schedaSegnaposto(q); } });
    this.aggiornaLuoghi();
  },
  async caricaOggetti() {
    if (!S.acceso) return;
    const id = this.corrente;
    if (!this.oggetti[id]) { const r = await gioco("oggetti-mappa", { mappa: id }); if (r.ok) this.oggetti[id] = r.oggetti; }
    if (this.corrente === id) Mappa.oggetti(this.oggetti[id] || []);
  },
  cerca(q) {
    q = q.trim().toLowerCase(); if (!q) return;
    const trova = (l, f) => l.find(x => f(x) === q) || l.find(x => f(x).startsWith(q)) || l.find(x => f(x).includes(q));
    const g = trova(S.giocatori, x => x.nome.toLowerCase());
    if (g) { this.mostra(g.mappa, g.x, g.y, g.serial); return; }
    const p = trova(S.segnaposti || [], x => x.titolo.toLowerCase());
    if (p) { this.mostra(p.mappa, p.x, p.y); Mappa.selezionaPin(p.id); schedaSegnaposto(p); return; }
    const nome = x => x.nome.toLowerCase().replace(/^the (town|city|village) of /, "").replace(/^the /, "");
    const luoghi = S.luoghi || [];
    const l = trova(luoghi.filter(x => x.mappa === this.corrente), nome) || trova(luoghi, nome);
    if (l) { this.mostra(l.mappa, l.x, l.y); if (!$("#liv-luoghi").checked) { $("#liv-luoghi").checked = true; Mappa.livello("luoghi", true); } return; }
    avviso("Nessun luogo, segnaposto o giocatore trovato", true);
  },
  giocatori() {
    if (!this.pronta || this.corrente == null) return;
    if (Date.now() - (S.segnapostiT || 0) > 20000) caricaSegnaposti();   // i segnaposti sono condivisi tra gli admin
    const qui = S.giocatori.filter(g => g.mappa === this.corrente);
    Mappa.marcatori(qui.map(g => ({ id: g.serial, x: g.x, y: g.y, etichetta: g.nome + (mio(g) ? " (tu)" : ""), colore: coloreGiocatore(g), mio: mio(g) })));
    const altrove = {}; S.giocatori.filter(g => g.mappa !== this.corrente).forEach(g => (altrove[g.mappa] = altrove[g.mappa] || []).push(g));
    const voce = g => `<div class="g" data-s="${g.serial}"><span class="punto" style="background:${coloreGiocatore(g)}${mio(g) ? ";box-shadow:0 0 0 2px #f3c77d" : ""}"></span><span style="flex:1;min-width:0;overflow:hidden;text-overflow:ellipsis;white-space:nowrap">${esc(g.nome)}${mio(g) ? ' <span class="tag oro">tu</span>' : ""}</span><span class="dim" style="font-size:11px">${g.x},${g.y}</span></div>`;
    $("#mappa-elenco").innerHTML = !S.acceso ? `<div class="dim">Server spento</div>` :
      `<div class="muted" style="font-size:12px;margin-bottom:4px">Qui (${qui.length})</div>${qui.map(voce).join("") || `<div class="dim" style="font-size:12px">nessuno</div>`}`
      + Object.entries(altrove).map(([id, l]) => `<div class="muted" style="font-size:12px;margin:8px 0 4px">${esc(nomeMappa(+id))} (${l.length})</div>${l.map(voce).join("")}`).join("")
      + `<div class="dim" style="font-size:11.5px;margin-top:10px;line-height:1.5"><span class="punto" style="background:#e0a84f"></span> staff · <span class="punto" style="background:#6fd38a"></span> principiante · <span class="punto" style="background:#5aa0f0"></span> giocatore · <span class="punto" style="background:#e0473c"></span> assassino · <span class="punto" style="background:#9a9a9a"></span> morto</div>`;
    $$("#mappa-elenco [data-s]").forEach(d => d.onclick = () => { const g = S.giocatori.find(x => x.serial === +d.dataset.s); if (g) { this.mostra(g.mappa, g.x, g.y, g.serial); schedaPersonaggio(g.serial); } });
  },
  esci() { if (S.modo) annullaModo(); $("#mappa-menu").hidden = true; },
  cambioStato() { this.oggetti = {}; if (!S.acceso) S.luoghi = null; this.aggiornaGiocatori(); this.caricaLuoghi(); },
};

// ============================================================================ CONSOLE
PAGINE.console = {
  ultima: 0, storia: [], pos: 0, timer: null,
  entra() {
    $("#pag-console").innerHTML = `<div class="card">
      <div class="console" id="c-log"></div>
      <form class="riga" id="c-form" style="margin-top:10px"><input id="c-cmd" placeholder="Comando della console del server (es. help, online, save)…" style="flex:1;font-family:var(--mono)" autocomplete="off"><button class="btn oro">Invia</button></form>
      <div class="riga fra dim" style="font-size:12px;margin-top:8px"><span>Per spegnere o riavviare usa i pulsanti della Panoramica: salvano il mondo e avvisano i giocatori.</span>
      <label><input type="checkbox" id="c-segui" checked> segui le nuove righe</label></div></div>`;
    this.ultima = 0; $("#c-log").innerHTML = "";
    $("#c-form").onsubmit = async e => {
      e.preventDefault(); const c = $("#c-cmd").value.trim(); if (!c) return;
      this.storia.push(c); this.pos = this.storia.length; $("#c-cmd").value = "";
      try { await api("api/admin/console", { corpo: { comando: c } }); this.leggi(); } catch {}
    };
    $("#c-cmd").onkeydown = e => {
      if (e.key === "ArrowUp" && this.pos > 0) { this.pos--; e.target.value = this.storia[this.pos]; e.preventDefault(); }
      if (e.key === "ArrowDown") { this.pos = Math.min(this.storia.length, this.pos + 1); e.target.value = this.storia[this.pos] || ""; e.preventDefault(); }
    };
    this.leggi(); clearInterval(this.timer); this.timer = setInterval(() => this.leggi(), 1500);
  },
  esci() { clearInterval(this.timer); },
  async leggi() {
    let r; try { r = await api("api/admin/console?dopo=" + this.ultima, { silenzioso: true }); } catch { return; }
    const box = $("#c-log"); if (!box || !r.righe.length) return;
    if (r.ultima < this.ultima) { box.innerHTML = ""; }
    const fr = document.createDocumentFragment();
    for (const x of r.righe) {
      const d = document.createElement("div");
      d.className = x.src === "pannello" ? "pannello" : x.src === "console" ? "console-c" : /error|exception|errore|fail/i.test(x.testo) ? "err" : "";
      d.innerHTML = `<span class="ts">${new Date(x.ts * 1000).toLocaleTimeString("it-IT")}</span>${esc(x.testo)}`;
      fr.appendChild(d);
    }
    box.appendChild(fr);
    while (box.childElementCount > 3000) box.firstChild.remove();
    this.ultima = r.ultima;
    if ($("#c-segui").checked) box.scrollTop = box.scrollHeight;
  },
};

// ============================================================================ STATO DEL MONDO
PAGINE.mondo = {
  async entra() {
    const pg = $("#pag-mondo");
    if (!S.acceso) { pg.innerHTML = `<div class="card"><div class="vuoto">Il server è spento: le informazioni sul mondo sono disponibili quando è acceso.</div></div>`; return; }
    pg.innerHTML = `<div class="vuoto">Conteggio di creature e oggetti in corso…</div>`;
    const r = await gioco("mondo");
    if (!r.ok) { mostraErrore(pg, r.errore, () => this.entra(), true); return; }
    const k = (l, v) => `<div class="card kpi"><div class="l">${l}</div><div class="v">${num(v)}</div></div>`;
    const tot = r.mappe.reduce((a, m) => ({ g: a.g + m.giocatori, c: a.c + m.creature, p: a.p + m.png, o: a.o + m.oggetti }), { g: 0, c: 0, p: 0, o: 0 });
    const mappe = r.mappe.slice().sort((a, b) => b.creature - a.creature);
    pg.innerHTML = `<div class="griglia g6" style="margin-bottom:16px">${k("Creature selvatiche", tot.c)}${k("Animali domestici", r.animali_domestici)}${k("Mercanti", r.venditori)}${k("Case", r.case)}${k("Barche", r.barche)}${k("Gilde", r.gilde)}</div>
      <div class="griglia g2">
        <div class="card"><h3>Le terre</h3><div class="tab-wrap"><table class="t"><tr><th>Terra</th><th class="num">Giocatori</th><th class="num">Creature</th><th class="num">PNG</th><th class="num">Oggetti</th></tr>
          ${mappe.map(m => `<tr class="cliccabile" data-m="${m.id}"><td>${esc(nomeMappa(m.id))}</td><td class="num">${num(m.giocatori)}</td><td class="num">${num(m.creature)}</td><td class="num">${num(m.png)}</td><td class="num">${num(m.oggetti)}</td></tr>`).join("")}
          <tr><td><b>Totale</b></td><td class="num"><b>${num(tot.g)}</b></td><td class="num"><b>${num(tot.c)}</b></td><td class="num"><b>${num(tot.p)}</b></td><td class="num"><b>${num(tot.o)}</b></td></tr></table></div>
          <div class="dim" style="font-size:12px;margin-top:6px">Clic su una terra per aprirla sulla mappa.</div></div>
        <div class="card"><h3>Creature per terra</h3><div class="grafico" id="w-terre" style="height:300px"></div></div>
        <div class="card" style="grid-column:1/-1"><h3>Le 25 creature più numerose</h3><div class="grafico" id="w-creature" style="height:320px"></div></div>
      </div>`;
    $$("tr[data-m]", pg).forEach(tr => tr.onclick = () => { vai("mappa"); PAGINE.mappa.scegli(+tr.dataset.m); });
    Grafici.barre($("#w-terre"), mappe.filter(m => S.mappe.some(x => x.id === m.id)).map(m => ({ etichetta: nomeMappa(m.id), valore: m.creature })), { ruota: true });
    Grafici.barre($("#w-creature"), r.creature_piu_numerose.map(c => ({ etichetta: c.tipo, valore: c.numero })), { ruota: true, colore: "#c4473c" });
  },
  cambioStato() { this.entra(); },
};

// ============================================================================ STATISTICHE
PAGINE.statistiche = {
  periodo: "24h",
  async entra() {
    const pg = $("#pag-statistiche");
    pg.innerHTML = `<div class="riga fra" style="margin-bottom:14px"><div class="azioni" id="s-per">${[["6h", "6 ore"], ["24h", "24 ore"], ["7g", "7 giorni"], ["30g", "30 giorni"], ["1a", "1 anno"]].map(([k, t]) => `<button class="btn piccolo ${k === this.periodo ? "oro" : ""}" data-p="${k}">${t}</button>`).join("")}</div>
      <span class="dim" style="font-size:12px">Campioni raccolti dal pannello ogni minuto mentre il server è acceso.</span></div><div id="s-corpo"><div class="vuoto">Caricamento…</div></div>`;
    $$("#s-per [data-p]").forEach(b => b.onclick = () => { this.periodo = b.dataset.p; this.entra(); });
    let r; try { r = await api("api/admin/statistiche?periodo=" + this.periodo, { silenzioso: true }); } catch (e) { mostraErrore($("#s-corpo"), e.message, () => this.entra()); return; }
    const s = r.serie, R = r.riepilogo, P = (k, f = x => x) => s.map(c => [c.ts, f(c[k])]);
    const k = (l, v, sub) => `<div class="card kpi"><div class="l">${l}</div><div class="v">${v}</div>${sub ? `<div class="s">${sub}</div>` : ""}</div>`;
    const maxOra = Math.max(1, ...Object.values(R.per_ora || {}));
    $("#s-corpo").innerHTML = `<div class="griglia g4" style="margin-bottom:16px">
        ${k("Picco di giocatori", num(R.picco_online), `${num(R.picco_online_7g)} negli ultimi 7 giorni`)}
        ${k("Giocatori diversi", num(R.giocatori_distinti), `${num(R.sessioni_totali)} sessioni in totale`)}
        ${k("Ore giocate", num(R.ore_giocate, 1), `sessione media ${num(R.durata_media_min, 0)} min`)}
        ${k("Server acceso per", num(R.ore_server_acceso, 1) + " h", `${num((R.avvii || []).length)} avvii recenti`)}</div>
      <div class="griglia g2">
        <div class="card"><h3>Giocatori online</h3><div class="grafico" id="s-online"></div><div class="legenda"><span><i style="background:#e0a84f"></i>giocatori</span><span><i style="background:#5aa0f0"></i>staff</span></div></div>
        <div class="card"><h3>Memoria e CPU del gioco</h3><div class="grafico" id="s-ram"></div><div class="legenda"><span><i style="background:#9b7fd9"></i>memoria (MB)</span><span><i style="background:#6fa86f"></i>CPU (%)</span></div></div>
        <div class="card"><h3>Popolazione del mondo</h3><div class="grafico" id="s-mondo"></div><div class="legenda"><span><i style="background:#c4473c"></i>creature (migliaia)</span><span><i style="background:#c9b26a"></i>oggetti (migliaia)</span></div></div>
        <div class="card"><h3>Equilibrio e prestazioni</h3><div class="grafico" id="s-eq"></div><div class="legenda"><span><i style="background:#e0a84f"></i>equilibrio (% verso il Caos)</span><span><i style="background:#5aa0f0"></i>cicli al secondo</span></div></div>
        <div class="card"><h3>A che ora si gioca</h3><div class="calore">${Array.from({ length: 24 }, (_, h) => { const v = (R.per_ora || {})[h] || 0; return `<div title="${h}:00 — ${v} sessioni" style="background:rgba(224,168,79,${v ? 0.15 + 0.85 * v / maxOra : 0})"></div>`; }).join("")}</div>
          <div class="calore-et">${Array.from({ length: 24 }, (_, h) => `<span>${h % 3 ? "" : h}</span>`).join("")}</div><div class="dim" style="font-size:12px;margin-top:8px">Inizi di sessione per ora del giorno, da sempre.</div></div>
        <div class="card"><h3>Giocatori al giorno (30 giorni)</h3><div class="grafico" id="s-giorni"></div></div>
        <div class="card"><h3>I più presenti</h3>${(R.piu_presenti || []).length ? `<table class="t"><tr><th>Personaggio</th><th>Account</th><th class="num">Ore</th><th class="num">Sessioni</th></tr>${R.piu_presenti.map(p => `<tr><td>${esc(p.nome)}</td><td class="muted">${esc(p.account)}</td><td class="num">${num(p.ore, 1)}</td><td class="num">${num(p.sessioni)}</td></tr>`).join("")}</table>` : `<div class="vuoto">Ancora nessuna sessione registrata</div>`}</div>
        <div class="card"><h3>Avvii del server</h3>${(R.avvii || []).length ? `<div class="tab-wrap" style="max-height:340px;overflow-y:auto"><table class="t"><tr><th>Avvio</th><th>Durata</th><th>Fine</th></tr>${R.avvii.map(a => `<tr><td>${data(a.inizio)}</td><td>${durata((a.fine || Date.now() / 1000) - a.inizio)}</td><td>${!a.fine ? `<span class="tag verde">in corso</span>` : a.voluto ? `<span class="tag">arresto regolare</span>` : `<span class="tag rosso">interrotto (codice ${a.codice ?? "?"})</span>`}</td></tr>`).join("")}</table></div>` : `<div class="vuoto">Nessun avvio registrato</div>`}</div>
      </div>`;
    Grafici.linee($("#s-online"), [{ nome: "Giocatori", colore: "#e0a84f", punti: P("online"), riempi: true }, { nome: "Staff", colore: "#5aa0f0", punti: P("staff") }], { fmt: v => Math.round(v), intero: true });
    Grafici.linee($("#s-ram"), [{ nome: "Memoria", colore: "#9b7fd9", punti: P("ram_mb"), unita: " MB" }, { nome: "CPU", colore: "#6fa86f", punti: P("cpu"), unita: " %" }], { fmt: v => Math.round(v), intero: true });
    Grafici.linee($("#s-mondo"), [{ nome: "Creature", colore: "#c4473c", punti: P("mobili", v => (v || 0) / 1000) }, { nome: "Oggetti", colore: "#c9b26a", punti: P("oggetti", v => (v || 0) / 1000) }], { fmt: v => num(v, 1) });
    Grafici.linee($("#s-eq"), [{ nome: "Equilibrio", colore: "#e0a84f", punti: P("equilibrio", v => (v || 0) / 1000), unita: " %" }, { nome: "Cicli al secondo", colore: "#5aa0f0", punti: P("cps") }], { fmt: v => Math.round(v), intero: true });
    Grafici.barre($("#s-giorni"), (R.per_giorno || []).map(d => ({ etichetta: d.giorno.slice(8) + "/" + d.giorno.slice(5, 7), valore: d.giocatori })));
  },
};

// ============================================================================ IMPOSTAZIONI DI GIOCO
const TERRE = { Default: "valore base", Sosaria: "Sosaria", Lodoria: "Lodoria", DarkMoor: "DarkMoor", SerpentIsland: "Serpent Island", IslesOfDread: "Isles of Dread", SavagedEmpire: "Savaged Empire", Midlands: "Midlands", Underworld: "Underworld", Gaia: "Gaia", Aszuna: "Aszuna", MoonOfLuna: "Luna", Ambrosia: "Ambrosia", UmberVeil: "Umber Veil", BottleWorldOfKuldar: "Kuldar" };
/* nome: [categoria, etichetta, descrizione]; «al riavvio», minimi e massimi vengono dal catalogo (impostazioni-meta.json) */
const IMP = {
  ServerName: ["server", "Nome del server", "Mostrato nell'elenco dei server del client. Al massimo una ventina di caratteri.", 1],
  ServerSaveMinutes: ["server", "Intervallo dei salvataggi (minuti)", "Ogni quanti minuti il mondo viene salvato automaticamente.", 1],
  SaveOnCharacterLogout: ["server", "Salva all'uscita di un personaggio", "Utile con pochissimi giocatori; con molti rallenta il server."],
  AllowSaveFunction: ["server", "Comando [save per i giocatori", "Permette ai giocatori di salvare il mondo. Sconsigliato su un server pubblico."],
  RunRoutinesAtStartup: ["server", "Manutenzione all'avvio", "Esegue le routine di pulizia e ripopolamento del mondo all'avvio.", 1],
  EnableLagConsoleDiagnostics: ["server", "Diagnostica del lag in console", "Scrive in console le misure dei rallentamenti."],
  ClientVersion: ["server", "Controllo della versione del client", "Verifica la versione del client al collegamento.", 1],
  PersistentBlackjack: ["server", "Tavoli di blackjack persistenti", "Conserva le impostazioni personalizzate dei tavoli di blackjack."],
  AutoAccountCreation: ["account", "Creazione automatica degli account", "Il primo accesso con un nome nuovo crea l'account. Disattivalo per creare gli account solo dal pannello o in gioco."],
  MaxAccountsPerIP: ["account", "Account per indirizzo IP", "Quanti account si possono creare dallo stesso IP."],
  /* HousesPerAccount, BoatDecay, LawnsAllowed: tolte, il gioco non le usa */
  BeginnerProtectionEnabled: ["principianti", "Protezione dei principianti", "I personaggi nuovi sono protetti finché non superano le soglie qui sotto."],
  BeginnerProtectionHours: ["principianti", "Durata della protezione (ore di gioco)", "Ore di gioco del personaggio oltre le quali la protezione termina."],
  BeginnerProtectionSkillPoints: ["principianti", "Soglia di abilità della protezione", "Punti abilità totali oltre i quali la protezione termina."],
  RestedInspirationEnabled: ["principianti", "Ispirazione da riposo", "Il tempo passato offline o in una locanda accumula ispirazione, che velocizza l'apprendimento."],
  RestMinutesPerInspirationMinute: ["principianti", "Minuti di riposo per un minuto di ispirazione", ""],
  MaxInspirationMinutes: ["principianti", "Ispirazione massima (minuti)", "Quanta ispirazione si può accumulare."],
  InspirationGainMultiplier: ["principianti", "Moltiplicatore dell'ispirazione", "Probabilità di guadagno delle abilità mentre si è ispirati."],
  VarietyBonusEnabled: ["principianti", "Bonus varietà", "Chi allena abilità diverse impara più in fretta."],
  VarietyWindowMinutes: ["principianti", "Finestra del bonus varietà (minuti)", ""],
  VarietySkillsNeeded: ["principianti", "Abilità diverse per il bonus varietà", ""],
  VarietyGainMultiplier: ["principianti", "Moltiplicatore del bonus varietà", ""],
  SoftenHighSkillGains: ["principianti", "Ammorbidisci la crescita alta", "Rende meno lenta la crescita delle abilità ai valori alti."],
  StatGainDelayMinutes: ["principianti", "Attesa tra aumenti delle caratteristiche (minuti)", ""],
  TrainerMaxSkill: ["principianti", "Massimo insegnabile dagli istruttori", "Fino a quale valore un istruttore può insegnare un'abilità."],
  NoMacroing: ["principianti", "Blocca le macro", "Alcune abilità non crescono se allenate in modo ripetitivo e automatico."],
  skillcap: ["principianti", "Tetto abilità dei nuovi personaggi", "Somma massima delle abilità (in decimi: 25000 = 2500 punti)."],
  skillcapbarbaric: ["principianti", "Tetto abilità: barbari", "In decimi."],
  skillcapwanted: ["principianti", "Tetto abilità: ricercati", "In decimi."],
  skillcapalien: ["principianti", "Tetto abilità: alieni", "In decimi."],
  newstatcap: ["principianti", "Tetto delle caratteristiche", "Somma massima di forza, destrezza e intelligenza dei nuovi personaggi."],
  powerscrolllevel: ["principianti", "Pergamene del potere in sequenza", "Serve usare la pergamena +5 prima di quella +10, e così via."],
  StatBonusCap: ["combattimento", "Tetto dei bonus alle caratteristiche", ""],
  PhylacterySkillStatGainCap: ["principianti", "Tetto dei guadagni da filatterio", ""],
  BalanceGoldSwing: ["equilibrio", "Oscillazione dell'oro", "Punti percentuali di oro in più o in meno agli estremi dell'equilibrio."],
  BalanceMonsterSwing: ["equilibrio", "Oscillazione della forza dei mostri", "Variazione relativa dei punti ferita dei mostri agli estremi (0,2 = ±20%)."],
  curseincrease: ["equilibrio", "Velocità di variazione dell'equilibrio", "Valori più alti fanno cambiare l'equilibrio più in fretta."],
  GoodVsEvil: ["equilibrio", "Bene contro Male", "Le creature dal nome viola combattono il male: i criminali e gli assassini ne sono attaccati."],
  SpellDamageIncreaseVsMonsters: ["combattimento", "Danno magico in più contro i mostri (%)", ""],
  SpellDamageIncreaseVsPlayers: ["combattimento", "Danno magico in più contro i giocatori (%)", ""],
  SpellDamage: ["combattimento", "Tetto del danno magico (%)", ""],
  DamageIncreaseCap: ["combattimento", "Tetto dell'aumento del danno (%)", ""],
  RegenHitsCap: ["combattimento", "Tetto rigenerazione punti ferita", "Tetto dato dall'equipaggiamento."],
  RegenManaCap: ["combattimento", "Tetto rigenerazione mana", "Tetto dato dall'equipaggiamento."],
  RegenStamCap: ["combattimento", "Tetto rigenerazione vigore", "Tetto dato dall'equipaggiamento."],
  ReflectDamageCap: ["combattimento", "Tetto del danno riflesso (%)", ""],
  LowerReagentCostCap: ["combattimento", "Tetto riduzione costo reagenti (%)", ""],
  LowerManaCostCap: ["combattimento", "Tetto riduzione costo mana (%)", ""],
  LuckCap: ["combattimento", "Tetto della fortuna", ""],
  BandageSpeedMin: ["combattimento", "Tempo minimo delle bende (secondi)", ""],
  MinimumSwingDelaySeconds: ["combattimento", "Intervallo minimo tra i colpi (secondi)", ""],
  SwingSpeedCap: ["combattimento", "Tetto velocità dei colpi (%)", ""],
  WeaponSpeedCap: ["combattimento", "Tetto velocità delle armi (%)", ""],
  HitChanceCap: ["combattimento", "Tetto probabilità di colpire (%)", ""],
  DefendChanceCap: ["combattimento", "Tetto probabilità di difesa (%)", ""],
  CastSpeedCap: ["combattimento", "Tetto velocità di lancio", ""],
  CastRecoveryCap: ["combattimento", "Tetto recupero dal lancio", ""],
  DamageToPets: ["combattimento", "Moltiplicatore del danno agli animali", "1 = normale."],
  CriticalToPets: ["combattimento", "Colpi critici agli animali (%)", ""],
  SoulForceCap: ["combattimento", "Forza dell'anima massima", ""],
  SoulForceMin: ["combattimento", "Forza dell'anima minima", ""],
  FameCap: ["combattimento", "Fama massima", ""],
  KarmaMax: ["combattimento", "Karma massimo", ""],
  KarmaMin: ["combattimento", "Karma minimo", ""],
  BardSongMinDurationCap: ["combattimento", "Durata minima dei canti bardici", ""],
  FloorTrapTrigger: ["mondo", "Probabilità di scatto delle trappole (%)", "Probabilità che una trappola nascosta sul pavimento scatti al passaggio."],
  AnnounceTrapSaves: ["mondo", "Annuncia le trappole evitate", "Il personaggio viene avvisato quando evita una trappola."],
  CreaturesDetectHidden: ["mondo", "Le creature scoprono chi si nasconde", "Tutte le creature hanno un po' di capacità di scoprire i nascosti."],
  NoMountsInCertainRegions: ["mondo", "Niente cavalcature nei sotterranei", "Le cavalcature vengono messe in stalla entrando in dungeon e luoghi simili."],
  OpenBasements: ["mondo", "Scantinati aperti", ""],
  AllowAlienChoice: ["mondo", "Stile di gioco alieno", "Permette di scegliere il trasportatore che porta allo stile di gioco alieno."],
  WyrmBody: ["mondo", "Aspetto dei wyrm", "Numero del corpo usato per i wyrm."],
  EnableDungeonSoundEffects: ["mondo", "Suoni dei sotterranei", "Effetti sonori casuali nei dungeon."],
  EnableAmbientSoundEffects: ["mondo", "Suoni d'ambiente", "Effetti sonori d'ambiente casuali."],
  NewMounts: ["mondo", "Nuove cavalcature", "Abilita le cavalcature aggiuntive."],
  FriendsAvoidHeels: ["mondo", "Seguaci meno attaccati", "I seguaci seguono il padrone con un percorso più vario."],
  FriendsGuardFriends: ["mondo", "I seguaci si proteggono a vicenda", "I seguaci difendono anche gli altri seguaci del padrone."],
  GetUnidentifiedChance: ["oggetti", "Oggetti da identificare (%)", "Probabilità che un oggetto magico trovato sia da identificare."],
  IdentifyItemsOnlyInPack: ["oggetti", "Identifica solo nello zaino", "Gli oggetti vanno messi nello zaino per essere identificati."],
  GetTimeBetweenQuests: ["oggetti", "Attesa tra le missioni (minuti)", ""],
  GetTimeBetweenArtifactQuests: ["oggetti", "Attesa tra le missioni degli artefatti (minuti)", "2880 = 2 giorni."],
  HomeDecay: ["case", "Durata delle case (giorni)", "Giorni prima che una casa inutilizzata decada; usarla rinnova il tempo."],
  TownHousesDecay: ["case", "Decadimento delle case di città", ""],
  AllowFreePVPlacement: ["case", "Mercanti dei giocatori ovunque", "I mercanti dei giocatori si possono piazzare ovunque, tranne in città e sotterranei."],
  buysellcontext: ["case", "Menu Compra/Vendi sui mercanti", "Voci Compra e Vendi nel menu contestuale dei mercanti."],
  PrigioneMappa: ["moderazione", "Terra della prigione", "Numero della mappa dove si trova la cella (3 = Serpent Island). Di base la cella è una copia isolata del carcere di Peter, a est: non usare il carcere di Peter vero (1946,1310), dove si svolge l'introduzione dei personaggi nuovi.", 1],
  PrigioneX: ["moderazione", "Cella: X", "Dove compare chi viene messo in prigione."],
  PrigioneY: ["moderazione", "Cella: Y", ""],
  PrigioneAreaX: ["moderazione", "Area della prigione: angolo X", "Rettangolo in cui valgono le regole della prigione (niente magia, combattimento o fuga).", 1],
  PrigioneAreaY: ["moderazione", "Area della prigione: angolo Y", "", 1],
  PrigioneAreaLarghezza: ["moderazione", "Area della prigione: larghezza", "", 1],
  PrigioneAreaAltezza: ["moderazione", "Area della prigione: altezza", "", 1],
};
const CATEGORIE = [["server", "Server e salvataggi"], ["account", "Account e accesso"], ["moderazione", "Moderazione e prigione"], ["principianti", "Principianti e progressione"], ["equilibrio", "Equilibrio del mondo"], ["combattimento", "Combattimento e limiti"], ["mondo", "Mondo, creature e trappole"], ["oggetti", "Oggetti, tesori e missioni"], ["maledetti", "Varianti maledette per terra"], ["forzieri", "Difficoltà dei forzieri per terra"], ["case", "Case, barche e commercio"], ["altro", "Altre"]];
function infoImp(c) {
  let m;
  const r = !!c.riavvio;   // dal catalogo (impostazioni-meta.json): letta solo all'avvio del server
  if (IMP[c.nome]) { const [cat, et, d] = IMP[c.nome]; return { cat, et, d: d || c.descrizione || "", r }; }
  if ((m = c.nome.match(/^CursedVariantsIn(.+)$/))) return { cat: "maledetti", et: "Varianti maledette: " + (TERRE[m[1]] || m[1]), d: "Mostri in versione maledetta, più forti e con bottino migliore.", r };
  if ((m = c.nome.match(/^(Hidden|Spawned)ChestDifficulty(.+)$/))) return { cat: "forzieri", et: (m[1] === "Hidden" ? "Forzieri nascosti: " : "Forzieri dei mostri: ") + (TERRE[m[2]] || m[2]), d: "Moltiplicatore della difficoltà delle serrature.", r };
  return { cat: "altro", et: c.nome, d: c.descrizione || "", r };
}
function limitiImp(c) {
  if (c.valori) return "valori ammessi: " + c.valori.join(", ");
  if (c.min === undefined && c.max === undefined) return "";
  const f = v => String(v).replace(".", ",");
  return `da ${f(c.min)} a ${f(c.max)}`;
}
PAGINE.impostazioni = {
  cat: null, val: {}, mod: {}, filtro: "", soloMod: false,
  async entra() {
    const pg = $("#pag-impostazioni");
    pg.innerHTML = `<div class="vuoto">Caricamento…</div>`;
    let r; try { r = await api("api/admin/impostazioni", { silenzioso: true }); } catch (e) { mostraErrore(pg, e.message, () => this.entra(), true); return; }
    this.cat = r.catalogo.map(c => ({ ...c, ...infoImp(c) })); this.val = r.valori; this.mod = {};
    pg.innerHTML = `<div class="card" style="position:sticky;top:0;z-index:5;margin-bottom:14px"><div class="riga fra">
        <div class="riga"><input id="i-filtro" placeholder="Cerca un'impostazione…" style="width:min(300px,100%)" value="${esc(this.filtro)}">
        <select id="i-cat"><option value="">Tutte le categorie</option>${CATEGORIE.map(([k, t]) => `<option value="${k}">${t}</option>`).join("")}</select>
        <label class="muted" style="font-size:13px"><input type="checkbox" id="i-solo"${this.soloMod ? " checked" : ""}> solo le modificate</label></div>
        <div class="riga"><span class="dim" id="i-stato"></span><button class="btn" id="i-annulla" disabled>Annulla</button><button class="btn oro" id="i-salva" disabled>Salva le modifiche</button></div></div>
        <div class="dim" style="font-size:12px;margin-top:8px">Le modifiche valgono subito per le regole lette durante il gioco; quelle segnate «al riavvio» hanno effetto dal prossimo riavvio del server. I valori numerici hanno un minimo e un massimo: fuori intervallo il server usa il limite più vicino. Il pulsante ✕ riporta un valore a quello originale.</div></div>
      <div class="card" id="i-elenco"></div>`;
    $("#i-filtro").oninput = e => { this.filtro = e.target.value; this.mostra(); };
    $("#i-cat").onchange = () => this.mostra();
    $("#i-solo").onchange = e => { this.soloMod = e.target.checked; this.mostra(); };
    $("#i-annulla").onclick = () => { this.mod = {}; this.mostra(); };
    $("#i-salva").onclick = () => this.salva();
    this.mostra();
  },
  valore(c) { return c.nome in this.mod ? this.mod[c.nome] : this.val[c.nome] ?? null; },  // null = predefinito
  mostra() {
    const f = this.filtro.toLowerCase(), cs = $("#i-cat").value;
    const l = this.cat.filter(c => (!cs || c.cat === cs) && (!this.soloMod || this.valore(c) !== null) && (!f || (c.et + " " + c.nome + " " + c.d).toLowerCase().includes(f)));
    const gruppi = CATEGORIE.map(([k, t]) => [t, l.filter(c => c.cat === k)]).filter(([, x]) => x.length);
    const riga = c => {
      const v = this.valore(c), eff = v === null ? String(c.predefinito) : v, mod = v !== null, cambiata = c.nome in this.mod;
      let inp;
      if (c.tipo === "bool") inp = `<label class="interruttore"><input type="checkbox" data-n="${c.nome}"${eff === "true" ? " checked" : ""}><span></span></label>`;
      else inp = `<input type="${c.tipo === "string" ? "text" : "number"}" data-n="${c.nome}" value="${esc(eff)}"${c.tipo === "double" ? ' step="any"' : c.tipo === "int" ? ' step="1"' : ""}${c.min !== undefined ? ` min="${c.min}" max="${c.max}"` : ""}>`;
      const lim = limitiImp(c);
      return `<div class="imp${mod ? " mod" : ""}"${cambiata ? ' style="outline:1px dashed var(--gold)"' : ""}><div><div class="n">${esc(c.et)}${c.r ? ' <span title="vale dal prossimo riavvio del server" class="tag" style="font-size:11px">al riavvio</span>' : ""}</div>
        ${c.d ? `<div class="d">${esc(c.d)}</div>` : ""}${c.nota ? `<div class="d dim">${esc(c.nota)}</div>` : ""}<div class="c">${esc(c.nome)} · originale: ${esc(String(c.predefinito))}${lim ? " · " + esc(lim) : ""}</div></div>
        <div>${inp}</div><div>${mod ? `<button class="annulla" title="Riporta al valore originale" data-r="${c.nome}">✕</button>` : ""}</div></div>`;
    };
    $("#i-elenco").innerHTML = gruppi.length ? gruppi.map(([t, x]) => `<div class="imp-gruppo"><h4>${t}</h4>${x.map(riga).join("")}</div>`).join("") : `<div class="vuoto">Nessuna impostazione corrisponde</div>`;
    $$("#i-elenco [data-n]").forEach(el => el.onchange = () => {
      const c = this.cat.find(x => x.nome === el.dataset.n);
      const nv = el.type === "checkbox" ? String(el.checked) : el.value.trim();
      const orig = this.val[c.nome] ?? null, def = String(c.predefinito);
      const effOrig = orig ?? def;
      if (nv === effOrig || (c.tipo !== "string" && nv !== "" && Number(nv) === Number(effOrig))) delete this.mod[c.nome];
      else this.mod[c.nome] = nv === def ? null : nv;   // tornare al predefinito = togliere la chiave
      this.mostra();
    });
    $$("#i-elenco [data-r]").forEach(b => b.onclick = () => { const n = b.dataset.r; if (this.val[n] == null) delete this.mod[n]; else this.mod[n] = null; this.mostra(); });
    const n = Object.keys(this.mod).length, nmod = this.cat.filter(c => this.val[c.nome] != null).length;
    $("#i-stato").textContent = n ? `${n} modific${n === 1 ? "a" : "he"} da salvare` : `${nmod} impostazion${nmod === 1 ? "e" : "i"} personalizzat${nmod === 1 ? "a" : "e"}`;
    $("#i-salva").disabled = $("#i-annulla").disabled = !n;
  },
  async salva() {
    const valori = {}; for (const [k, v] of Object.entries(this.mod)) valori[k] = v === null ? "" : v;
    try {
      const r = await api("api/admin/impostazioni", { corpo: { valori } });
      const n = Object.keys(r.cambiati).length;
      avviso(`${n} impostazion${n === 1 ? "e salvata" : "i salvate"}${S.acceso ? " e applicate al server" : ": varranno al prossimo avvio"}`);
      if ((r.riavvio || []).length && S.acceso) avviso("Hanno effetto dal prossimo riavvio del server: " + r.riavvio.join(", "));
      this.entra();
    } catch {}
  },
};

// ============================================================================ TESTI E GUIDA
PAGINE.testi = {
  dati: null, sel: 0,
  async entra() {
    const pg = $("#pag-testi");
    pg.innerHTML = `<div class="vuoto">Caricamento…</div>`;
    try { this.dati = await api("api/admin/testi", { silenzioso: true }); } catch (e) { mostraErrore(pg, e.message, () => this.entra(), true); return; }
    const d = this.dati;
    pg.innerHTML = `<div class="griglia g2">
      <div class="card" style="grid-column:1/-1"><h3>Bollettino dell'Equilibrio<span class="spazio"></span><button class="btn piccolo oro" id="t-boll">Pubblica ora</button></h3>
        <div class="dim" style="font-size:12px;margin-bottom:6px">Ogni lunedì alle 6 il pannello scrive il bollettino della settimana in cima al messaggio del giorno, e il bot lo pubblica nel canale. <span id="t-boll-ultimo"></span></div>
        <pre id="t-boll-testo" style="white-space:pre-wrap;margin:0;font-size:13px">Caricamento…</pre></div>
      <div class="card"><h3>Notizie (messaggio all'accesso)<span class="spazio"></span><button class="btn piccolo oro" data-s="news">Salva</button></h3><textarea id="t-news" rows="14" style="width:100%">${esc(d.news)}</textarea></div>
      <div class="card"><h3>Regole del server<span class="spazio"></span><button class="btn piccolo oro" data-s="regole">Salva</button></h3><textarea id="t-regole" rows="14" style="width:100%">${esc(d.regole)}</textarea></div>
      <div class="card" style="grid-column:1/-1"><h3>Guida in gioco ([guida)<span class="spazio"></span>
        <select id="t-file">${d.guida.map((g, i) => `<option value="${i}">${esc(g.file)}</option>`).join("")}</select>
        <button class="btn piccolo" id="t-nuova">Nuova pagina…</button><button class="btn piccolo oro" data-s="guida">Salva</button></h3>
        <textarea id="t-guida" rows="20" style="width:100%;font-family:var(--mono);font-size:13px"></textarea>
        <div class="dim" style="font-size:12px;margin-top:6px">Dopo il salvataggio la guida si aggiorna in gioco con il comando [guida ricarica oppure al riavvio.</div></div></div>`;
    const bollettino = async () => {
      let b; try { b = await api("api/admin/bollettino", { silenzioso: true }); } catch (e) { $("#t-boll-testo").textContent = e.message; return; }
      $("#t-boll-testo").textContent = "Anteprima di questa settimana:\n\n" + b.anteprima;
      $("#t-boll-ultimo").textContent = b.ultimo ? `Ultimo pubblicato: ${data(b.ultimo.ts)}.` : "Nessun bollettino pubblicato finora.";
    };
    bollettino();
    $("#t-boll").onclick = async () => { try { const r = await api("api/admin/bollettino", { corpo: {} }); avviso(r.messaggio); bollettino(); } catch {} };
    const mostraGuida = () => { const g = d.guida[this.sel]; $("#t-guida").value = g ? g.testo : ""; };
    if (this.sel >= d.guida.length) this.sel = 0;
    $("#t-file").value = this.sel; mostraGuida();
    $("#t-file").onchange = e => { d.guida[this.sel] && (d.guida[this.sel].testo = $("#t-guida").value); this.sel = +e.target.value; mostraGuida(); };
    $("#t-nuova").onclick = async () => {
      const v = await dialogo({ titolo: "Nuova pagina della guida", campi: [{ nome: "f", etichetta: "Nome del file (es. 40-eventi.txt)" }], conferma: "Crea" });
      if (!v) return; let f = v.f.trim().replace(/[^\w.-]/g, "-"); if (!f) return; if (!f.endsWith(".txt")) f += ".txt";
      d.guida.push({ file: f, testo: "" }); this.sel = d.guida.length - 1;
      $("#t-file").insertAdjacentHTML("beforeend", `<option value="${this.sel}">${esc(f)}</option>`); $("#t-file").value = this.sel; mostraGuida();
    };
    $$("[data-s]", pg).forEach(b => b.onclick = async () => {
      const k = b.dataset.s, corpo = {};
      if (k === "guida") { const g = d.guida[this.sel]; if (!g) return; g.testo = $("#t-guida").value; corpo.guida = [g]; }
      else corpo[k] = $("#t-" + k).value;
      try { const r = await api("api/admin/testi", { corpo }); avviso("Salvato. " + (k === "guida" ? "Usa [guida ricarica in gioco per aggiornare." : "")); } catch {}
    });
  },
};

// ============================================================================ BACKUP
PAGINE.backup = {
  async entra() {
    const pg = $("#pag-backup");
    let r; try { r = await api("api/admin/backup", { silenzioso: true }); } catch (e) { mostraErrore($("#pag-backup"), e.message, () => this.entra(), true); return; }
    const tot = r.backup.reduce((a, b) => a + b.byte, 0);
    pg.innerHTML = `<div class="card" style="margin-bottom:16px"><div class="riga fra"><div><div style="font:600 18px var(--serif)">Salvataggi del mondo</div>
        <div class="muted" style="font-size:13px">${r.backup.length} backup · ${byte(tot)} · cartella <span style="font-family:var(--mono)">${esc(r.cartella)}</span></div>
        <div class="dim" style="font-size:12px;margin-top:4px">Il backup notturno automatico continua a funzionare. Un backup creato da qui con il server acceso salva prima il mondo.</div></div>
        <button class="btn oro" id="b-crea">Crea un backup adesso</button></div></div>
      <div class="card">${r.backup.length ? `<div class="tab-wrap"><table class="t"><tr><th>Backup</th><th>Data</th><th class="num">Dimensione</th><th></th></tr>${r.backup.map(b => `<tr><td style="font-family:var(--mono);font-size:12.5px">${esc(b.nome)}</td><td>${data(b.data)} <span class="dim">${fa(b.data)}</span></td><td class="num">${byte(b.byte)}</td>
        <td style="text-align:right;white-space:nowrap"><a class="btn piccolo" href="api/admin/backup/scarica/${encodeURIComponent(b.nome)}">Scarica</a> <button class="btn piccolo rosso" data-r="${esc(b.nome)}">Ripristina…</button></td></tr>`).join("")}</table></div>` : `<div class="vuoto">Nessun backup</div>`}</div>`;
    $("#b-crea").onclick = async e => {
      e.target.disabled = true; e.target.textContent = "Backup in corso…";
      try { const x = await api("api/admin/backup", { corpo: {} }); avviso("Backup creato: " + x.nome); } catch {}
      this.entra();
    };
    $$("[data-r]", pg).forEach(b => b.onclick = async () => {
      if (S.stato?.stato !== "spento") { avviso("Spegni il server prima di ripristinare un backup", true); return; }
      if (!await conferma("Ripristinare questo backup?", `Il mondo torna allo stato di <b>${esc(b.dataset.r)}</b>. I salvataggi attuali non vengono cancellati: sono spostati in una cartella a parte.`, true, "Ripristina")) return;
      try { const x = await api("api/admin/backup/ripristina", { corpo: { nome: b.dataset.r } }); avviso(x.messaggio); } catch {}
    });
  },
};

// ============================================================================ REGISTRO
const AZIONI_IT = { nota: "Nota di moderazione", accesso: "Accesso al pannello", annuncio: "Annuncio", messaggio: "Messaggio", espelli: "Espulsione", blocca: "Blocco account", sblocca: "Sblocco account", congela: "Congelamento", scongela: "Scongelamento", resuscita: "Resurrezione", cura: "Cura", teletrasporta: "Teletrasporto", livello: "Livello di accesso", password: "Cambio password", "elimina-account": "Eliminazione account", principiante: "Protezione principiante", ispirazione: "Ispirazione", oro: "Oro donato", salva: "Salvataggio", "rispondi-pagina": "Richiesta di aiuto", impostazioni: "Impostazioni", testi: "Testi", backup: "Backup", "ripristino backup": "Ripristino backup", serata: "Serata a tema", "fine-serata": "Fine della serata", bollettino: "Bollettino" };
PAGINE.registro = {
  filtro: "",
  async entra() {
    const pg = $("#pag-registro");
    let r; try { r = await api("api/admin/registro", { silenzioso: true }); } catch (e) { mostraErrore($("#pag-registro"), e.message, () => this.entra(), true); return; }
    this.voci = r.voci;
    pg.innerHTML = `<div class="card"><div class="riga fra" style="margin-bottom:12px"><input id="r-filtro" placeholder="Filtra…" style="width:min(300px,100%)" value="${esc(this.filtro)}"><span class="dim" style="font-size:12px">Ultime 300 azioni compiute dal pannello</span></div><div id="r-tab"></div></div>`;
    $("#r-filtro").oninput = e => { this.filtro = e.target.value; this.mostra(); };
    this.mostra();
  },
  mostra() {
    const f = this.filtro.toLowerCase();
    const dett = d => Object.entries(d || {}).map(([k, v]) => `<span class="dim">${esc(k)}</span> ${esc(typeof v === "object" ? JSON.stringify(v) : v)}`).join(" · ");
    const l = this.voci.filter(v => !f || JSON.stringify(v).toLowerCase().includes(f));
    $("#r-tab").innerHTML = l.length ? `<div class="tab-wrap"><table class="t"><tr><th>Quando</th><th>Chi</th><th>Azione</th><th>Dettagli</th><th>Esito</th></tr>${l.map(v => `<tr><td style="white-space:nowrap">${data(v.ts)}</td><td>${esc(v.utente || "—")}<div class="dim" style="font-size:11.5px;font-family:var(--mono)">${esc(v.ip)}</div></td>
      <td>${esc(AZIONI_IT[v.azione] || v.azione)}</td><td style="font-size:12.5px;max-width:420px">${dett(v.dettagli)}</td><td>${v.esito === "ok" ? `<span class="tag verde">ok</span>` : `<span class="tag rosso">${esc(v.esito)}</span>`}</td></tr>`).join("")}</table></div>` : `<div class="vuoto">Nessuna voce</div>`;
  },
};

// ============================================================================ avvio
(async () => {
  try {
    const r = await (await fetch("api/io", { credentials: "same-origin" })).json();
    if (r.ok) { S.io = r; entra(); } else mostraLogin();
  } catch { mostraLogin(); }
})();
