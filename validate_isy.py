#!/usr/bin/env python3
"""Istanbul Sokak Yarislari - Unity'siz statik dogrulama (CI ve yerel).

Kullanim:  python3 validate_isy.py [--quiet]
Unity projesi depo kokunde ya da unity-game/ altinda olabilir (UNITY_DIR ortam degiskeni ile de verilebilir).
Cikti: her kontrol icin PASS / FAIL / WARN satiri; en az bir FAIL varsa cikis kodu 1.
Bu betik Unity derlemesinin ya da cihaz testinin yerini tutmaz; C# tip denetimi icin ci/IsyCheck.csproj kullanilir.
Yalnizca Python 3 standart kutuphanesi (PIL istege bagli, PNG boyutlari icin kullanilmaz).
"""
import json
import os
import re
import struct
import sys
from collections import defaultdict, Counter
from pathlib import Path

REPO = Path(__file__).resolve().parent


def find_unity_dir():
    env = os.environ.get('UNITY_DIR')
    if env:
        p = Path(env)
        if not p.is_absolute():
            p = REPO / p
        return p.resolve()
    if (REPO / 'unity-game' / 'Assets').is_dir():
        return REPO / 'unity-game'
    return REPO


UNITY = find_unity_dir()
ASSETS = UNITY / 'Assets'
PROJ = ASSETS / '_Project'
SCRIPTS = PROJ / 'Scripts'
EDITOR = PROJ / 'Editor'
RES = PROJ / 'Resources'
SHADERS = PROJ / 'Shaders'
LANGS = ['tr', 'en', 'de', 'es']
UNITY_VERSION = '6000.3.28f1'

results = []


def check(ok, label, detail=''):
    results.append(('PASS' if ok else 'FAIL', label, detail))
    return ok


def warn(label, detail=''):
    results.append(('WARN', label, detail))


def rel(p):
    try:
        return str(Path(p).relative_to(UNITY))
    except ValueError:
        return str(p)


def read(p):
    try:
        return Path(p).read_text(encoding='utf-8-sig', errors='replace')
    except OSError:
        return ''


# ----------------------------------------------------------------------------------------------------------------------
# C# lexer: yorumlari ve dize iceriklerini bosluga cevirir (satir numaralari korunur), dize sabitlerini toplar.
# Destek: // /* */ "..." @"..." $"..." $@"..." @$"..." 'c' ve ham dizeler (""" ... """, C# 11; LangVersion 9'da hata).
# ----------------------------------------------------------------------------------------------------------------------
class CsFile:
    def __init__(self, path):
        self.path = Path(path)
        self.src = read(path)
        self.literals = []      # (value, start, end, line)
        self.raw_strings = []   # satir numaralari
        self.lex_error = None
        self.code = self._lex()
        self._line_starts = [0] + [i + 1 for i, ch in enumerate(self.src) if ch == '\n']

    def line_of(self, pos):
        lo, hi = 0, len(self._line_starts) - 1
        while lo < hi:
            mid = (lo + hi + 1) // 2
            if self._line_starts[mid] <= pos:
                lo = mid
            else:
                hi = mid - 1
        return lo + 1

    def _lex(self):
        s = self.src
        n = len(s)
        out = list(s)

        def blank(a, b):
            for k in range(a, b):
                if out[k] != '\n':
                    out[k] = ' '

        def scan_string(i):
            """i: ilk tirnak oncesi onek baslangici. Dizenin bittigi konumu dondurur."""
            j = i
            verbatim = interp = False
            while j < n and s[j] in '@$':
                if s[j] == '@':
                    verbatim = True
                else:
                    interp = True
                j += 1
            if s.startswith('"""', j):
                # C# 11 ham dize: ayni sayida tirnakla biter
                q = j
                while q < n and s[q] == '"':
                    q += 1
                cnt = q - j
                end = s.find('"' * cnt, q)
                end = n if end < 0 else end + cnt
                self.raw_strings.append(self.line_of_pos(i))
                self.literals.append((s[q:end - cnt], i, end, None))
                blank(i, end)
                return end
            j += 1  # acilis tirnagi
            text_start = j
            buf = []
            while j < n:
                c = s[j]
                if verbatim:
                    if c == '"':
                        if j + 1 < n and s[j + 1] == '"':
                            buf.append('"'); blank(j, j + 2); j += 2; continue
                        break
                else:
                    if c == '\\' and j + 1 < n:
                        buf.append(s[j:j + 2]); blank(j, j + 2); j += 2; continue
                    if c == '"' or c == '\n':
                        break
                if interp and c == '{':
                    if j + 1 < n and s[j + 1] == '{':
                        buf.append('{'); blank(j, j + 2); j += 2; continue
                    # delik: kod; ic ice dizeler ve parantezler
                    depth = 0
                    k = j
                    while k < n:
                        ck = s[k]
                        if ck in '@$"' and (ck == '"' or (k + 1 < n and s[k + 1] in '"@$')):
                            k = scan_string(k); continue
                        if ck == "'":
                            k = scan_char(k); continue
                        if ck == '{':
                            depth += 1
                        elif ck == '}':
                            depth -= 1
                            if depth == 0:
                                k += 1
                                break
                        k += 1
                    buf.append('{}')
                    j = k
                    continue
                if interp and c == '}' and j + 1 < n and s[j + 1] == '}':
                    buf.append('}'); blank(j, j + 2); j += 2; continue
                buf.append(c)
                if c != '\n':
                    out[j] = ' '
                j += 1
            end = min(j + 1, n)
            value = ''.join(buf)
            if not verbatim:
                value = decode_escapes(value)
            self.literals.append((value, i, end, None))
            return end

        def scan_char(i):
            j = i + 1
            if j < n and s[j] == '\\':
                j += 2
                while j < n and s[j] != "'" and s[j] != '\n':
                    j += 1
            else:
                j += 1
            if j < n and s[j] == "'":
                blank(i + 1, j)
                return j + 1
            return i + 1  # tek tirnak degil (olmamali)

        self.line_of_pos = lambda p: s.count('\n', 0, p) + 1
        i = 0
        while i < n:
            c = s[i]
            if c == '/' and i + 1 < n and s[i + 1] == '/':
                j = s.find('\n', i)
                j = n if j < 0 else j
                blank(i, j); i = j; continue
            if c == '/' and i + 1 < n and s[i + 1] == '*':
                j = s.find('*/', i + 2)
                j = n if j < 0 else j + 2
                blank(i, j); i = j; continue
            if c == '"' or (c in '@$' and i + 1 < n and (s[i + 1] == '"' or (s[i + 1] in '@$' and i + 2 < n and s[i + 2] == '"'))):
                i = scan_string(i); continue
            if c == "'":
                i = scan_char(i); continue
            i += 1
        code = ''.join(out)
        self.literals = [(v, a, b, s.count('\n', 0, a) + 1) for (v, a, b, _) in self.literals]
        self.literals.sort(key=lambda t: t[1])
        return code

    def literal_at(self, pos):
        """pos konumunda (bosluklar atlanarak) baslayan dize sabiti; yoksa None."""
        for v, a, b, line in self.literals:
            if a == pos:
                return v
            if a > pos:
                break
        return None


