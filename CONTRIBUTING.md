# Contribuire a Ultima Adventures ITA

Grazie per voler dare una mano. Il progetto è in italiano: issue, commit e documentazione si scrivono in italiano (va bene anche l'inglese, se ti è più comodo: *English is welcome too*).

## Come aiutare

- **Segnalare un problema in gioco**: apri una issue con il modello «Problema in gioco». Indica dove eri (terra, città o coordinate se le conosci), cosa hai fatto, cosa ti aspettavi e cosa è successo.
- **Segnalare un errore di traduzione**: modello «Traduzione». Copia il testo esatto che vedi in gioco e, se puoi, proponi la versione corretta.
- **Proporre un'idea**: modello «Proposta».
- **Vulnerabilità di sicurezza**: **non** aprire una issue pubblica. Segui [`SECURITY.md`](SECURITY.md).

## Modificare il codice

1. Fai un fork e crea un ramo dal `master`.
2. Struttura del repository: vedi la sezione «Struttura del repository» del [README](README.md).
   - `Server/Scripts/` — script C# del gioco (RunUO 2.7, compilati dal server all'avvio).
   - `Server/Data/Localization/it/` — testi tradotti (TSV) e parole chiave dei dialoghi.
   - `Pannello/` — pannello di amministrazione (Python aiohttp + JavaScript senza dipendenze).
   - `Documentazione/Manuale/` — manuale in Markdown (HTML e PDF si rigenerano con `build_manual.py` e `build_pdf.py`).
   - `Deploy/` — script di installazione per Debian e pacchetti del client.
3. Prima della pull request:
   - gli script devono compilare (`csc` con i riferimenti di `Server/Data/Assemblies.cfg`, oppure avviando il server: «Scripts: Compiling C# scripts...done (0 errors)»);
   - il pannello deve partire: `python3 -m pannello --config config.json` dalla cartella `Pannello/`;
   - non includere salvataggi (`Server/Saves`), file `.mul`, password o token.
4. Stile: segui quello del file che modifichi (gli script originali usano tabulazioni e spesso fine riga CRLF: non convertire interi file). Commenti e messaggi nuovi in italiano.
5. Descrivi nella pull request cosa cambia per i giocatori o per l'amministratore e come l'hai provato.

## Traduzioni

Il glossario dei termini (nomi delle abilità, degli incantesimi, ...) è la base di tutta la traduzione: usa sempre gli stessi nomi che trovi in gioco e nel manuale. Per esempio l'abilità *Animal Taming* è **Addomesticare Animali**.

## Licenza

Contribuendo accetti che il tuo contributo sia distribuito sotto la licenza del progetto, la [GPL-3.0](LICENSE).
