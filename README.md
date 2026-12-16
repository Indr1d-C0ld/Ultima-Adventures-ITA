<h1 align="center">Ultima Adventures — edizione italiana</h1>

<p align="center">
  <img src="docs/immagini/09-introduzione.png" alt="L'introduzione del gioco in italiano" width="640">
</p>

<p align="center">
  <img alt="Lingua" src="https://img.shields.io/badge/lingua-italiano-009246">
  <img alt="Server" src="https://img.shields.io/badge/server-RunUO%202.7%20%2F%20Mono%206.12-5c2d91">
  <img alt="Client" src="https://img.shields.io/badge/client-TazUO%20(Windows%20%7C%20Linux)-1f6feb">
  <img alt="Piattaforma" src="https://img.shields.io/badge/server%20su-Debian%20Linux-a81d33">
  <img alt="Traduzione" src="https://img.shields.io/badge/testi%20tradotti-%E2%89%8878.000-brightgreen">
  <img alt="Pannello" src="https://img.shields.io/badge/pannello%20web-Python%20%7C%20JavaScript-3776ab">
  <img alt="Licenza" src="https://img.shields.io/badge/licenza-GPL--3.0-blue">
</p>

<p align="center">
  <a href="https://github.com/Indr1d-C0ld/Ultima-Adventures-ITA/releases/latest"><b>⬇ Scarica il client (Windows e Linux)</b></a> ·
  <a href="https://timrouter.dns.army/ultima-adventures/manuale/"><b>📖 Manuale online</b></a> ·
  <a href="https://t.me/ultima_adventures_ita"><b>📣 Canale Telegram</b></a> ·
  server pubblico <code>timrouter.dns.army:2593</code>, acceso 24 ore su 24
</p>