def decode_escapes(v):
    rep = {'n': '\n', 't': '\t', 'r': '\r', '0': '\0', '\\': '\\', '"': '"', "'": "'"}
    out = []
    i = 0
    while i < len(v):
        if v[i] == '\\' and i + 1 < len(v):
            nxt = v[i + 1]
            if nxt == 'u' and i + 5 < len(v):
                try:
                    out.append(chr(int(v[i + 2:i + 6], 16))); i += 6; continue
                except ValueError:
                    pass
            out.append(rep.get(nxt, nxt)); i += 2; continue
        out.append(v[i]); i += 1
    return ''.join(out)


def match_paren(code, open_pos):
    """code[open_pos] == '(' ; kapanan parantezin konumu (yoksa -1)."""
    depth = 0
    pairs = {'(': ')', '[': ']', '{': '}'}
    stack = []
    for k in range(open_pos, len(code)):
        ch = code[k]
        if ch in pairs:
            stack.append(pairs[ch])
        elif ch in ')]}':
            if not stack or stack[-1] != ch:
                return -1
            stack.pop()
            if not stack:
                return k
    return -1


def split_args(code, open_pos):
    """Cagri argumanlarinin (baslangic, bitis) araliklari (ust seviye virgule gore)."""
    close = match_paren(code, open_pos)
    if close < 0:
        return []
    args = []
    depth = 0
    start = open_pos + 1
    k = start
    angle = 0
    while k < close:
        ch = code[k]
        if ch in '([{':
            depth += 1
        elif ch in ')]}':
            depth -= 1
        elif ch == ',' and depth == 0:
            args.append((start, k)); start = k + 1
        k += 1
    if code[start:close].strip() or args:
        args.append((start, close))
    return args


def arg_literal(f, span):
    """Arguman tek bir dize sabitiyse degeri; degilse None."""
    a, b = span
    txt = f.code[a:b]
    stripped = txt.strip()
    if not stripped:
        return None
    lead = a + (len(txt) - len(txt.lstrip()))
    for v, la, lb, line in f.literals:
        if la == lead:
            rest = f.code[lb:b].strip()
            return v if rest == '' else None
        if la > lead:
            break
    return None


def arg_concat_prefix(f, span):
    """'"onek" + x' biciminde ise onek."""
    a, b = span
    txt = f.code[a:b]
    lead = a + (len(txt) - len(txt.lstrip()))
    for v, la, lb, line in f.literals:
        if la == lead:
            rest = f.code[lb:b].lstrip()
            return v if rest.startswith('+') else None
        if la > lead:
            break
    return None


def calls(f, pattern):
    r"""pattern: cagri adinin regex'i (orn. r'\bLoc\.T'); (eslesme, acilis parantezi konumu) uretir."""
    for m in re.finditer(pattern + r'\s*(?:<[^<>()]*>)?\s*\(', f.code):
        yield m, m.end() - 1


# ----------------------------------------------------------------------------------------------------------------------
print_header = 'Istanbul Sokak Yarislari - statik dogrulama'
if not ASSETS.is_dir():
    print('FAIL  Unity projesi bulunamadi: ' + str(UNITY))
    sys.exit(1)

cs_paths = sorted(p for p in ASSETS.rglob('*.cs'))
files = [CsFile(p) for p in cs_paths]
by_name = {f.path.name: f for f in files}

# ---- proje meta verisi
pv = read(UNITY / 'ProjectSettings/ProjectVersion.txt')
check(UNITY_VERSION in pv, 'Unity surumu ' + UNITY_VERSION, pv.strip().splitlines()[0] if pv.strip() else 'ProjectVersion.txt yok')
try:
    deps = json.loads(read(UNITY / 'Packages/manifest.json')).get('dependencies', {})
    check('com.unity.ugui' in deps, 'Paket: com.unity.ugui')
    for mod in ['audio', 'video', 'particlesystem', 'imageconversion', 'jsonserialize', 'physics', 'androidjni', 'ui']:
        check('com.unity.modules.' + mod in deps, 'Modul: com.unity.modules.' + mod)
    check('com.unity.render-pipelines.universal' not in deps, 'URP yok (Built-in RP)')
except Exception as e:  # noqa
    check(False, 'Packages/manifest.json okunamadi', repr(e))

# ---- 1) C# yapisi: parantez dengesi, ham dize (C# 11), C# 10+ sozdizimi
for f in files:
    stack = []
    bad = None
    for i, ch in enumerate(f.code):
        if ch in '([{':
            stack.append((ch, i))
        elif ch in ')]}':
            want = {')': '(', ']': '[', '}': '{'}[ch]
            if not stack or stack[-1][0] != want:
                bad = (ch, i)
                break
            stack.pop()
    if bad:
        check(False, 'Parantez dengesi: ' + rel(f.path), "beklenmeyen '%s' satir %d" % (bad[0], f.line_of(bad[1])))
    elif stack:
        ch, i = stack[-1]
        check(False, 'Parantez dengesi: ' + rel(f.path), "kapanmamis '%s' satir %d" % (ch, f.line_of(i)))
    else:
        check(True, 'Parantez dengesi: ' + rel(f.path))
    if f.raw_strings:
        check(False, 'C# 11 ham dize yok (LangVersion 9): ' + rel(f.path), 'satir ' + ', '.join(map(str, f.raw_strings)))
    for m in re.finditer(r'^\s*namespace\s+[\w.]+\s*;', f.code, re.M):
        check(False, 'Dosya kapsamli namespace (C# 10) kullanilmaz: ' + rel(f.path), 'satir %d' % f.line_of(m.start()))
    for m in re.finditer(r'^\s*global\s+using\b', f.code, re.M):
        check(False, 'global using (C# 10) kullanilmaz: ' + rel(f.path), 'satir %d' % f.line_of(m.start()))
    for m in re.finditer(r'\binit\s*;|\brecord\s+(?:class\s+|struct\s+)?[A-Z]\w*\s*[({<]', f.code):
        check(False, 'init/record kullanilmaz (Unity IsExternalInit icermez): ' + rel(f.path), 'satir %d' % f.line_of(m.start()))

