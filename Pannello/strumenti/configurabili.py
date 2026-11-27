#!/usr/bin/env python3
"""Rende configurabili dal pannello le impostazioni di MyServerSettings che restituiscono un valore fisso.
Uso: python3 configurabili.py <MyServerSettings.cs> <impostazioni-meta.json>
Ogni metodo "public static T Nome() { ... return LETTERALE; }" (corpo: solo commenti + un return) diventa
"return PannelloConfig.T( "Nome", LETTERALE );". I metodi già trasformati vengono riconosciuti e ricatalogati.
Scrive il catalogo (nome, tipo, predefinito, descrizione dal commento) per il pannello."""
import json, re, sys
src, meta = sys.argv[1], sys.argv[2]
data = open(src, 'rb').read().decode('utf-8')
nl = '\r\n' if '\r\n' in data else '\n'
TIPI = {'int': 'Int', 'double': 'Double', 'bool': 'Bool', 'string': 'Str'}
pat = re.compile(r'(public static (int|double|bool|string) (\w+)\(\s*\)\s*(?://[^\n]*)?\s*\{)(.*?)(\n[ \t]*\})', re.S)
cat, n = [], 0
def lit_ok(t, v):
    v = v.strip()
    if t == 'bool': return v in ('true', 'false')
    if t == 'string': return re.fullmatch(r'"[^"\\]*"', v) is not None
    return re.fullmatch(r'-?\d+(\.\d+)?', v) is not None
def sub(m):
    global n
    head, t, name, body, tail = m.group(1), m.group(2), m.group(3), m.group(4), m.group(5)
    hcomment = re.search(r'//([^\n]*)', head)
    comments = [c.strip() for c in re.findall(r'//([^\n]*)', body)] + ([hcomment.group(1).strip()] if hcomment else [])
    code = re.sub(r'//[^\n]*', '', body).strip()
    m2 = re.fullmatch(r'return\s+PannelloConfig\.(?:Int|Double|Bool|Str)\(\s*"(\w+)",\s*(.+?)\s*\);', code, re.S)
    if m2:
        cat.append({'nome': name, 'tipo': t, 'predefinito': json.loads(m2.group(2)) if t != 'string' else m2.group(2).strip()[1:-1], 'descrizione': ' '.join(c for c in comments if c)})
        return m.group(0)
    m1 = re.fullmatch(r'return\s+(.+?)\s*;', code, re.S)
    if not m1 or not lit_ok(t, m1.group(1)):
        return m.group(0)
    v = m1.group(1).strip()
    cat.append({'nome': name, 'tipo': t, 'predefinito': (v[1:-1] if t == 'string' else json.loads(v)), 'descrizione': ' '.join(c for c in comments if c)})
    n += 1
    new_body = body.replace(m1.group(0), f'return PannelloConfig.{TIPI[t]}( "{name}", {v} ); // regolabile dal pannello', 1)
    return head + new_body + tail
out = pat.sub(sub, data)
open(src, 'wb').write(out.encode('utf-8'))
json.dump(cat, open(meta, 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
print(f'trasformati {n}, catalogo {len(cat)}')