**Ultima Adventures** è uno shard di Ultima Online ricchissimo: tredici terre, oltre ottanta dungeon, classi speciali (Cavaliere della Morte, Sant'Uomo, Giullare, Jedi, Syth…), centinaia di manufatti e una lunga storia ambientata nel mondo di Sosaria. Questa è una sua **versione personalizzata**, che porta sei novità:

- è **interamente tradotta in italiano**, dal client ai libri del gioco;
- è **più accogliente per chi inizia**, senza perdere la sua anima di gioco di ruolo duro e persistente;
- è **pronta per un server personale su Linux**, con pacchetti di installazione per il server e per il client;
- ha un **pannello di amministrazione web**: tiene acceso il server 24 ore su 24 e da un browser si gestiscono mappa del mondo, giocatori, moderazione, impostazioni, statistiche e backup;
- è **sicura e affidabile**: un audit completo (dicembre 2026) ha chiuso gli accessi remoti superflui, garantito un solo processo di gioco, backup coerenti e limiti alle impostazioni;
- **racconta le sue storie**: cronaca dei banditori in italiano, canale Telegram [@ultima_adventures_ita](https://t.me/ultima_adventures_ita) con le imprese, bollettino settimanale dell'Equilibrio, serate a tema.

Le modifiche, con data e commit, sono nel **[registro delle modifiche](CHANGELOG.md)**.

---

## Indice

- [Galleria](#galleria)
- [Novità](#novità)
  - [Traduzione italiana](#traduzione-italiana)
  - [Protezione del principiante](#protezione-del-principiante)
  - [La prima ora](#la-prima-ora)
  - [Un mondo che si racconta](#un-mondo-che-si-racconta)
  - [Progressione meno ripetitiva](#progressione-meno-ripetitiva)
  - [Altre modifiche al gameplay](#altre-modifiche-al-gameplay)
  - [Guida in gioco e manuale](#guida-in-gioco-e-manuale)
  - [Correzioni di bug](#correzioni-di-bug)
- [Sicurezza e affidabilità](#sicurezza-e-affidabilità)
- [Pannello di amministrazione](#pannello-di-amministrazione)
  - [Cosa fa](#cosa-fa)
  - [La prigione](#la-prigione)
  - [Come funziona](#come-funziona)
- [Installazione](#installazione)
- [Configurazione](#configurazione)
- [Struttura del repository](#struttura-del-repository)
- [Come funziona la traduzione](#come-funziona-la-traduzione)
- [Crediti e licenza](#crediti-e-licenza)
- [Registro delle modifiche](CHANGELOG.md)

---

## Galleria

| | |
|:---:|:---:|
| <img src="docs/immagini/01-accesso.png" width="400"><br>**Schermata di accesso** | <img src="docs/immagini/03-professioni.png" width="400"><br>**Scelta della professione** |
| <img src="docs/immagini/04-mappa.png" width="400"><br>**Scelta della città di partenza** | <img src="docs/immagini/10-domande-introduzione.png" width="400"><br>**Le domande dell'introduzione, con pulsanti cliccabili** |
| <img src="docs/immagini/06-guida.png" width="400"><br>**La guida in gioco (`[guida`)** | <img src="docs/immagini/07-principiante.png" width="400"><br>**La protezione del principiante (`[principiante`)** |
| <img src="docs/immagini/05-messaggio-del-giorno.png" width="400"><br>**Il messaggio del giorno** | <img src="docs/immagini/08-paperdoll.png" width="220"><br>**Titoli tradotti nel paperdoll** |

---

## Novità

### Traduzione italiana

| Parte del gioco | Voci tradotte |
|---|---:|
| Testi del server (messaggi, finestre, nomi di oggetti e creature) | 43.354 |
| Libri, pergamene e lore | 5.182 |
| Battute dei PNG nei dialoghi | 8.498 |
| Parole chiave dei dialoghi | 1.083 |
| Cliloc del client (interfaccia, oggetti, proprietà) | 19.806 |

- **I comandi si possono dire in italiano.** Il server riconosce le parole chiave italiane e le collega a quelle inglesi del gioco:

  | Funzione | Esempi |
  |---|---|
  | Banca | "banca", "saldo" |
  | Commercio | "mercante compra", "mercante vendi" |
  | Animali | "tutti seguitemi", "tutti attaccate", "resta", "libera" |
  | Maestri | "addestra", "insegna" |
  | Indovinelli | le risposte delle missioni |

- **Tradotti anche nel client:** i nomi delle abilità nella finestra Abilità (`skills.mul`), le professioni nella creazione del personaggio, l'introduzione, il messaggio del giorno e le regole.
- **Terminologia uniforme**, con un glossario comune: abilità, incantesimi e reagenti hanno sempre lo stesso nome nel gioco e nel manuale.
- **La cronaca dei banditori è in italiano.** Imprese, battaglie, morti, scoperte, lotterie e ingressi nel reame si scrivono già in italiano, con il titolo del personaggio («Gambero, gran maestro arciere, ha sconfitto un balrog») e l'accordo al femminile; i banditori la gridano e le chiacchiere di taverna la riprendono («…che ha sconfitto…»).

### Protezione del principiante

Per le prime **20 ore di gioco** o fino a **300 punti abilità** (alla prima soglia raggiunta) il mondo risparmia il peggio:

| Senza protezione | Con la protezione |
|---|---|
| Alla morte gli oggetti restano sul cadavere | Gli oggetti restano nello zaino |
| Si possono perdere abilità, caratteristiche, fama e karma | Nessuna perdita |
| Trappole che distruggono o rubano oggetti | Rese innocue |
| Maledizioni casuali usando Richiamo e Portale | Nessuna maledizione |
| Agguati casuali lungo le strade | Nessun agguato |
| Fame e sete a velocità normale | Velocità dimezzata |
| Resurrezione immediata ogni 60 minuti | Ogni 10 minuti |

I punti comprati dai maestri non contano per la soglia dei 300, e il gioco avvisa quando la fine si avvicina (mancano 50 e 10 punti, 2 ore e mezz'ora). Il comando `[principiante` mostra quanto manca e permette di rinunciarvi.

### La prima ora

- **Percorso del nuovo arrivato.** Arrivati a Britain dopo l'introduzione, tre tappe insegnano l'essenziale: aprire la cassetta in **banca**, chiedere a un **maestro** che cosa insegna, passare da un **guaritore**. Ogni tappa vale 50 monete d'oro; finite tutte, 300 monete e 30 minuti di ispirazione. `[percorso` mostra le tappe e la direzione dei più vicini.
- **Maestri che capiscono l'italiano.** «addestra» o «insegna» vicino a un mercante elenca le abilità (risponde il più vicino), «addestra magia» dice il prezzo.
- **Veterani.** I ritratti dei giocatori esperti fuori gioco insegnano fino a 80 punti, e si presentano da soli ai nuovi arrivati.

### Un mondo che si racconta

- **Canale Telegram.** Le imprese degli avventurieri (boss sconfitti, manufatti leggendari, missioni compiute), le serate a tema e il bollettino settimanale finiscono in un canale pubblico, pubblicate dal bot di amministrazione di Balthasar.
- **Bollettino dell'Equilibrio.** Ogni lunedì il messaggio del giorno si apre con la settimana dell'Equilibrio tra Ordine e Caos, i campioni e le ore di avventura.
- **Serate a tema** organizzate dallo staff, con ispirazione e oro per chi partecipa (`[serata`).

### Progressione meno ripetitiva

| Meccanica | Effetto |
|---|---|
| **Riposo e ispirazione** | Uscire dal gioco in una locanda, in una taverna o a casa accumula ispirazione: 4 minuti di riposo valgono 1 minuto, fino a 120. Al ritorno la probabilità di migliorare le abilità raddoppia (`[ispirazione`). |
| **Riposo in compagnia** | Uscire nello stesso posto sicuro di altri avventurieri (presenti, o usciti lì nell'ultima ora) fa crescere l'ispirazione del 50% con un compagno, del 100% con due o più. |
| **Bonus varietà** | +25% alla velocità di apprendimento con almeno 4 abilità diverse usate negli ultimi 30 minuti. |
| **Fascia 80–100 ammorbidita** | Un guadagno riuscito conta con probabilità 2/3, 1/2, 1/3 e 1/4 invece di 1/2, 1/3, 1/4 e 1/5. Oltre 100 non cambia nulla. |
| **Caratteristiche** | Un aumento ogni 10 minuti invece di 15. |
| **Maestri PNG** | Insegnano fino a 50 punti invece di 42. |

### Altre modifiche al gameplay

- **Modalità non-Avatar riequilibrata.** Si impara alla stessa velocità dell'Avatar, le perdite di fama non sono più maggiorate e alla morte non si perdono mai abilità né caratteristiche.
- **Equilibrio del mondo funzionante.** Prima un errore di calcolo lo bloccava. Ora oro e robustezza dei mostri variano con l'Equilibrio intorno ai valori originali: l'oro tra il 45% e il 65% nelle zone normali, i punti ferita dei mostri entro ±20%.
- **Introduzione** con pulsanti cliccabili (Sì / No / Ripeti / Salta), risposte anche a voce in italiano e testi che spiegano le scelte.
- **Menu Compra/Vendi** sui mercanti e `[corpse` utilizzabile anche da spirito.
- **Strumenti per un server personale:**
  - pulizia del mondo dagli account del server pubblico originale;
  - promozione automatica del primo amministratore.

### Guida in gioco e manuale

- **`[guida`** apre una guida in gioco con 11 argomenti per chi inizia. Gli argomenti sono file di testo in `Server/Data/Guida/`, modificabili senza ricompilare.
- **[Manuale completo](Documentazione/Manuale.html)** (anche in **[PDF stampabile](Documentazione/Manuale.pdf)**, A4, 233 pagine): una sezione «Primi passi» per i principianti, 18 capitoli e circa 300 tabelle, con indice e ricerca, consultabile offline. Le sorgenti Markdown sono in `Documentazione/Manuale/`. Contiene:
  - primi passi, comandi e meccaniche;
  - le 58 abilità;
  - professioni e classi speciali;
  - artigianato;
  - **tutti i sistemi di magia con le tabelle complete degli incantesimi**;
  - alchimia;
  - armi, armature e oggetti magici, con i 333 manufatti;
  - mondo e dungeon.
- Il manuale si può anche **pubblicare sul sito del server**, da leggere online o scaricare in PDF: vedi [Manuale sul web](#manuale-sul-web).

### Correzioni di bug

<details>
<summary>Elenco delle correzioni principali</summary>

**Server e Linux**
- Il server non caricava il salvataggio: confondeva i tipi `WereWolf` e `Werewolf`.
- Su Linux andava in crash inviando le finestre compresse (`libz` su Debian).
- Avviato senza terminale entrava in un ciclo di crash e riavvii.
- La mappa UltimaLive non veniva inviata a chi entrava fermo nel gioco.
- Sotto systemd, dopo un crash, il riavvio automatico creava due istanze del server.

**Gameplay**
- Il ritardo di guadagno delle caratteristiche era condiviso fra tutti i giocatori.
- Nell'introduzione "no" scattava anche con "know" e "now", e "sì" anche con "I don't".
- Lo staff non poteva avviare la scena iniziale.
- La finestra della resurrezione mostrava percentuali di perdita di fama e karma sbagliate.
- La maledizione di viaggio non colpiva mai i personaggi malvagi.

**Mosse speciali e magia**
- Le mosse Protezione da Mischia costavano mana senza alcun effetto.
- La Danza delle Lame abbassava i requisiti delle altre mosse; il Colpo Tossico non avvelenava a 100 o più di Avvelenamento.
- Il Doppio Turbine impostava il vigore invece di sottrarlo.
- Le icone delle mosse speciali del client non erano collegate.
- L'incantesimo Scaccia Demoni usava i dati di Palla di Neve.
- Il Cavaliere della Morte usava il karma del bersaglio.

**Oggetti e artigianato**
- Il bonus di Alchimia scattava già a 9,9 punti di abilità.
- I gioielli nanici consumavano lingotti di mithril.
- Gli strumenti musicali non diventavano mai ammazza-creature.

**Dall'audit di dicembre 2026**
- Un ritardo negativo dei guadagni di caratteristica (con il filatterio) faceva cadere il server.
- Alcuni valori delle impostazioni bloccavano o facevano cadere il server: `StatBonusCap` da 1 a 9 (ciclo infinito), `SpellDamage` da 0 a 2 e `HomeDecay` 0 (divisione per zero), `PrigioneMappa` fuori dalle mappe.
- Le parole chiave italiane dei dialoghi scattavano dentro altre parole (`*oro*` in «lavoro», `*api*` in «capire»).
- `[DominateCreature`, citato dal libro e dal manuale, non era registrato.
- L'elenco a voce dei maestri usava regole vecchie (soglia 60, massimo 42) diverse da quelle vere (40 e 50).
- La console del server restava «bloccata» dopo il comando `pages`.

</details>

---

## Sicurezza e affidabilità

Un audit completo del 15 dicembre 2026 (codice del gioco, pannello, installazione, documenti) ha portato a queste garanzie:

| Tema | Cosa fa ora l'edizione |
|---|---|
| **Accessi remoti** | Chiusi l'amministrazione remota di RunUO (pacchetto `0xF1` sulla porta di gioco, con tentativi illimitati) e il server di UO Architect (porta 2594). Il pannello e la sua API interna ascoltano solo su `127.0.0.1`. |
| **Un solo processo di gioco** | Avvio, arresto e riavvio del pannello passano da un unico lock. Il gioco parte con `UA_PANNELLO=1`: un riavvio chiesto dall'interno (menu admin, `[restart`, console) non lancia una seconda copia, ma lo segnala al pannello, che lo riavvia (`PannelloSupervisione.cs`). Lo spegnimento passa dall'API interna, non dalla console. |
| **Console** | Il pannello e la FIFO di `ultima-console` rifiutano gli a capo, `shutdown`, `restart` e `pages`: si spegne solo dai pulsanti, che salvano il mondo. |
| **Accesso al pannello** | La sessione decade se l'account viene bloccato, declassato o cambia password; un amministratore non può agire su account di grado pari o superiore né assegnare un grado più alto del suo (controllo nel pannello e nel gioco). Le azioni scadute non vengono più eseguite in ritardo. |
| **Impostazioni** | Ogni valore numerico ha un minimo e un massimo (catalogo `Pannello/impostazioni-meta.json` e tabella `m_Limiti` in `PannelloConfig.cs`): fuori intervallo il gioco usa il limite più vicino. Quelle che valgono solo al riavvio sono segnate. |
| **Backup** | Coerenti: durante la copia i salvataggi automatici sono sospesi e si controlla che `Saves` non cambi; l'archivio si scrive come `.parziale`, si verifica e poi si rinomina; rotazione separata per tipo (pannello, manuali, notturni: 14). Il backup notturno lo fa il pannello (`python3 -m pannello.backup_notturno`); il ripristino estrae in una cartella temporanea e scambia le cartelle solo alla fine. Le copie automatiche del gioco durano 12 ore invece di 3 giorni (28 GB). |
| **Permessi** | `UMask=0027` per pannello e backup: salvataggi, impronte delle password e backup non sono leggibili dagli altri utenti della macchina. |
| **Vulnerabilità** | Si segnalano in privato dalla scheda **Security** del repository (vedi [`SECURITY.md`](SECURITY.md)). |

---

## Pannello di amministrazione

<p align="center">
  <img src="docs/immagini/11-pannello-mappa.jpg" alt="La mappa del mondo nel pannello" width="820">
</p>

Una dashboard web per gestire il server senza passare dalla console. Il server di gioco è un **processo del pannello**: parte con lui, anche al boot, e se cade riparte da solo; volendo, si può tenere spento e accenderlo solo a richiesta. Il mondo si consulta su una **mappa navigabile come una mappa online**, con i giocatori in tempo reale, e la moderazione è a portata di clic.

È scritto in **Python (aiohttp) e JavaScript puro**, senza librerie esterne né CDN; il server di gioco gli offre un'API interna che ascolta solo su `127.0.0.1`.

| | |
|:---:|:---:|
| <img src="docs/immagini/13-pannello-panoramica.jpg" width="400"><br>**Panoramica: accensione, equilibrio, risorse** | <img src="docs/immagini/12-pannello-segnaposti.jpg" width="400"><br>**Segnaposti annotabili sulla mappa** |
| <img src="docs/immagini/14-pannello-mondo.jpg" width="400"><br>**Stato del mondo** | <img src="docs/immagini/15-pannello-impostazioni.jpg" width="400"><br>**Impostazioni di gioco dal browser** |
| <img src="docs/immagini/17-pannello-serata.jpg" width="400"><br>**Una serata a tema in corso** | <img src="docs/immagini/18-pannello-bollettino.jpg" width="400"><br>**Il bollettino dell'Equilibrio** |
| <img src="docs/immagini/19-pannello-storico.jpg" width="400"><br>**Scheda del personaggio con lo storico di moderazione** | <img src="docs/immagini/20-pannello-banca.jpg" width="400"><br>**Il contenuto di una banca** |

### Cosa fa

| Sezione | Funzioni |
|---|---|
| **Panoramica** | Stato e tempo di attività, accensione, spegnimento e riavvio con preavviso ai giocatori (da 1 a 15 minuti, **annullabile**), salvataggio del mondo, annunci, serate a tema, equilibrio fra Ordine e Caos con i due campioni, risorse della macchina. Dopo un crash mostra il riavvio automatico in arrivo, con «Lascia spento». |
| **Mappa del mondo** | Le 10 terre del server in tasselli a più livelli di zoom, fino a 1 pixel per casella e oltre, con il **rilievo ombreggiato**. Trascinamento, rotella e pizzico; nomi dei luoghi, case e barche, griglia delle coordinate, ricerca di luoghi, giocatori e segnaposti. I giocatori compaiono in tempo reale, colorati per stato; i personaggi dell'amministratore collegato sono evidenziati. |
| **Segnaposti** | 10 tipi (evento, pericolo, tesoro, dungeon, città, portale, missione, problema, nota, punto di interesse), con titolo, nota e un'area circolare facoltativa. Condivisi fra gli amministratori, filtrabili per tipo, spostabili con un clic. |
| **Menu della mappa** | Con il tasto destro (o una pressione lunga): aggiungi un segnaposto, porta qui il tuo personaggio, teletrasporta qui un giocatore o tutti, copia le coordinate. |
| **Giocatori** | Elenco in tempo reale, ordinabile e filtrabile; scheda completa con salute, abilità, equipaggiamento e oro; **selezione multipla** con azioni di gruppo. |
| **Azioni sui personaggi** | Messaggio privato, teletrasporto (a un luogo, a coordinate o con un clic sulla mappa, anche per chi è disconnesso), «vai da lui» e «richiamalo da me», cura, resurrezione, congelamento, espulsione, ispirazione, oro in banca, protezione del principiante. |
| **Moderazione** | Richieste di aiuto dei giocatori con risposta (identificate dal personaggio e dall'ora d'invio), annunci colorati, sorveglianza (criminali, assassini, più personaggi dallo stesso IP), **prigione**, account bloccati, account dallo stesso indirizzo. |
| **Account** | Elenco con filtri, livello di accesso, blocco, cambio password, eliminazione. A server spento resta consultabile, letto dal file degli account. |
| **Storico di moderazione** | Nella scheda di ogni account e personaggio: le azioni fatte dal pannello (prigione, blocchi, livelli, messaggi, oro...) con chi le ha fatte, e le **note di moderazione** dello staff. |
| **Indirizzi IP** | Nella scheda dell'account gli indirizzi da cui ha fatto accesso e gli altri account che li hanno usati; in Moderazione gli indirizzi condivisi da più account, con quelli bloccati in evidenza (per riconoscere chi aggira un blocco). Dai salvataggi del gioco, anche a server spento. |
| **Zaino e banca** | Dalla scheda del personaggio: il contenuto dello zaino e della cassetta in banca, con i contenitori annidati e il saldo (sola lettura). |
| **Link alla mappa** | «Link alla posizione» nella scheda del personaggio e «Copia il link a questo punto» nel menu della mappa: un indirizzo `…/ultima-admin/#mappa/<terra>/<x>/<y>` che apre il pannello centrato lì. |
| **Stato del mondo e statistiche** | Popolazione per terra, creature più numerose, case, barche, gilde; storico di giocatori, memoria, CPU, cicli al secondo ed equilibrio (da 6 ore a 1 anno), orari di gioco, giocatori più presenti, avvii e crash. |
| **Impostazioni di gioco** | Le 131 regole di `MyServerSettings` modificabili dal browser, raggruppate e descritte in italiano, applicate senza ricompilare, con **minimi e massimi** e il segno «al riavvio» per quelle lette solo all'avvio. |
| **Testi e guida** | Messaggio del giorno, regole, pagine della guida in gioco; il **bollettino dell'Equilibrio**, scritto da solo ogni lunedì in cima al messaggio del giorno (o pubblicato a mano). |
| **Serate a tema** | Dalla Panoramica: per alcune ore chi è in gioco o entra riceve una volta ispirazione e un assegno d'oro, con un annuncio a tema (caccia, Gauntlet, fortuna, pesca o libero); si può terminare prima. |
| **Console, backup, registro** | Console dal vivo con invio di comandi (filtrati); backup coerenti creati, scaricati e ripristinati; registro di ogni azione degli amministratori. |
| **Telefono** | L'interfaccia funziona anche su telefono: menu laterale a scomparsa, mappa con pizzico e tocchi, finestre che scorrono. |
| **Stato per il bot** | `/api/locale/stato` e `/api/locale/cronaca` rispondono solo in locale (e Apache li nega): il bot Telegram di Balthasar ne ricava `/ultima`, gli avvisi (crash del gioco, richieste di aiuto, backup notturno mancante) e le pubblicazioni nel canale. |

### La prigione

La prigione vale per l'**account**: il personaggio indicato finisce nella cella dello staff, e con lui ogni altro personaggio dell'account che entra in gioco. Di base la cella è una copia isolata del carcere di Peter su Serpent Island, irraggiungibile a piedi (il carcere di Peter vero è la stanza dell'introduzione dei personaggi nuovi, e lì i detenuti non devono stare):

- la regione è del tipo `Jail` che il gioco già conosce: niente incantesimi, combattimento, menu «sono bloccato», viaggi magici, Bracciale del Vincolo, Sacchetto dell'Invio, cancellazione dei personaggi; nessuno ci arriva con la magia o a piedi;
- la pena può durare da 15 minuti a una settimana, oppure fino alla liberazione, e **scorre solo mentre l'account è in gioco**; il motivo lo legge il giocatore;
- alla scadenza ogni personaggio torna da solo dov'era; chi esce in qualunque modo viene riportato subito in cella;
- il registro dei detenuti si riscrive a ogni salvataggio del mondo, con una copia di riserva (`Saves/Pannello/prigione.txt` e `.bak`). Cella e area si cambiano in **Impostazioni → Moderazione e prigione** (hanno effetto al riavvio).

### Come funziona

```
browser ──HTTPS──▶ Apache /ultima-admin/ ──▶ pannello (Python, 127.0.0.1:8095)   ← servizio systemd
                                                │ avvia e ferma il gioco come processo figlio
                                                ▼
                                      mono AdventuresServer.exe  (UA_PANNELLO=1)
                                      ├── API interna 127.0.0.1:2595 (PannelloApi.cs, con gettone)
                                      └── porta di gioco 2593 ◀── client TazUO

bot Telegram (stessa macchina) ──▶ 127.0.0.1:8095/api/locale/{stato,cronaca} ──▶ canale @ultima_adventures_ita
```

- **Accesso.** Si entra con un account del gioco di livello Administrator o superiore. La password si verifica contro l'impronta salvata in `accounts.xml` e non viene mai conservata; la sessione è un cookie `HttpOnly` e `SameSite=Strict`; dopo 5 tentativi falliti l'indirizzo attende 10 minuti; le richieste che modificano qualcosa accettano solo JSON.
- **Sempre acceso, o a richiesta.** Il servizio è il pannello; il gioco è un suo processo figlio e parte con lui (`"avvio_automatico": true`, il predefinito). Con `false` si accende solo dal pannello, e un riavvio del pannello lo riaccende solo se era acceso. Lo spegnimento salva il mondo; dopo un crash il gioco riparte da solo (al massimo 3 volte in 10 minuti).
- **Thread del gioco.** RunUO non è thread-safe: l'API interna mette le richieste in coda e le esegue sul thread principale del server. Una richiesta che non parte entro 15 secondi viene annullata, non eseguita più tardi.
- **Supervisione.** Il gioco scrive `[pannello-uscita] arresto` o `[pannello-uscita] riavvio` prima di uscire: il pannello distingue così uno spegnimento voluto, un riavvio chiesto dall'interno e un crash.
- **Impostazioni.** `PannelloConfig` legge `Data/pannello-impostazioni.cfg`; i metodi di `MyServerSettings` ne prendono i valori, con il valore del codice come predefinito.
- **Mappa.** I tasselli si generano dai file `map*.mul` e `statics*.mul`, con i colori di `radarcol.mul` e l'ombreggiatura calcolata dalle altezze (`Pannello/strumenti/genera_mappe.py`).
- **Pagine di stato.** `/api/pubblico` (stato e giocatori online, in JSON) e `/api/sonda` (200 se il gioco è acceso, 503 se è spento) servono alle pagine esterne, senza accesso.
- **Cronaca e bollettino.** Il gioco tiene le ultime 200 imprese in memoria (`PannelloCronaca.cs`); il pannello scrive ogni lunedì `Info/Bollettino.txt`, che il gioco mette in cima al messaggio del giorno.

---

## Installazione

### Server (Debian / Linux 64 bit)

I file sono in [`Deploy/server-debian/`](Deploy/server-debian/LEGGIMI.txt).

```bash
sudo ./installa-server.sh ultima-adventures-server.tar.gz nome.dyndns.esempio
```

Lo script:
- crea l'utente di servizio;
- installa Mono 6.12 e il server in `/opt/ultima-adventures`;
- attiva il servizio systemd `ultima-adventures`, con riavvio automatico e backup notturni dei salvataggi.

Comandi utili:

```bash
journalctl -u ultima-adventures -f          # console del server in tempo reale
ultima-console save                         # salva il mondo
ultima-console "bc Messaggio per tutti"     # messaggio a tutti i giocatori
sudo systemctl stop ultima-adventures       # salva e spegne
```

Ricorda di aprire e inoltrare sul router la porta **TCP 2593**.

Questo è il primo passo. Con il **pannello di amministrazione** (consigliato, vedi sotto) il servizio `ultima-adventures` viene sostituito da `ultima-pannello`, che avvia e sorveglia il gioco; i comandi diventano `journalctl -u ultima-pannello -f` e i pulsanti del pannello.

### Pannello di amministrazione

I file sono in [`Deploy/pannello/`](Deploy/pannello/). Sul computer dove hai il repository e i dati del server:

```bash
python3 Pannello/strumenti/genera_mappe.py Server/Files ~/tasselli    # una volta sola, circa 2 minuti
Deploy/pannello/crea-pacchetto.sh ~/tasselli ~/pacchetto-pannello
```

Poi, sul server già installato con `installa-server.sh`:

```bash
sudo ./installa-pannello.sh pannello.tar.gz nome.dyndns.esempio
```

Lo script:
- installa `python3-aiohttp` e `python3-psutil`;
- salva il mondo, ferma il servizio `ultima-adventures` e lo toglie da systemd: **da qui in poi il gioco è un processo del pannello**, che lo avvia con sé e lo riavvia dopo un crash;
- fa un backup dei salvataggi e degli script attuali, poi copia **tutti gli script del gioco** dal repository e i dati aggiornati (parole chiave dei dialoghi; le pagine della guida solo se non sono state modificate dal pannello);
- applica le correzioni ai testi (idempotenti) e, una volta sola, azzera la cronaca dei banditori ereditata dallo shard originale;
- installa il backup notturno coerente (`backup-salvataggi.sh`, `ultima-backup.service`) e restringe i permessi di salvataggi e backup;
- installa il servizio `ultima-pannello` (con `UMask=0027`) e la configurazione di Apache per `https://<indirizzo>/ultima-admin/`.

Lo script si rilancia per ogni aggiornamento: salva il mondo, aggiorna e riaccende il gioco (la prima compilazione degli script richiede 1–2 minuti). Dopo un aggiornamento conviene ricaricare il pannello nel browser con **Ctrl+Shift+R**.

```bash
journalctl -u ultima-pannello -f     # pannello e console del gioco in tempo reale
ultima-console save                  # i comandi da terminale continuano a funzionare
```

### Manuale sul web

I file sono in [`Deploy/manuale/`](Deploy/manuale/):

```bash
python3 Deploy/manuale/prepara-manuale.py manuale-web/web "Torna al sito"
sudo ./installa-manuale.sh           # dalla cartella con web/ e ultima-adventures.conf
```

Il manuale diventa leggibile su `https://<sito>/ultima-adventures/manuale/`, con indice, ricerca e il pulsante per scaricare il PDF.

<p align="center">
  <img src="docs/immagini/16-manuale-online.jpg" alt="Il manuale online" width="640">
</p>

### Client (Windows 10/11 e Debian, 64 bit)

Il client consigliato è **[TazUO](https://github.com/PlayTazUO/TazUO)**, che ha build native per Windows e Linux. In [`Deploy/client/`](Deploy/client/LEGGIMI.txt) trovi:
- il profilo di collegamento Internet (`Profili/internet.json`);
- gli script di avvio, `Gioca - Internet.bat` su Windows e `gioca.sh` su Linux;
- `installa-collegamenti.sh` per aggiungere la voce al menu delle applicazioni su Linux;
- in [`server-in-casa/`](Deploy/client/server-in-casa/LEGGIMI.txt), i profili per chi ospita il server nella propria rete o sullo stesso PC (non sono nella release pubblica).

Il repository contiene solo profili e script: il **client completo**, con TazUO, i dati del gioco tradotti (`Cliloc.ita`, `skills.mul`) e il manuale, pesa circa 1,7 GB e si scarica dalle **[Releases](https://github.com/Indr1d-C0ld/Ultima-Adventures-ITA/releases/latest)**: `UltimaAdventures-ITA-Windows.zip` per Windows, `UltimaAdventures-ITA-Linux.tar.gz` per Linux. È già configurato per il server pubblico `timrouter.dns.army`, porta 2593; per un altro server basta cambiare l'indirizzo in `Profili/*.json`.

---

## Configurazione

| Cosa | Dove |
|---|---|
| Soglie di protezione, progressione ed Equilibrio | `Server/Scripts/MyServerSettings.cs` |
| Indirizzo pubblico del server | `Server/Data/indirizzo-pubblico.txt` (file locale) |
| Lingua e registrazione dei testi non tradotti | `Server/Data/Localization/config.txt` (`lingua=it`, `registra-mancanti=no`; `si` annota i testi non tradotti in `Logs/localization-missing.tsv`) |
| Argomenti della guida in gioco | `Server/Data/Guida/*.txt` |
| Messaggio del giorno e regole | `Server/Info/News.txt`, `Server/Info/Rules.txt` |
| Ripartire con un mondo pulito | creare `Server/Data/pulizia-mondo.txt` prima dell'avvio |
| Primo amministratore | `Server/Data/primo-owner.txt` (nome dell'account) |
| Impostazioni modificate dal pannello | `Server/Data/pannello-impostazioni.cfg` (lo scrive il pannello; le chiavi assenti usano il valore del codice) |
| Pannello: porte, percorsi, backup, avvio e riavvio automatico | `config.json` del pannello (vedi [`Pannello/config.example.json`](Pannello/config.example.json)) |
| Cella e area della prigione | Impostazioni del pannello, gruppo «Moderazione e prigione» (di base Serpent Island, 2285,1321, 24×22) |
| Minimi e massimi delle impostazioni | `Pannello/impostazioni-meta.json` (pannello) e `m_Limiti` in `Server/Scripts/Server Functions/Pannello/PannelloConfig.cs` (gioco): vanno tenuti allineati |
| Backup da tenere | `config.json` del pannello: `backup_da_tenere` (per tipo, predefinito 20) e `backup_notturni_da_tenere` (predefinito 14) |
| Copie automatiche del gioco | `BackupRetentionDays` in `Server/Scripts/Server Functions/Misc/AutoSave.cs` (12 ore) |
| Canale Telegram della cronaca | `ULTIMA_CANALE` nel `.env` del bot di amministrazione di Balthasar (repository separato) |
| Bollettino dell'Equilibrio | scritto dal pannello in `Server/Info/Bollettino.txt` ogni lunedì alle 6, o con «Pubblica ora» in Testi e guida |

---

## Struttura del repository

```
Server/
  Server/                 core RunUO (C#), con il motore di traduzione Localization.cs
  Scripts/                script di gioco (meccaniche, PNG, oggetti...)
  Data/Localization/it/   traduzioni: interfaccia, dialoghi, libri, parole chiave
  Data/Guida/             argomenti della guida in gioco
  Scripts/Server Functions/Pannello/   API interna, supervisione, impostazioni con limiti, prigione, cronaca, serate
  Scripts/Server Functions/Beginner/   protezione del principiante, percorso del nuovo arrivato, progressione
  Scripts/Server Functions/Logging/    cronaca dei banditori (CronacaItaliana.cs)
  Info/                   messaggio del giorno, regole, cronaca, bollettino
Pannello/
  pannello/               applicazione web (Python, aiohttp) e backup notturno (backup_notturno.py)
  static/                 interfaccia (HTML, CSS, JavaScript: mappa e grafici su canvas)
  strumenti/              generatore dei tasselli della mappa, catalogo delle impostazioni
Documentazione/           manuale (Markdown, HTML e PDF)
Deploy/
  server-debian/          installazione del server come servizio systemd
  pannello/               pacchetto e installazione del pannello (systemd, Apache)
  manuale/                pubblicazione del manuale sul web
  client/                 profilo Internet e script di avvio del client TazUO; server-in-casa/ per LAN e stesso PC
docs/immagini/            screenshot
.github/                  modelli di issue e di pull request
CHANGELOG.md              registro delle modifiche
CONTRIBUTING.md, CODE_OF_CONDUCT.md, SECURITY.md, LICENSE (GPL-3.0)
```

---

## Come funziona la traduzione

Il codice e i salvataggi del server restano **in inglese**: la traduzione avviene **al volo**, sui pacchetti inviati al client.

1. Ogni testo in uscita (messaggi, finestre, nomi, proprietà degli oggetti) passa da `Server.Localization`.
2. Il testo viene cercato prima nel **dizionario esatto**. Se non c'è, si confronta con i **modelli** con segnaposto (`"You have {0} gold."` → `"Hai {0} monete d'oro."`): i segnaposto possono cambiare ordine e i valori catturati vengono tradotti a loro volta.
3. I testi lunghi vengono suddivisi per righe e per tag HTML. Il motore ignora i plurali inglesi aggiunti dal codice (`ingot` + `s`) e non applica modelli troppo generici.
4. Il parlato dei giocatori non viene mai tradotto. I messaggi ASCII che contengono lettere accentate passano automaticamente al formato Unicode.

Così si può tornare all'inglese cambiando una sola riga di configurazione, e gli aggiornamenti del codice originale restano facili da integrare.

---

## Crediti e licenza

- **Ultima Adventures** è opera di FinalTwist e della comunità che l'ha sviluppato negli anni, partendo da Ultima Odyssey e RunUO.
- **Ultima Online** è un marchio di Electronic Arts. Questo progetto non è affiliato né approvato da EA.
- Traduzione, nuove meccaniche e correzioni di questa edizione: Randolph Carter.

**Licenza.** Il codice di questa edizione è distribuito sotto la **GNU General Public License v3.0** (file [`LICENSE`](LICENSE)). RunUO, su cui si basa il server, è distribuito sotto GPL «versione 2 o successiva», compatibile con la GPL-3.0. I file di dati di Ultima Online (`.mul`, `Cliloc`) restano di Electronic Arts e non fanno parte del repository.

Come il progetto originale, questa edizione è distribuita **gratuitamente** e chiediamo di usarla **senza scopo di lucro**.

**Contribuire.** Segnalazioni, traduzioni e correzioni sono benvenute: leggi [`CONTRIBUTING.md`](CONTRIBUTING.md) e il [codice di condotta](CODE_OF_CONDUCT.md). Le vulnerabilità si segnalano in privato, come spiegato in [`SECURITY.md`](SECURITY.md).