# ---- 2) tip adlari: ayni namespace icinde ust duzey tip tekrari yok; GameBoot dosya adi
top_types = defaultdict(list)
type_kind = {}
type_spans = defaultdict(list)    # ad -> [(CsFile, govde_baslangic, govde_bitis)]
type_bases = defaultdict(set)
for f in files:
    c = f.code
    ns_stack = []
    depth = 0
    ns_at_depth = {}
    pending_ns = None
    i = 0
    for m in re.finditer(r'\bnamespace\s+([\w.]+)|\b(class|struct|enum|interface)\s+(\w+)([^{;]*)|[{}]', c):
        tok = m.group(0)
        if m.group(1):
            pending_ns = m.group(1)
            continue
        if tok == '{':
            depth += 1
            if pending_ns:
                ns_at_depth[depth] = pending_ns; pending_ns = None
            continue
        if tok == '}':
            ns_at_depth.pop(depth, None)
            depth -= 1
            continue
        kind, name, tail = m.group(2), m.group(3), m.group(4)
        brace = c.find('{', m.end(3))
        semi = c.find(';', m.end(3))
        if brace < 0 or (0 <= semi < brace and kind != 'enum'):
            continue
        end = match_paren(c, brace)
        type_spans[name].append((f, brace, end))
        type_kind[name] = kind
        b = re.match(r'\s*(?:<[^>]*>)?\s*:\s*([\w.<>, ]+)', tail or '')
        if b:
            for base in b.group(1).split(','):
                type_bases[name].add(base.strip().split('<')[0].split('.')[-1])
        ns = '.'.join(ns_at_depth[d] for d in sorted(ns_at_depth))
        is_top = depth == len(ns_at_depth)
        if is_top and not re.search(r'\bpartial\b', c[max(0, m.start() - 60):m.start()]):
            top_types[(ns, name)].append(rel(f.path))
dups = {k: v for k, v in top_types.items() if len(v) > 1}
check(not dups, 'Ayni namespace icinde tekrarlanan ust duzey tip yok', '; '.join('%s.%s: %s' % (k[0], k[1], ', '.join(v)) for k, v in dups.items()))
gb = by_name.get('GameBoot.cs')
check(gb is not None and re.search(r'\bclass\s+GameBoot\s*:\s*MonoBehaviour', gb.code or '') is not None,
      'GameBoot.cs icinde GameBoot : MonoBehaviour (sahnedeki tek bilesen; dosya adi = sinif adi)')
scene = read(PROJ / 'Scenes/Main.unity')
gmeta = read(SCRIPTS / 'Game/Core/GameBoot.cs.meta')
g = re.search(r'guid:\s*([0-9a-f]{32})', gmeta)
check(bool(scene) and g is not None and g.group(1) in scene, 'Main.unity sahnesi GameBoot betik GUID\'ine bagli')
ebs = read(UNITY / 'ProjectSettings/EditorBuildSettings.asset')
smeta = read(PROJ / 'Scenes/Main.unity.meta')
sg = re.search(r'guid:\s*([0-9a-f]{32})', smeta)
check('Assets/_Project/Scenes/Main.unity' in ebs and (sg is None or sg.group(1) in ebs), 'EditorBuildSettings: Main.unity listede (GUID eslesiyor)')

# ---- 3) Yerellestirme
loc = {}
loc_dups = {}
for lang in LANGS:
    p = RES / 'Localization' / (lang + '.json')
    dupk = []

    def hook(pairs, dupk=dupk):
        seen = {}
        for k, v in pairs:
            if k in seen:
                dupk.append(k)
            seen[k] = v
        return seen
    try:
        loc[lang] = json.loads(read(p), object_pairs_hook=hook)
        check(isinstance(loc[lang], dict) and len(loc[lang]) > 0, 'Dil dosyasi okunuyor: %s.json' % lang, '%d anahtar' % len(loc.get(lang) or {}))
    except Exception as e:  # noqa
        loc[lang] = {}
        check(False, 'Dil dosyasi okunuyor: %s.json' % lang, repr(e))
    check(not dupk, 'Tekrarlanan anahtar yok: %s.json' % lang, ', '.join(sorted(set(dupk))[:20]))
    nonstr = [k for k, v in loc[lang].items() if not isinstance(v, str)]
    check(not nonstr, 'Tum degerler metin: %s.json' % lang, ', '.join(nonstr[:20]))
    empty = [k for k, v in loc[lang].items() if isinstance(v, str) and not v.strip()]
    check(not empty, 'Bos metin yok: %s.json' % lang, ', '.join(empty[:20]))

all_keys = set()
for lang in LANGS:
    all_keys |= set(loc[lang])
for lang in LANGS:
    miss = sorted(all_keys - set(loc[lang]))
    check(not miss, 'Tum anahtarlar %s.json icinde' % lang, '%d eksik: %s' % (len(miss), ', '.join(miss[:30])) if miss else '')

PH = re.compile(r'\{(\d+)(?:[,:][^{}]*)?\}')


def placeholders(v):
    return set(int(x) for x in PH.findall(v or ''))


ph_bad = []
for k in sorted(all_keys):
    sets = {lang: placeholders(loc[lang].get(k)) for lang in LANGS if k in loc[lang]}
    if len(set(frozenset(s) for s in sets.values())) > 1:
        ph_bad.append('%s %s' % (k, {l: sorted(s) for l, s in sets.items()}))
