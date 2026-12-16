# Registro delle modifiche

Le modifiche più importanti di questa edizione, dalla più recente. I dettagli di ogni voce sono nei messaggi dei commit indicati.

## 16 dicembre 2026 — Un mondo più vivo, strumenti per lo staff

### Cronaca dei banditori in italiano (`e328b40`)
- Le righe della cronaca si compongono direttamente in italiano (`Server Functions/Logging/CronacaItaliana.cs`). Prima erano frasi inglesi che il traduttore non copriva.
  - Soggetto con il titolo del personaggio: livello più mestiere, per esempio «Gambero, gran maestro arciere».
  - Accordo al femminile.
  - Nomi di creature e oggetti presi dal dizionario del gioco, con l'articolo italiano.
  - Le frasi delle missioni sono riconosciute come frasi intere oppure come verbo più oggetto.
- Coperte tutte le voci: battaglie, trappole, lotteria e investimenti, animali, studio, gran maestri, bottini, missioni, taglie, ingressi nel reame (compreso l'annuncio a tutti), morti, assassini ricercati.
- In italiano anche i banditori («Udite, udite!»), il libro della cronaca (menu, titoli, messaggi) e le chiacchiere di taverna («…che ha sconfitto…»).

### Strumenti per l'amministratore (`1a212a9`)
- **Storico di moderazione** nelle schede di account e personaggio, preso dal registro del pannello, e **note di moderazione** dello staff.
- **Indirizzi IP**: quelli usati da un account e gli altri account che li hanno usati. In Moderazione, gli indirizzi condivisi da più account, con quelli bloccati in evidenza. I dati vengono da `accounts.xml`, quindi funzionano anche a server spento.
- **Zaino e banca** di un personaggio, con i contenitori annidati e il saldo, in sola lettura.
- **Link diretti alla mappa**: `#mappa/<terra>/<x>/<y>`, dalla scheda del personaggio e dal menu della mappa.

### Un mondo che si racconta (`48b89e1`)
- **Cronaca delle imprese per il canale Telegram** [@ultima_adventures_ita](https://t.me/ultima_adventures_ita):
  - imprese raccolte: boss sconfitti, manufatti leggendari, missioni compiute;
  - percorso dei dati: `PannelloCronaca.cs` nel gioco, poi l'API interna `cronaca`, poi il pannello su `/api/locale/cronaca` (solo da 127.0.0.1), poi il bot di amministrazione di Balthasar, che pubblica.
- **Riposo in compagnia**: chi esce dal gioco nello stesso posto sicuro di altri avventurieri accumula ispirazione +50% con un compagno, +100% con due o più. Valgono solo account e indirizzi diversi.
- **Bollettino dell'Equilibrio**: ogni lunedì alle 6 il pannello scrive `Info/Bollettino.txt` (andamento della settimana, campioni, avventurieri, ore di gioco) e il gioco lo mostra in cima al messaggio del giorno.
- **Serate a tema** dal pannello:
  - per 1–12 ore, chi è in gioco o entra riceve una volta per account ispirazione e/o un assegno d'oro;
  - annunci a tema: caccia, Gauntlet, fortuna, pesca o testo libero;
  - in gioco, `[serata` dice cosa c'è in corso.

### La prima ora di gioco (`90044af`)
- **Percorso del nuovo arrivato**:
  - tre tappe dopo l'introduzione: banca, maestro, guaritore;
  - 50 monete per ogni tappa e, alla fine, 300 monete e 30 minuti di ispirazione;
  - `[percorso` mostra le tappe e la direzione verso banchiere, maestro e guaritore più vicini.
- **Protezione del principiante**: i punti comprati dai maestri non contano più per la soglia dei 300 (`PlayerMobile` versione 70).
- **Veterani come maestri**: il ritratto di un giocatore esperto fuori gioco si presenta ai nuovi arrivati e insegna fino a 80.
- **Prigione dello staff** spostata in una copia isolata e inutilizzata del carcere di Peter. Il carcere vero è la stanza dell'introduzione.

### Comunità e licenza (`3407e8a`, `90951b7`)
- Licenza **GPL-3.0**, `CONTRIBUTING.md`, `CODE_OF_CONDUCT.md`, `SECURITY.md`, modelli di issue e di pull request. Le vulnerabilità si segnalano in privato dalla scheda Security.
- Endpoint `/api/locale/stato` per il bot di amministrazione. Risponde solo in locale ed è negato da Apache.

## 15 dicembre 2026 — Audit completo: sicurezza, affidabilità, prigione, testi

### Sicurezza e dati (`b8d6924`)
- **Chiusi** RemoteAdmin di RunUO (pacchetto 0xF1 sulla porta di gioco) e il server UO Architect (porta 2594).
- **Un solo processo di gioco**: avvio, arresto e riavvio sotto un unico lock. I riavvii e gli spegnimenti chiesti dall'interno del gioco passano dal pannello (`PannelloSupervisione.cs`, variabile `UA_PANNELLO=1`). L'arresto passa dall'API, non dalla console.
- **Console e FIFO**: rifiutati gli a capo, `shutdown`, `restart` e `pages`.
- **Prigione**: il registro si riscrive a ogni salvataggio del mondo, con una copia `.bak`.
- **Impostazioni con minimi e massimi**: indicati nel catalogo, controllati dal pannello e applicati dal gioco. Prima alcune bloccavano il server (`StatBonusCap`, `SpellDamage`, `HomeDecay`, `PrigioneMappa`...). Segnate quelle che valgono solo al riavvio; tolte quelle inutilizzate.
- **Backup coerenti**:
  - durante la copia i salvataggi automatici sono sospesi, e si controlla che `Saves` non cambi;
  - l'archivio si scrive come `.parziale`, si verifica e solo allora si rinomina;
  - rotazione separata per tipo; backup notturno fatto dal pannello.
- Le **copie automatiche** del gioco scendono da 3 giorni (216 copie, 28 GB) a 12 ore.
- **Permessi**: `UMask=0027`, backup 0640. Salvataggi e impronte delle password non sono leggibili dagli altri utenti.

### Pannello (`aad7824`)
- Le pagine mostrano gli errori con «Riprova» invece di restare su «Caricamento…».
- Conto alla rovescia annullabile; «Lascia spento» per il riavvio automatico dopo un crash.
- Sessioni ricontrollate sull'account e controllo di grado su livello, password, blocco ed eliminazione.
- Le azioni scadute non vengono più eseguite in ritardo.
- Richieste di aiuto identificate dal personaggio e dall'ora d'invio, non dalla posizione nell'elenco.
- Uso da telefono: pizzico sulla mappa, tocchi brevi, menu laterale, finestre che scorrono.

### Prigione, testi e prima ora (`93fa31e`)
- **Prigione**:
  - regione di tipo `Jail`, che blocca Bracciale del Vincolo, Sacchetto dell'Invio, viaggi magici e cancellazione del personaggio;
  - pena per account, che scorre solo mentre si è in gioco;
  - ritorno immediato in cella e visitatori respinti.
- **Addestramento a voce in italiano**: «addestra» funziona anche senza il nome del maestro, «addestra magia» dice il prezzo. Elenco e menu usano le regole reali (soglia 40, massimo `TrainerMaxSkill`).
- **Avvisi prima della fine della protezione del principiante**.
- **Parole chiave dei dialoghi**: lo spazio accanto al jolly vale come confine di parola, così `*oro*` non scatta più in «lavoro».
- **Testi**:
  - cronaca dei banditori azzerata (conteneva la storia dello shard originale);
  - `[DominateCreature` registrato;
  - corrette notizie, regole e manuale.
- **Client**: la release contiene solo il profilo Internet. I profili per la rete di casa sono in `Deploy/client/server-in-casa/`.

## 27–28 novembre 2026
- Pannello di amministrazione web, server sempre acceso, manuale online, release del client per Windows e Linux.

## 15–19 novembre 2026
- Traduzione italiana completa, protezione del principiante, progressione rivista, guida in gioco, manuale, correzioni di bug: vedi il [README](README.md#novità).
