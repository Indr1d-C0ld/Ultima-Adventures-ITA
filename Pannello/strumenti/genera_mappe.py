#!/usr/bin/env python3
"""Genera le mappe del pannello (stile radar di UO) a livelli di zoom, in tasselli PNG 256x256.

Uso: python3 genera_mappe.py <cartella file .mul del server> <cartella di uscita>

Per ogni mappa registrata dal server legge terreno (mapN.mul) e oggetti statici (staidxN/staticsN),
sceglie per ogni casella l'elemento più alto e lo colora con radarcol.mul. Produce
<uscita>/<id>/<z>/<x>_<y>.png dove il livello massimo è 1 pixel per casella; gli zoom oltre
quel livello li ingrandisce il visualizzatore. Scrive anche <uscita>/mappe.json."""
import json, os, sys
import numpy as np
from PIL import Image

MAPPE = [  # id file, nome mostrato, larghezza, altezza (in caselle)
    (1, "Sosaria", 7168, 4096), (0, "Lodoria", 7168, 4096), (3, "Serpent Island", 2560, 2048),
    (4, "Isles of Dread", 1448, 1448), (5, "Savaged Empire", 1280, 4096), (2, "Underworld e DarkMoor", 2304, 1600),
    (33, "Gaia", 7168, 4096), (34, "Midlands", 7168, 4096), (35, "Aszuna", 7168, 4096), (36, "Underground", 7168, 4096),
]
TILE = 256

def radar(src):
    c = np.fromfile(os.path.join(src, "radarcol.mul"), dtype="<u2")
    r = ((c >> 10) & 0x1F) * 255 // 31
    g = ((c >> 5) & 0x1F) * 255 // 31
    b = (c & 0x1F) * 255 // 31
    return np.stack([r, g, b], axis=1).astype(np.uint8)

def immagine(src, mid, cols):
    raw = np.fromfile(os.path.join(src, f"map{mid}.mul"), dtype=np.uint8)
    nblk = raw.size // 196
    bh = 512 if mid not in (2, 3, 4, 5) else {2: 200, 3: 256, 4: 181, 5: 512}[mid]
    bw = nblk // bh
    W, H = bw * 8, bh * 8
    blk = raw[: bw * bh * 196].reshape(bw, bh, 196)[:, :, 4:].reshape(bw, bh, 64, 3)
    tid = (blk[..., 0].astype(np.uint16) | (blk[..., 1].astype(np.uint16) << 8)) & 0x3FFF
    tz = blk[..., 2].astype(np.int8).astype(np.int16)
    # cella (cy*8+cx) del blocco (bx,by) -> pixel (by*8+cy, bx*8+cx)
    land_id = tid.reshape(bw, bh, 8, 8).transpose(1, 2, 0, 3).reshape(H, W)
    land_z = tz.reshape(bw, bh, 8, 8).transpose(1, 2, 0, 3).reshape(H, W)
    color = cols[land_id].copy()
    top_z = land_z.copy()
    idx_path, st_path = os.path.join(src, f"staidx{mid}.mul"), os.path.join(src, f"statics{mid}.mul")
    if os.path.exists(st_path) and os.path.getsize(st_path) > 0:
        idx = np.fromfile(idx_path, dtype="<i4").reshape(-1, 3)[: bw * bh]
        st = np.fromfile(st_path, dtype=np.uint8)
        ok = (idx[:, 0] >= 0) & (idx[:, 1] > 0) & (idx[:, 0] + idx[:, 1] <= st.size)
        blocks = np.nonzero(ok)[0]
        counts = idx[blocks, 1] // 7
        starts = idx[blocks, 0]
        # offset di ogni statico
        rep_blk = np.repeat(blocks, counts)
        within = np.arange(counts.sum()) - np.repeat(np.cumsum(counts) - counts, counts)
        off = np.repeat(starts, counts) + within * 7
        sid = (st[off].astype(np.uint16) | (st[off + 1].astype(np.uint16) << 8)) & 0x3FFF
        sx, sy = st[off + 2].astype(np.int64) & 7, st[off + 3].astype(np.int64) & 7
        sz = st[off + 4].astype(np.int8).astype(np.int16)
        bx, by = rep_blk // bh, rep_blk % bh
        px, py = bx * 8 + sx, by * 8 + sy
        cell = py * W + px
        order = np.lexsort((sz, cell))                 # per cella, z crescente: l'ultimo è il più alto
        cell_s, last = cell[order], np.r_[cell[order][1:] != cell[order][:-1], True]
        c_top, z_top, id_top = cell_s[last], sz[order][last], sid[order][last]
        flat_z = top_z.reshape(-1)
        sopra = z_top >= flat_z[c_top]
        color.reshape(-1, 3)[c_top[sopra]] = cols[0x4000 + id_top[sopra].astype(np.int64)]
        top_z.reshape(-1)[c_top[sopra]] = z_top[sopra]
    return Image.fromarray(ombreggia(color, top_z), "RGB"), W, H

def ombreggia(color, z, forza=0.035):
    """Rilievo ombreggiato: luce da nord-ovest, pendenza stimata dalle caselle vicine."""
    zf = z.astype(np.float32)
    p = np.pad(zf, 1, mode="edge")
    dx = (p[1:-1, 2:] - p[1:-1, :-2]) / 2          # est - ovest
    dy = (p[2:, 1:-1] - p[:-2, 1:-1]) / 2          # sud - nord
    luce = 1.0 - forza * (dx + dy)                  # i pendii rivolti a nord-ovest si schiariscono
    luce = np.clip(luce, 0.62, 1.32)[..., None]
    return np.clip(color.astype(np.float32) * luce, 0, 255).astype(np.uint8)

def piramide(img, out, W, H):
    zmax = 0
    while (max(W, H) >> zmax) > TILE:
        zmax += 1
    livelli = []
    for lv in range(zmax, -1, -1):           # lv = quante volte dimezzare
        z = zmax - lv
        w, h = max(1, W >> lv), max(1, H >> lv)
        im = img if lv == 0 else img.resize((w, h), Image.LANCZOS)
        d = os.path.join(out, str(z)); os.makedirs(d, exist_ok=True)
        for ty in range((h + TILE - 1) // TILE):
            for tx in range((w + TILE - 1) // TILE):
                t = im.crop((tx * TILE, ty * TILE, min(w, (tx + 1) * TILE), min(h, (ty + 1) * TILE)))
                if t.size != (TILE, TILE):
                    full = Image.new("RGB", (TILE, TILE), (0, 0, 0)); full.paste(t, (0, 0)); t = full
                t.save(os.path.join(d, f"{tx}_{ty}.png"), optimize=True)
        livelli.append(z)
    return zmax

def main(src, out):
    cols = radar(src)
    info = []
    for mid, nome, W0, H0 in MAPPE:
        if not os.path.exists(os.path.join(src, f"map{mid}.mul")):
            continue
        img, W, H = immagine(src, mid, cols)
        dest = os.path.join(out, str(mid))
        zmax = piramide(img, dest, W, H)
        img.reduce(8).save(os.path.join(out, f"anteprima-{mid}.png"))
        info.append({"id": mid, "nome": nome, "larghezza": W, "altezza": H, "zoom_nativo": zmax, "tassello": TILE})
        print(f"mappa {mid} {nome}: {W}x{H}, livelli 0..{zmax}", flush=True)
    with open(os.path.join(out, "mappe.json"), "w", encoding="utf-8") as f:
        json.dump(info, f, ensure_ascii=False, indent=1)

if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