check(not ph_bad, 'Yer tutucular ({n}) dort dilde ayni', '; '.join(ph_bad[:20]))
brace_bad = []
for lang in LANGS:
    for k, v in loc[lang].items():
        if isinstance(v, str):
            t = re.sub(r'\{\{|\}\}', '', PH.sub('', v))
            if '{' in t or '}' in t:
                brace_bad.append('%s:%s' % (lang, k))
check(not brace_bad, 'Metinlerde string.Format\'i bozacak tek kume parantezi yok', ', '.join(brace_bad[:20]))

key_prefixes = set(k.split('.')[0] for k in all_keys)
KEY_RE = re.compile(r'^[a-z][A-Za-z0-9_]*(?:\.[A-Za-z0-9_]+)+$')
used_keys = defaultdict(list)       # anahtar -> [dosya:satir]
prefix_used = defaultdict(list)
explicit = [
    (r'\bLoc\.T', 0), (r'\bLoc\.Has', 0), (r'(?<![\w.])L', 0), (r'\bUI\.L', 1), (r'\bUI\.Button', 1), (r'\bUI\.SetKey', 1),
    (r'\bUI\.SetLabel', 1), (r'\.SetKey', 1), (r'\bUIRoot\.I\.Toast', 0), (r'\bUIRoot\.I\.Confirm', 0), (r'\bUIRoot\.I\.Info', 0),
]
fmt_bad = []
for f in files:
    if '/Editor/' in str(f.path).replace('\\', '/'):
        continue
    for pat, idx in explicit:
        for m, op in calls(f, pat):
            args = split_args(f.code, op)
            if len(args) <= idx:
                continue
            v = arg_literal(f, args[idx])
            if v is None:
                pre = arg_concat_prefix(f, args[idx])
                if pre and '.' in pre:
                    prefix_used[pre].append('%s:%d' % (rel(f.path), f.line_of(m.start())))
                continue
            if v == '' or not KEY_RE.match(v):
                continue
            where = '%s:%d' % (rel(f.path), f.line_of(m.start()))
            used_keys[v].append(where)
            if pat == r'\bLoc\.T' and v in loc['tr']:
                need = max([-1] + [max(placeholders(loc[l].get(v)) or {-1}) for l in LANGS]) + 1
                given = len(args) - 1
                if need > given:
                    fmt_bad.append('%s "%s" %d arguman, metin {%d} istiyor' % (where, v, given, need - 1))
    for v, a, b, line in f.literals:
        if KEY_RE.match(v) and v.split('.')[0] in key_prefixes:
            used_keys[v].append('%s:%d' % (rel(f.path), line))
        elif re.match(r'^[a-z][a-z0-9_]*\.$', v) and v[:-1] in key_prefixes and f.code[b:b + 40].lstrip().startswith('+'):
            prefix_used[v].append('%s:%d' % (rel(f.path), line))
# "mail.welcome" gibi taban adlar (kod + ".title" ekler): en az bir "taban." anahtari varsa gecerli
missing_keys = {k: v for k, v in used_keys.items() if k not in all_keys and not any(x.startswith(k + '.') for x in all_keys)}
check(not missing_keys, 'Koddaki her yerellestirme anahtari dil dosyalarinda var (%d anahtar)' % len(used_keys),
      '; '.join('%s (%s)' % (k, ', '.join(sorted(set(v))[:3])) for k, v in sorted(missing_keys.items())))
bad_pre = {p: w for p, w in prefix_used.items() if not any(k.startswith(p) for k in all_keys)}
check(not bad_pre, 'Dinamik anahtar onekleri ("onek." + x) icin anahtar var', '; '.join('%s (%s)' % (p, w[0]) for p, w in bad_pre.items()))
check(not fmt_bad, 'Loc.T("anahtar", ...) arguman sayisi yer tutuculara yetiyor', '; '.join(fmt_bad[:20]))

# ---- 4) Resources yollari
res_files = set()
res_dirs = set()
if RES.is_dir():
    for p in RES.rglob('*'):
        if p.is_file() and not p.name.endswith('.meta'):
            r = p.relative_to(RES).as_posix()
            res_files.add(r.rsplit('.', 1)[0] if '.' in p.name else r)
            res_dirs.add(p.parent.relative_to(RES).as_posix())


def res_exists(path, ui=False):
    path = path.strip('/')
    if path in res_files:
        return True
    return ui and ('UI/' + path) in res_files


def res_prefix_exists(prefix, ui=False):
    cands = [prefix] + (['UI/' + prefix] if ui else [])
    return any(r.startswith(c) for r in res_files for c in cands)


