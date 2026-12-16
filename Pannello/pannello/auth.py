"""Accesso al pannello con gli account del gioco: nome e password vengono verificati sull'impronta
salvata in Saves/Accounts/accounts.xml (la stessa usata dal server), e serve un livello
Administrator o superiore. Nessuna password viene salvata dal pannello."""
from __future__ import annotations

import hashlib
import hmac
import os
import time
import xml.etree.ElementTree as ET

LIVELLI = ["Player", "Counselor", "GameMaster", "Seer", "Administrator", "Developer", "Owner"]


def _impronta(s: str, algoritmo) -> str:
    dati = s.encode("ascii", errors="replace")[:256]   # come Encoding.ASCII + buffer da 256 byte del server
    return "-".join(f"{b:02X}" for b in algoritmo(dati).digest())


class Account:
    def __init__(self, el: ET.Element):
        self.nome = el.findtext("username") or ""
        self.livello = el.findtext("accessLevel") or "Player"
        self.plain = el.findtext("password")
        self.md5 = el.findtext("cryptPassword")
        self.sha1 = el.findtext("newCryptPassword")
        self.creato = el.findtext("created")
        self.ultimo = el.findtext("lastLogin")
        try:
            self.bloccato = bool(int(el.findtext("flags") or "0") & 1)   # bit 0 = Banned
        except ValueError:
            self.bloccato = False
        chars = el.find("chars")
        self.personaggi = len(chars) if chars is not None else 0
        al = el.find("addressList")       # indirizzi da cui ha fatto accesso (il gioco ne tiene gli ultimi)
        self.ips = [ip.text.strip() for ip in al.findall("ip") if ip.text] if al is not None else []


    @property
    def grado(self) -> int:
        return LIVELLI.index(self.livello) if self.livello in LIVELLI else -1

    @property
    def amministratore(self) -> bool:
        return self.grado >= LIVELLI.index("Administrator")

    def impronta(self) -> str:
        """Riassunto della password salvata: se cambia, le sessioni aperte con quella vecchia decadono."""
        return hashlib.sha256(f"{self.plain}|{self.md5}|{self.sha1}".encode()).hexdigest()[:16]

    def verifica(self, password: str) -> bool:
        if self.plain is not None:
            return hmac.compare_digest(self.plain, password)
        if self.md5:
            return hmac.compare_digest(self.md5, _impronta(password, hashlib.md5))
        if self.sha1:
            return hmac.compare_digest(self.sha1, _impronta(self.nome + password, hashlib.sha1))
        return False


class Registro:
    """Legge (e rilegge quando cambia) l'elenco degli account dal salvataggio del mondo."""

    def __init__(self, server_dir: str):
        self.path = os.path.join(server_dir, "Saves", "Accounts", "accounts.xml")
        self._mtime = None
        self._account: dict[str, Account] = {}

    def _carica(self):
        try:
            m = os.path.getmtime(self.path)
        except OSError:
            self._account = {}
            return
        if m != self._mtime:
            try:
                root = ET.parse(self.path).getroot()
            except ET.ParseError:
                return          # file in scrittura proprio ora: si tengono i dati letti prima
            self._account = {a.nome.lower(): a for a in (Account(e) for e in root.findall("account"))}
            self._mtime = m

    def trova(self, nome: str) -> Account | None:
        self._carica()
        return self._account.get((nome or "").strip().lower())

    def tutti(self) -> list[Account]:

        self._carica()
        return list(self._account.values())

    def verifica(self, nome: str, password: str) -> Account | None:
        self._carica()
        a = self._account.get((nome or "").strip().lower())
        if a is None or not a.amministratore or not password:
            return None
        return a if a.verifica(password) else None


class Limitatore:
    """Dopo 5 tentativi falliti dallo stesso indirizzo, blocca i tentativi per 10 minuti."""

    def __init__(self, tentativi=5, finestra=600):
        self.tentativi, self.finestra = tentativi, finestra
        self.errori: dict[str, list[float]] = {}

    def bloccato(self, ip: str) -> int:
        now = time.time()
        lst = [t for t in self.errori.get(ip, []) if now - t < self.finestra]
        self.errori[ip] = lst
        return int(self.finestra - (now - lst[0])) if len(lst) >= self.tentativi else 0

    def errore(self, ip: str):
        self.errori.setdefault(ip, []).append(time.time())

    def successo(self, ip: str):
        self.errori.pop(ip, None)
