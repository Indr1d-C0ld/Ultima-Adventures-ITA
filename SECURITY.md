# Sicurezza

## Segnalare una vulnerabilità

Se trovi una vulnerabilità nel server di gioco, negli script o nel pannello di amministrazione, **non aprire una issue pubblica**. Usa la segnalazione privata di GitHub: scheda **Security** del repository → **Report a vulnerability**.

Indica, se puoi:

- quale parte è coinvolta (script del gioco, pannello, installazione);
- come riprodurre il problema;
- che effetto ha (per esempio: accesso da amministratore, perdita di dati, server bloccato).

Rispondiamo appena possibile e ti teniamo aggiornato fino alla correzione.

## Versioni coperte

Solo il ramo `master` e l'ultima release del client.

## Note per chi installa il server

- Il pannello ascolta solo su `127.0.0.1` e va pubblicato dietro un proxy HTTPS (Apache, vedi `Deploy/pannello/`).
- L'amministrazione remota di RunUO (RemoteAdmin) e il server di UO Architect sono **disattivati**: non riattivarli su un server raggiungibile da Internet.
- I salvataggi contengono le impronte delle password: il servizio usa `UMask=0027` e i backup sono `0640`.