UI_PREFIXES = ('Icons/', 'Brand/', 'Modes/', 'Badges/', 'Rivals/', 'Kit/', 'Maps/', 'Cars/')
missing_res = []
missing_pref = []
optional_pref = []   # UIKitExtra: belgelenmis istege bagli gorsel aileleri (yoksa yedek gorunum)
checked_paths = set()
first_ok_positions = set()
for f in files:
    # UIX.First("a", "b") / First(...): biri varsa yeter
    for m, op in calls(f, r'(?<![\w])(?:UIX\.)?First'):
        args = split_args(f.code, op)
        vals = [arg_literal(f, a) for a in args]
        lits = [v for v in vals if v]
        if lits and any(res_exists(v, True) for v in lits):
            for a in args:
                first_ok_positions.add(a[0] + (len(f.code[a[0]:a[1]]) - len(f.code[a[0]:a[1]].lstrip())))
    # UIX.Icon("ad", "eski") -> Icons/set/ad ya da eski yol
    for m, op in calls(f, r'\bUIX\.Icon'):
        args = split_args(f.code, op)
        v0 = arg_literal(f, args[0]) if args else None
        v1 = arg_literal(f, args[1]) if len(args) > 1 else None
        if v0 is None:
            continue
        where = '%s:%d' % (rel(f.path), f.line_of(m.start()))
        checked_paths.add(where + v0)
        if not (res_exists('Icons/set/' + v0, True) or (v1 and res_exists(v1, True))):
            missing_res.append('%s UIX.Icon("%s"%s)' % (where, v0, ', "%s"' % v1 if v1 else ''))
        if v1:
            for a in args[1:2]:
                first_ok_positions.add(a[0] + (len(f.code[a[0]:a[1]]) - len(f.code[a[0]:a[1]].lstrip())))
    # Resources.Load / UI.Sprite / UI.Sliced / UI.Img / UIX.Badge / UIX.CoverArt: tam sabit yol
    targets = [(r'\bResources\.Load(?:All|Async)?', 0, False), (r'\bUI\.Sprite', 0, True), (r'\bUI\.Sliced', 0, True),
               (r'\bUI\.Img', 7, True), (r'\bUIX\.Badge', 7, True), (r'\bUIX\.CoverArt', 1, True), (r'\bUIX\.Portrait', 1, True),
               (r'\bUIX\.Has', 0, True)]
    for pat, idx, ui in targets:
        for m, op in calls(f, pat):
            args = split_args(f.code, op)
            if len(args) <= idx:
                continue
            where = '%s:%d' % (rel(f.path), f.line_of(m.start()))
            v = arg_literal(f, args[idx])
            lead = args[idx][0] + (len(f.code[args[idx][0]:args[idx][1]]) - len(f.code[args[idx][0]:args[idx][1]].lstrip()))
            if v is not None:
                if lead in first_ok_positions:
                    continue
                checked_paths.add(where + v)
                if pat.startswith(r'\bResources') and v.startswith('UI/'):
                    ok = res_exists(v)
                else:
                    ok = res_exists(v, ui)
                if not ok and not (pat == r'\bUIX\.Has'):
                    missing_res.append('%s %s' % (where, v))
                continue
            pre = arg_concat_prefix(f, args[idx])
            if pre and pre.strip('/') and not res_prefix_exists(pre.strip('/') if not pre.endswith('/') else pre, ui):
                (optional_pref if f.path.name == 'UIKitExtra.cs' else missing_pref).append('%s "%s" + ...' % (where, pre))
    # diger "Icons/..." gibi tam sabitler (dizi elemanlari, degiskenler)
    for v, a, b, line in f.literals:
        if not v.startswith(UI_PREFIXES):
            continue
        where = '%s:%d' % (rel(f.path), line)
        if where + v in checked_paths or a in first_ok_positions:
            continue
        follow = f.code[b:b + 30].lstrip()
        if follow.startswith('+') or v.endswith('/') or v.endswith('_'):
            if not res_prefix_exists(v, True):
                (optional_pref if f.path.name == 'UIKitExtra.cs' else missing_pref).append('%s "%s" + ...' % (where, v))
            continue
        if not res_exists(v, True):
            missing_res.append('%s %s' % (where, v))
check(not missing_res, 'Koddaki sabit Resources yollari mevcut (UI/ ya da Resources/ altinda)', '; '.join(sorted(set(missing_res))))
check(not missing_pref, 'Dinamik Resources yol onekleri icin en az bir dosya var', '; '.join(sorted(set(missing_pref))))
if optional_pref:
    warn('Istege bagli gorsel ailesinden hic dosya yok (UIKitExtra yedek gorunumu kullanir)', '; '.join(sorted(set(optional_pref))))

# gorsel aileleri (istege bagli; eksikse yedek gorunum kullanilir) -> WARN
fam = []
try:
    import ast  # noqa
except Exception:  # noqa
    pass
catalog_ids = re.findall(r'new CarInfo\("(\w+)"', read(SCRIPTS / 'Economy/VehicleCatalog.cs'))
rival_count = len(re.findall(r'new Rival\(', read(SCRIPTS / 'Economy/Career.cs')))
families = {
    'Badges/sinif_': ['B', 'A', 'S'],
    'Badges/lig_': [str(i) for i in range(1, 6)],
    'Badges/vip_': [str(i) for i in range(1, 6)],
    'Badges/gunluk_': [str(i) for i in range(1, 8)],
    'Rivals/rakip_': ['%02d' % (i + 1) for i in range(rival_count)],
    'Cars/k_': catalog_ids,
}
uikx = by_name.get('UIKitExtra.cs')
if uikx:
    m = re.search(r'PartIcons\s*=\s*\{([^}]*)\}', uikx.src)
    if m:
        families['Icons/set/'] = re.findall(r'"(\w+)"', m.group(1))
    m = re.search(r'CrateNames\s*=\s*\{([^}]*)\}', uikx.src)
    if m:
        families['Badges/'] = re.findall(r'"(\w+)"', m.group(1))
for pre, items in families.items():
    miss = [pre + x for x in items if not res_exists(pre + x, True)]
    if miss:
        warn('Istege bagli gorsel ailesi eksik: ' + pre + '*', ', '.join(miss))
    else:
        check(True, 'Gorsel ailesi tam: %s* (%d)' % (pre, len(items)))

# ---- 5) .meta GUID tekilligi
guids = defaultdict(list)
orphans = []
for p in ASSETS.rglob('*.meta'):
    m = re.search(r'^guid:\s*([0-9a-fA-F]{32})', read(p), re.M)
    if m:
        guids[m.group(1).lower()].append(rel(p))
    else:
        check(False, '.meta dosyasinda guid var: ' + rel(p))
    target = Path(str(p)[:-5])
    if not target.exists():
        orphans.append(rel(p))
dupg = {k: v for k, v in guids.items() if len(v) > 1}
check(not dupg, '.meta GUID\'leri tekil (%d dosya)' % sum(len(v) for v in guids.values()),
      '; '.join('%s: %s' % (k, ', '.join(v)) for k, v in dupg.items()))
if orphans:
    warn('Varligi olmayan .meta dosyalari (Unity siler)', ', '.join(orphans[:20]))
no_meta = [rel(p) for p in list(ASSETS.rglob('*.cs')) + list(ASSETS.rglob('*.shader')) if not Path(str(p) + '.meta').exists()]
if no_meta:
    serialized = [x for x in no_meta if x.endswith(('GameBoot.cs', '.shader'))]
    check(not serialized, 'Sahne/malzemeden GUID ile baglanan dosyalarin .meta dosyasi var (GameBoot.cs, shader\'lar)', ', '.join(serialized))
    warn('%d betigin .meta dosyasi yok (Unity ilk acilista uretir; yalniz koddan eklenen bilesenler icin sorun degil)' % len(no_meta),
         ', '.join(Path(x).name for x in no_meta[:12]) + (' ...' if len(no_meta) > 12 else ''))
else:
    check(True, 'Her .cs ve .shader dosyasinin .meta dosyasi var')

# ---- 6) Shader adlari ve ShaderRefs malzemeleri
shader_names = {}
for p in ASSETS.rglob('*.shader'):
    m = re.search(r'^\s*Shader\s+"([^"]+)"', read(p), re.M)
    if m:
        g = re.search(r'guid:\s*([0-9a-f]{32})', read(str(p) + '.meta'))
        shader_names[m.group(1)] = (p, g.group(1) if g else None)
used_shaders = defaultdict(list)
for f in files:
    for pat in (r'\bShader\.Find', r'\bLRMaterials\.Find', r'(?<![\w.])Find'):
        for m, op in calls(f, pat):
            args = split_args(f.code, op)
            v = arg_literal(f, args[0]) if args else None
            if v and '/' in v:
                used_shaders[v].append('%s:%d' % (rel(f.path), f.line_of(m.start())))
ps = by_name.get('ProjectSetup.cs')
listed = re.findall(r'"([^"]+)"', re.search(r'Shaders\s*=\s*\{([^}]*)\}', ps.src).group(1)) if ps and re.search(r'Shaders\s*=\s*\{([^}]*)\}', ps.src) else []
for name in listed:
    used_shaders.setdefault(name, []).append('ProjectSetup.Shaders')
BUILTIN_OK = {'Standard', 'Unlit/Color', 'Unlit/Texture', 'Sprites/Default', 'UI/Default', 'Hidden/Internal-Colored', 'Legacy Shaders/Diffuse'}
for name, where in sorted(used_shaders.items()):
    if name in BUILTIN_OK:
        continue
    ok = check(name in shader_names, 'Shader dosyasi var: ' + name, '' if name in shader_names else 'kullanim: ' + ', '.join(where[:3]))
    mat_name = 'LR_PostFX' if name == 'Hidden/LR/PostFX' else name.replace('LR/', 'LR_')
    mat = RES / 'ShaderRefs' / (mat_name + '.mat')
    if not mat.exists():
        check(False, 'ShaderRefs malzemesi var: ' + name, 'eksik: ' + rel(mat))
        continue
    mg = re.search(r'm_Shader:\s*\{[^}]*guid:\s*([0-9a-f]{32})', read(mat))
    sg = shader_names.get(name, (None, None))[1]
    check(ok and mg is not None and sg is not None and mg.group(1) == sg, 'ShaderRefs/%s.mat dogru shader GUID\'ine bagli' % mat_name,
          'mat %s / shader %s' % (mg.group(1) if mg else '-', sg))
    if listed and name not in listed and not name.startswith('Hidden/'):
        warn('Shader ProjectSetup "Always Included" listesinde degil (ShaderRefs malzemesi build\'e sokar): ' + name)
for name, (p, sg) in shader_names.items():
    txt = read(p)
    stack = 0
    ok = True
    for ch in re.sub(r'//[^\n]*|/\*.*?\*/|"[^"\n]*"', '', txt, flags=re.S):
        if ch == '{':
            stack += 1
        elif ch == '}':
            stack -= 1
            if stack < 0:
                ok = False
                break
    check(ok and stack == 0, 'Shader parantez dengesi: ' + rel(p))
    progs = len(re.findall(r'\bCGPROGRAM\b|\bHLSLPROGRAM\b|\bCGINCLUDE\b|\bHLSLINCLUDE\b', txt))
    ends = len(re.findall(r'\bENDCG\b|\bENDHLSL\b', txt))
    check(progs == ends, 'Shader CGPROGRAM|CGINCLUDE / ENDCG eslesmesi: ' + rel(p), '%d/%d' % (progs, ends))

# ---- 7) GLB arac modelleri (Resources/Cars/*.bytes|*.glb)
REQ_NODES = ['Wheel_FL', 'Wheel_FR', 'Wheel_RL', 'Wheel_RR']
car_models = sorted(list((RES / 'Cars').glob('*.bytes')) + list((RES / 'Cars').glob('*.glb'))) if (RES / 'Cars').is_dir() else []
check(len(car_models) > 0, 'Arac modelleri var (Resources/Cars)', '%d dosya' % len(car_models))
for p in car_models:
    b = p.read_bytes()
    label = 'GLB gecerli: ' + p.name
    if len(b) < 20 or b[:4] != b'glTF':
        check(False, label, 'glTF basligi yok'); continue
    ver, length = struct.unpack('<II', b[4:12])
    if ver != 2 or length != len(b):
        check(False, label, 'surum %d, uzunluk %d / dosya %d' % (ver, length, len(b))); continue
    clen, ctype = struct.unpack('<II', b[12:20])
    if ctype != 0x4E4F534A or 20 + clen > len(b):
        check(False, label, 'ilk parca JSON degil'); continue
    try:
        doc = json.loads(b[20:20 + clen].decode('utf-8'))
    except Exception as e:  # noqa
        check(False, label, 'JSON: %r' % e); continue
    names = [n.get('name', '') for n in doc.get('nodes', [])]
    miss = [r for r in REQ_NODES if r not in names]
    bin_ok = True
    off = 20 + clen
    if off < len(b):
        blen, btype = struct.unpack('<II', b[off:off + 8])
        bin_ok = btype == 0x004E4942 and off + 8 + blen <= len(b)
    bufs_ok = all('uri' not in bf for bf in doc.get('buffers', []))
    check(not miss and bin_ok and bufs_ok, label, ('eksik dugum: ' + ', '.join(miss) if miss else '') +
          ('' if bin_ok else ' BIN parcasi bozuk') + ('' if bufs_ok else ' harici buffer uri'))
for cid in catalog_ids:
    check((RES / 'Cars' / (cid + '.bytes')).exists() or (RES / 'Cars' / (cid + '.glb')).exists(), 'Katalog araci modeli var: ' + cid)

# ---- 8) Metin kurallari: para birimi, "vs AI"
TL_RE = re.compile(r'₺|(?<![A-Za-z_])TL(?=[\s.,;:!?)]|$)')
VS_AI = re.compile(r'\bvs\.?\s*AI\b', re.I)
cur_bad, vs_bad = [], []
for lang in LANGS:
    for k, v in loc[lang].items():
        if isinstance(v, str):
            if TL_RE.search(v):
                cur_bad.append('%s.json:%s' % (lang, k))
            if VS_AI.search(v):
                vs_bad.append('%s.json:%s' % (lang, k))
for f in files:
    for v, a, b, line in f.literals:
        if TL_RE.search(v):
            cur_bad.append('%s:%d' % (rel(f.path), line))
        if VS_AI.search(v):
            vs_bad.append('%s:%d' % (rel(f.path), line))
    if '₺' in f.src:
        cur_bad.append('%s (yorum dahil)' % rel(f.path))
check(not cur_bad, 'Gercek para birimi yok ("₺" / "TL")', ', '.join(sorted(set(cur_bad))[:30]))
check(not vs_bad, '"vs AI" ifadesi yok', ', '.join(sorted(set(vs_bad))[:30]))

# ---- 9) Surum tutarliligi
psa = read(UNITY / 'ProjectSettings/ProjectSettings.asset')
code_ver = []
code_vc = []
for f in files:
    for m in re.finditer(r'\b(?:const\s+string|static\s+readonly\s+string)\s+\w*Version\w*\s*=\s*"(\d+\.\d+(?:\.\d+)*)"', f.src):
        code_ver.append((m.group(1), rel(f.path)))
    for m in re.finditer(r'\b(?:const\s+int|static\s+readonly\s+int)\s+\w*VersionCode\w*\s*=\s*(\d+)', f.src):
        code_vc.append((int(m.group(1)), rel(f.path)))
if psa:
    bv = re.search(r'^\s*bundleVersion:\s*(\S+)', psa, re.M)
    vc = re.search(r'^\s*AndroidBundleVersionCode:\s*(\d+)', psa, re.M)
    for v, where in code_ver:
        check(bv is not None and bv.group(1) == v, 'Kod surumu = ProjectSettings bundleVersion (%s)' % where, '%s / %s' % (v, bv.group(1) if bv else '-'))
    for v, where in code_vc:
        check(vc is not None and int(vc.group(1)) == v, 'Kod VersionCode = AndroidBundleVersionCode (%s)' % where, '%s / %s' % (v, vc.group(1) if vc else '-'))
    if not code_ver and not code_vc:
        check(bv is not None, 'ProjectSettings bundleVersion tanimli', bv.group(1) if bv else '')
else:
    vals = set(v for v, _ in code_ver)
    check(len(vals) <= 1, 'Koddaki surum sabitleri birbiriyle tutarli', ', '.join('%s=%s' % (w, v) for v, w in code_ver))
    warn('ProjectSettings/ProjectSettings.asset depoda yok: surum build sirasinda (game-ci -buildVersion / -androidVersionCode) verilir')
bs = by_name.get('BuildScript.cs')
check(bs is not None and 'bundleVersionCode' in bs.src and 'buildVersion' in bs.src, 'BuildScript surum ve versionCode\'u komut satirindan alir')

# ---- 10) Gizli bilgi yok
secret_files = []
SECRET_NAMES = re.compile(r'(\.keystore|\.jks|\.p12|\.pem|\.pepk|\.env|google-services\.json|GoogleService-Info\.plist|service[-_]account.*\.json)$', re.I)
for root, dirs, fnames in os.walk(REPO):
    dirs[:] = [d for d in dirs if d not in ('.git', 'Library', 'Temp', 'Logs', 'obj', 'bin', 'node_modules', '__pycache__')]
    for fn in fnames:
        if SECRET_NAMES.search(fn):
            secret_files.append(os.path.relpath(os.path.join(root, fn), REPO))
check(not secret_files, 'Depoda anahtar/gizli dosya yok (keystore, jks, .env, p12...)', ', '.join(secret_files))
gi = read(REPO / '.gitignore') + read(UNITY / '.gitignore')
check('*.keystore' in gi and '*.jks' in gi, '.gitignore keystore/jks dosyalarini disarida birakir')
hard = []
for f in files:
    for m in re.finditer(r'\b(keystorePass|keyaliasPass|storePassword|keyPassword|password)\s*=\s*"([^"]+)"', f.src, re.I):
        hard.append('%s:%d' % (rel(f.path), f.line_of(m.start())))
check(not hard, 'Kodda sabit sifre yok', ', '.join(hard))
wf_dir = REPO / '.github' / 'workflows'
wf_bad = []
for p in wf_dir.glob('*.y*ml') if wf_dir.is_dir() else []:
    t = read(p)
    for m in re.finditer(r'^\s*(\w*(?:pass|password|license|serial|base64|secret|token)\w*):[ \t]*([^\s$#|>][^\n]*)', t, re.I | re.M):
        val = m.group(2).strip()
        if not val.startswith('${{') and val not in ("''", '""'):
            wf_bad.append('%s: %s' % (p.name, m.group(0)[:40]))
check(not wf_bad, 'Is akislarinda gizli degerler yalnizca ${{ secrets.* }} ile', '; '.join(wf_bad))

# ---- 11) Acilis videosu
mp4 = ASSETS / 'StreamingAssets' / 'lr_intro.mp4'
mb = mp4.read_bytes()[:12] if mp4.exists() else b''
check(mp4.exists() and mp4.stat().st_size > 10000 and mb[4:8] == b'ftyp', 'StreamingAssets/lr_intro.mp4 var (MP4)',
      '%d bayt' % (mp4.stat().st_size if mp4.exists() else 0))
sb = by_name.get('ScreensBoot.cs')
check(sb is not None and 'lr_intro.mp4' in sb.src, 'Acilis ekrani lr_intro.mp4 dosyasini oynatir')

# ---- 12) Dosyalar arasi sembol denetimi (regex duzeyi)
STUB_NAMES = set()
for p in (REPO / 'ci' / 'UnityStubs').rglob('*.cs'):
    STUB_NAMES |= set(re.findall(r'\b([A-Za-z_]\w*)\b', re.sub(r'//[^\n]*', '', read(p))))


def body_members(name):
    """Tipin govdesinde (tum kismi tanimlar) dogrudan tanimlanan uye adlari."""
    out = set()
    for f, a, b in type_spans.get(name, []):
        if b < 0:
            continue
        body = f.code[a + 1:b]
        if type_kind.get(name) == 'enum':
            for part in body.split(','):
                mm = re.match(r'\s*(\w+)', part)
                if mm:
                    out.add(mm.group(1))
            continue
        depth = 0
        flat = []
        for ch in body:
            if ch == '{':
                depth += 1
                flat.append('{' if depth == 1 else ' ')
                continue
            if ch == '}':
                depth -= 1
                flat.append('}' if depth == 0 else ' ')
                continue
            flat.append(ch if depth == 0 else (' ' if ch != '\n' else '\n'))
        flat = ''.join(flat)
        # yontemler, ozellikler, alanlar, olaylar, sabitler, ic tipler, alan listeleri
        for mm in re.finditer(r'\b(\w+)\s*(?:<[^<>()]*>)?\s*\(', flat):
            out.add(mm.group(1))
        for mm in re.finditer(r'\b(?:class|struct|enum|interface|delegate\s+[\w<>\[\],. ]+?)\s+(\w+)', flat):
            out.add(mm.group(1))
        for stmt in re.split(r'[;{}]', flat):
            st = re.sub(r'=>.*', '', stmt, flags=re.S)
            st = re.sub(r'\[[^\]]*\]', ' ', st)
            st = re.sub(r'=[^,]*', '', st)
            st = re.sub(r'\([^)]*\)', ' ', st)
            st = st.strip()
            if not st:
                continue
            for part in st.split(','):
                toks = re.findall(r'[A-Za-z_]\w*', part)
                if toks:
                    out.add(toks[-1])
    return out


member_cache = {}


def members(name, seen=None):
    if name in member_cache:
        return member_cache[name]
    seen = seen or set()
    seen.add(name)
    out = set(body_members(name))
    for base in type_bases.get(name, ()):
        if base in type_spans and base not in seen:
            out |= members(base, seen)
        elif base not in type_spans:
            out.add('*unity*')
    member_cache[name] = out
    return out


focus = ['UI', 'UIX', 'Loc', 'Pal', 'GameSettings', 'SaveSystem', 'Sfx', 'AudioSynth', 'Prog', 'UIRoot', 'RaceController',
         'WorldManager', 'Stage', 'GameFlow', 'Legal', 'LRMaterials', 'CarBranding', 'Haptics', 'CrashLog', 'EngineTypes',
         'SampleLib', 'EngineSampleBank', 'VehicleCatalog', 'Career', 'Rewards', 'UpgradeMath', 'Ledger', 'CarTuning', 'Tracks']
project_types = {n for n in type_spans if len({type_kind.get(n)} - {None}) == 1}
sym_bad = []
checked_refs = 0
for f in files:
    code = f.code
    for m in re.finditer(r'(?<![\w.])([A-Z]\w*)\.(I\.)?([A-Za-z_]\w*)(?:\.([A-Za-z_]\w*))?', code):
        tname, inst, mem, sub = m.group(1), m.group(2), m.group(3), m.group(4)
        if tname not in project_types:
            continue
        # ayni adli yerel degisken/alan/parametre ile golgelenmisse atla
        if re.search(r'\b%s\s+%s\b' % (r'[\w<>\[\],.]+', re.escape(tname)), code[:m.start()]) and tname not in focus:
            continue
        mem_set = members(tname)
        if inst:
            if 'I' not in mem_set:
                continue
            tgt = tname
        else:
            tgt = tname
        checked_refs += 1
        if mem not in mem_set and '*unity*' not in mem_set:
            sym_bad.append('%s:%d %s.%s%s' % (rel(f.path), f.line_of(m.start()), tname, 'I.' if inst else '', mem))
            continue
        if mem not in mem_set and mem not in STUB_NAMES:
            sym_bad.append('%s:%d %s.%s%s' % (rel(f.path), f.line_of(m.start()), tname, 'I.' if inst else '', mem))
            continue
        # ic tip: UI.Btn.Dark, Legal.Kind.Heading
        if not inst and sub and mem in type_spans and type_kind.get(mem) == 'enum':
            if sub not in members(mem):
                sym_bad.append('%s:%d %s.%s.%s' % (rel(f.path), f.line_of(m.start()), tname, mem, sub))
check(not sym_bad, 'Proje tiplerine yapilan Tip.Uye / Tip.I.Uye referanslari tanimli (%d referans)' % checked_refs, '; '.join(sym_bad[:60]))
# odak tiplerin varligi
for t in ['UI', 'UIX', 'Loc', 'Pal', 'GameSettings', 'SaveSystem', 'Sfx', 'AudioSynth']:
    check(t in type_spans, 'Tip tanimli: ' + t)

# ---- harita modelleri: ortak dokular ve kodun istedigi dosyalar
import struct as _st
_eksik, _bozuk = [], []
for _f in sorted((RES / 'World').glob('*.bytes')):
    _d = _f.read_bytes()
    try:
        _j = json.loads(_d[20:20 + _st.unpack('<I', _d[12:16])[0]])
        _eksik += [_f.name + ': ' + i['uri'] for i in _j.get('images', []) if 'uri' in i and not (RES / (i['uri'] + '.bytes')).is_file()]
    except Exception as e:  # noqa
        _bozuk.append('%s: %r' % (_f.name, e))
check(not _bozuk, 'Harita modelleri okunuyor', '; '.join(_bozuk))
check(not _eksik, 'Haritalarin ortak dokulari yerinde', '; '.join(_eksik))
_wm = read(SCRIPTS / 'Game/World/WorldManager.cs')
_ad = re.findall(r'LoadDetail\("(\w+)"', _wm) + [x for t in re.findall(r'LoadRow\("(\w+)", "(\w+)"', _wm) for x in t]
check(len(_ad) > 5 and all((RES / 'World' / (n + '.bytes')).is_file() for n in _ad), 'Harita ek modelleri yerinde (%d)' % len(_ad), ', '.join(_ad))

# ----------------------------------------------------------------------------------------------------------------------
quiet = '--quiet' in sys.argv
counts = Counter(r[0] for r in results)
print('Istanbul Sokak Yarislari - statik dogrulama (Unity: %s)' % os.path.relpath(UNITY, REPO) if UNITY != REPO else
      'Istanbul Sokak Yarislari - statik dogrulama (Unity: depo koku)')
for status, label, detail in results:
    if quiet and status == 'PASS':
        continue
    print('%-4s  %s%s' % (status, label, ('  ->  ' + detail) if detail and status != 'PASS' else ''))
print('\n%d kontrol: %d PASS, %d FAIL, %d WARN' % (len(results), counts['PASS'], counts['FAIL'], counts['WARN']))
sys.exit(1 if counts['FAIL'] else 0)
