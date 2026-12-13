#!/usr/bin/env python3
"""İstanbul Sokak Yarışları pages for the developer site (LenstedReal/LenstedReal.github.io -> istanbulsokakyarislari/).

Same layout as the other games on the site (derbyarena/): one folder per app with index.html, privacy-policy.html,
terms.html, licenses.html; a nav row, a Türkçe · English switch and numbered section cards. The code repo is private;
these pages are the only public copy.

The legal texts live in ONE place, Assets/_Project/Scripts/Game/Core/Legal.cs (the C# @"..." strings PrivacyTr/En,
TermsTr/En, LicensesTr/En), and the game shows the same strings on its scrollable legal page (Settings › About).
Change them there, then run this. Markup: text before the first "## " is the introduction, "## " a numbered section
(card), "### " a sub-heading, "- " a bullet, a blank line ends a paragraph, "@license OFL" stands for the Montserrat
licence's full text (Resources/Fonts/OFL.txt), {VERSION} and {DATE} are filled in. URLs and e-mail addresses are linked.

Run: python3 scripts/sitepages_isy.py            (writes site/istanbulsokakyarislari/, StoreListing/PRIVACY_POLICY.md
                                                  and the store art in StoreListing/)
     python3 scripts/sitepages_isy.py /tmp/out   (writes only the pages to another folder, e.g. to compare)
The store art needs Pillow (pip install pillow).
"""
import html, os, re, shutil, sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
OUT = os.path.join(ROOT, 'site', 'istanbulsokakyarislari')
BASE = 'https://lenstedreal.github.io/istanbulsokakyarislari/'
UG = os.path.join(ROOT, 'unity-game') if os.path.isdir(os.path.join(ROOT, 'unity-game')) else ROOT   # Unity projesi
PROJ = os.path.join(UG, 'Assets', '_Project')
LEGAL_CS = os.path.join(PROJ, 'Scripts', 'Game', 'Core', 'Legal.cs')
OFL = os.path.join(PROJ, 'Resources', 'Fonts', 'OFL.txt')
STORE = os.path.join(UG, 'StoreListing')
STORE_PRIVACY = os.path.join(STORE, 'PRIVACY_POLICY.md')
NAME = 'İstanbul Sokak Yarışları'


def game_version():
    """The version the game shows ({VERSION} = Application.version): PlayerSettings.bundleVersion when the project has a
    ProjectSettings.asset, otherwise the fallback Editor/BuildScript.cs uses when the build gets no -buildVersion."""
    ps = os.path.join(UG, 'ProjectSettings', 'ProjectSettings.asset')
    if os.path.exists(ps):
        m = re.search(r'^\s*bundleVersion:\s*([0-9][0-9.]*)\s*$', open(ps, encoding='utf-8').read(), re.M)
        if m: return m.group(1)
    src = open(os.path.join(PROJ, 'Editor', 'BuildScript.cs'), encoding='utf-8').read()
    m = re.search(r'version\s*=\s*"([0-9][0-9.]*)"', src)
    if not m: sys.exit('version not found (ProjectSettings.asset / BuildScript.cs)')
    return m.group(1)


def legal_strings():
    src = open(LEGAL_CS, encoding='utf-8').read()
    out = {m.group(1): m.group(2).replace('""', '"')
           for m in re.finditer(r'const string (\w+) = @"((?:[^"]|"")*)";', src)}
    for k in ('PrivacyTr', 'PrivacyEn', 'TermsTr', 'TermsEn', 'LicensesTr', 'LicensesEn'):
        if k not in out: sys.exit('Legal.cs: %s not found' % k)
    m = re.search(r'Updated = "(\d{4})-(\d{2})-(\d{2})"', src)
    if not m: sys.exit('Legal.cs: Updated not found')
    contact = re.search(r'Contact = "([^"]+)"', src).group(1)
    return out, tuple(int(x) for x in m.groups()), contact


VERSION = game_version()
TEXTS, (_Y, _M, _D), CONTACT = legal_strings()
TR_MONTHS = ['Ocak', 'Şubat', 'Mart', 'Nisan', 'Mayıs', 'Haziran', 'Temmuz', 'Ağustos', 'Eylül', 'Ekim', 'Kasım', 'Aralık']
EN_MONTHS = ['January', 'February', 'March', 'April', 'May', 'June', 'July', 'August', 'September', 'October',
             'November', 'December']
DATE_TR = '%d %s %d' % (_D, TR_MONTHS[_M - 1], _Y)
DATE_EN = '%d %s %d' % (_D, EN_MONTHS[_M - 1], _Y)
UPDATED_TR = DATE_TR + ' · oyun sürümü ' + VERSION
UPDATED_EN = DATE_EN + ' · game version ' + VERSION

# brand: carbon #0B0B0F, crimson #E3263A, gold #F2B33D (UIX.Carbon / Crimson / Gold in the game)
LEGAL_CSS = "section.card h3{font-size:.95rem;margin:.9em 0 .2em}section.card p.lic{font-size:.8rem;line-height:1.6;color:var(--mut)}"
CSS = """:root{--bg:#0B0B0F;--card:#15151C;--line:#2A2A34;--fg:#F5F5F7;--mut:#A9ADB8;--acc:#E3263A;--gold:#F2B33D;--link:#F2B33D}
*{box-sizing:border-box}html{-webkit-text-size-adjust:100%}
body{margin:0;background:var(--bg);color:var(--fg);font:16px/1.75 system-ui,-apple-system,"Segoe UI",Roboto,sans-serif}
main{max-width:780px;margin:0 auto;padding:28px 16px 64px}
a{color:var(--link);text-underline-offset:3px}
.brand{color:var(--acc);font-weight:800;font-style:italic;font-size:.92rem;letter-spacing:.04em;text-transform:uppercase;text-decoration:none}
nav.top{display:flex;flex-wrap:wrap;gap:6px 18px;margin:10px 0 0;padding-bottom:16px;border-bottom:2px solid var(--acc);font-size:.92rem}
.lang{margin:18px 0 6px;font-size:.88rem;color:var(--mut)}
h1{font-size:1.65rem;line-height:1.25;margin:22px 0 4px;font-style:italic;font-weight:800}
.upd{color:var(--mut);font-size:.85rem;margin:0 0 18px}
section.card{background:var(--card);border:1px solid var(--line);border-left:3px solid var(--acc);border-radius:10px;padding:16px 18px;margin:14px 0}
section.card h2{font-size:1.02rem;margin:0 0 8px;color:var(--gold)}
section.card p{margin:.5em 0}section.card ul{margin:.4em 0;padding-left:1.2em}
.split{height:1px;background:var(--line);margin:40px 0 8px}
ul.links li{margin:.35em 0}
img.icon{display:block;width:160px;height:160px;border-radius:28px;margin:24px 0 0;box-shadow:0 8px 28px rgba(0,0,0,.55),0 0 0 1px rgba(227,38,58,.35)}
footer{margin-top:36px;color:var(--mut);font-size:.85rem}
"""

PAGES = [('index.html', NAME, NAME),
         ('privacy-policy.html', 'Gizlilik Politikası', 'Privacy Policy'),
         ('terms.html', 'Kullanım Koşulları', 'Terms of Use'),
         ('licenses.html', 'Lisanslar', 'Licenses')]
DOCS = {'privacy': ('PrivacyTr', 'PrivacyEn', 'Gizlilik Politikası', 'Privacy Policy'),
        'terms': ('TermsTr', 'TermsEn', 'Kullanım Koşulları', 'Terms of Use'),
        'licenses': ('LicensesTr', 'LicensesEn', 'Lisanslar ve Üçüncü Taraf Bildirimleri', 'Licences and Third-Party Notices')}
LICENCE_URL = 'https://openfontlicense.org'
LICENCE_NOTE = {'tr': 'Lisansın resmî metni (aşağıda tam olarak yer alır): ',
                'en': 'Official licence text (reproduced in full below): '}


def head(title, extra=''):
    return ('<!doctype html><html lang="tr"><head><meta charset="utf-8">'
            '<meta name="viewport" content="width=device-width,initial-scale=1">'
            '<meta name="robots" content="index,follow"><meta name="theme-color" content="#0B0B0F">'
            '<title>%s</title><style>%s</style></head><body><main>' % (html.escape(title), CSS + extra))


def nav():
    links = ''.join('<a href="%s">%s</a>' % (f, tr) for f, tr, en in PAGES[1:])
    return '<a class="brand" href="index.html">%s</a><nav class="top">%s</nav>' % (NAME, links)


def footer():
    return ('<footer>Lenstedreal · <a href="mailto:%s">%s</a> · <a href="../">lenstedreal.github.io</a></footer>'
            '</main></body></html>\n' % (CONTACT, CONTACT))


def doc(tr_title, en_title, tr_intro, en_intro, tr_cards, en_cards):
    def block(lang, title, upd, intro, cards):
        out = ['<h1 id="%s">%s</h1><p class="upd">%s</p>%s' % (lang, title, upd, intro)]
        for i, (h, body) in enumerate(cards, 1):
            out.append('<section class="card"><h2>%d. %s</h2>%s</section>' % (i, h, body))
        return ''.join(out)
    return ('<p class="lang"><a href="#tr">Türkçe</a> · <a href="#en">English</a></p>'
            + block('tr', tr_title, 'Son güncelleme: ' + UPDATED_TR, tr_intro, tr_cards)
            + '<div class="split"></div>'
            + block('en', en_title, 'Last updated: ' + UPDATED_EN, en_intro, en_cards))


def source(key, lang):
    return TEXTS[key].replace('{VERSION}', VERSION).replace('{DATE}', DATE_TR if lang == 'tr' else DATE_EN)


def parse(text):
    """The markup as (intro blocks, [(heading, blocks)]); a block is ('p' | 'li' | 'h3' | 'lic', text)."""
    intro, cards, para = [], [], []
    cur = [None]
    def target():
        return cur[0][1] if cur[0] else intro
    def flush():
        if para:
            target().append(('p', ' '.join(para)))
            del para[:]
    for raw in text.replace('\r\n', '\n').split('\n'):
        line = raw.strip()
        if not line:
            flush(); continue
        if line.startswith('## '):
            flush(); cur[0] = (line[3:].strip(), []); cards.append(cur[0]); continue
        if line.startswith('### '):
            flush(); target().append(('h3', line[4:].strip())); continue
        if line.startswith('- '):
            flush(); target().append(('li', line[2:].strip())); continue
        if line.startswith('@license '):
            flush(); target().append(('lic', line[9:].strip())); continue
        para.append(line)
    flush()
    return intro, cards


LINK = re.compile(r'https?://[^\s]+|[A-Za-z0-9._%+-]+@[A-Za-z0-9-]+(?:\.[A-Za-z0-9-]+)*\.[A-Za-z]{2,}')


def inline(text):
    """Escaped text with every URL and e-mail address linked (trailing punctuation stays outside the link)."""
    out, pos = [], 0
    for m in LINK.finditer(text):
        tok, tail = m.group(0), ''
        while tok and tok[-1] in '.,;:)':
            tail, tok = tok[-1] + tail, tok[:-1]
        href = tok if tok.startswith('http') else 'mailto:' + tok
        out.append(html.escape(text[pos:m.start()], quote=False))
        out.append('<a href="%s">%s</a>%s' % (html.escape(href), html.escape(tok, quote=False), html.escape(tail, quote=False)))
        pos = m.end()
    out.append(html.escape(text[pos:], quote=False))
    return ''.join(out)


def licence_paragraphs():
    """Montserrat's OFL.txt re-flowed per paragraph exactly like Core/Legal.cs does it (hard-wrapped lines joined,
    "-----" rules dropped)."""
    with open(OFL, encoding='utf-8') as f:
        text = f.read()
    out, para = [], []
    for raw in text.replace('\r\n', '\n').split('\n'):
        line = raw.strip()
        if not line:
            if para: out.append(' '.join(para)); para = []
            continue
        if len(line) >= 5 and set(line) <= set('-='):
            continue
        para.append(line)
    if para: out.append(' '.join(para))
    return out


def blocks_html(blocks, lang):
    out, items = [], []
    def close():
        if items:
            out.append('<ul>%s</ul>' % ''.join('<li>%s</li>' % x for x in items))
            del items[:]
    for kind, text in blocks:
        if kind == 'li':
            items.append(inline(text)); continue
        close()
        if kind == 'p':
            out.append('<p>%s</p>' % inline(text))
        elif kind == 'h3':
            out.append('<h3>%s</h3>' % inline(text))
        elif kind == 'lic':
            out.append('<p>%s</p>' % inline(LICENCE_NOTE[lang] + LICENCE_URL))
            out.extend('<p class="lic">%s</p>' % inline(x) for x in licence_paragraphs())
    close()
    return ''.join(out)


def legal_page(name):
    ktr, ken, tr_title, en_title = DOCS[name]
    tr_intro, tr_cards = parse(source(ktr, 'tr'))
    en_intro, en_cards = parse(source(ken, 'en'))
    return doc(tr_title, en_title, blocks_html(tr_intro, 'tr'), blocks_html(en_intro, 'en'),
               [(inline(h), blocks_html(b, 'tr')) for h, b in tr_cards],
               [(inline(h), blocks_html(b, 'en')) for h, b in en_cards])


def blocks_md(blocks, lang):
    out = []
    for kind, text in blocks:
        if kind == 'p': out.append(text + '\n')
        elif kind == 'li': out.append('- ' + text)
        elif kind == 'h3': out.append('\n### ' + text + '\n')
        elif kind == 'lic': out.append(LICENCE_NOTE[lang] + LICENCE_URL + '\n')
    return '\n'.join(out).replace('\n\n- ', '\n- ').strip() + '\n'


def store_privacy():
    """StoreListing/PRIVACY_POLICY.md: the privacy page as Markdown (Play Console takes the web address)."""
    parts = ['# İSTANBUL SOKAK YARIŞLARI — Gizlilik Politikası / Privacy Policy\n',
             'Son güncelleme / Last updated: %s · Oyun sürümü / game version %s · Web: %sprivacy-policy.html\n' % (DATE_TR, VERSION, BASE),
             'Bu dosya, oyunun ve web sayfasının kullandığı metinlerden (Assets/_Project/Scripts/Game/Core/Legal.cs) '
             'scripts/sitepages_isy.py ile üretilir; elle değiştirilmez. / Generated by scripts/sitepages_isy.py from the texts '
             'the game and the web page use.\n']
    for lang, key, title in (('tr', 'PrivacyTr', 'Gizlilik Politikası'), ('en', 'PrivacyEn', 'Privacy Policy')):
        intro, cards = parse(source(key, lang))
        parts.append('## %s\n' % title)
        parts.append(blocks_md(intro, lang))
        for i, (h, b) in enumerate(cards, 1):
            parts.append('### %d. %s\n' % (i, h))
            parts.append(blocks_md(b, lang))
    os.makedirs(STORE, exist_ok=True)
    with open(STORE_PRIVACY, 'w', encoding='utf-8', newline='\n') as f:
        f.write('\n'.join(parts))


# ---------------------------------------------------------------------------------------------------------------------
# store art: play_icon_512.png (app icon resized) and feature_graphic_1024x500.png (loading picture + game logo)
ICON_SRC = os.path.join(PROJ, 'Art', 'Icon', 'app_icon.png')
BG_SRC = os.path.join(PROJ, 'Resources', 'UI', 'Brand', 'loading_bg.png')
LOGO_SRC = os.path.join(PROJ, 'Resources', 'UI', 'Brand', 'game_logo.png')


def store_art():
    from PIL import Image, ImageDraw, ImageFilter
    os.makedirs(STORE, exist_ok=True)
    icon = Image.open(ICON_SRC).convert('RGB').resize((512, 512), Image.LANCZOS)
    icon.save(os.path.join(STORE, 'play_icon_512.png'), optimize=True)

    W, H = 1024, 500
    bg = Image.open(BG_SRC).convert('RGB')
    s = max(W / bg.width, H / bg.height)
    bg = bg.resize((round(bg.width * s), round(bg.height * s)), Image.LANCZOS)
    x0, y0 = (bg.width - W) // 2, (bg.height - H) // 2
    bg = bg.crop((x0, y0, x0 + W, y0 + H)).convert('RGBA')
    # darken toward the centre so the logo reads cleanly (radial vignette + soft carbon band)
    shade = Image.new('L', (W, H), 0)
    d = ImageDraw.Draw(shade)
    d.ellipse((W * 0.12, H * 0.02, W * 0.88, H * 0.98), fill=150)
    shade = shade.filter(ImageFilter.GaussianBlur(70))
    carbon = Image.new('RGBA', (W, H), (11, 11, 15, 255))
    bg = Image.composite(carbon, bg, shade)
    edge = Image.new('L', (W, H), 0)
    ImageDraw.Draw(edge).rectangle((0, 0, W, H), fill=60)
    bg = Image.composite(carbon, bg, edge)

    logo = Image.open(LOGO_SRC).convert('RGBA')
    bbox = logo.getbbox()
    if bbox: logo = logo.crop(bbox)
    lw = int(W * 0.66)
    lh = round(logo.height * lw / logo.width)
    if lh > H * 0.78:
        lh = int(H * 0.78); lw = round(logo.width * lh / logo.height)
    logo = logo.resize((lw, lh), Image.LANCZOS)
    glow = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    a = logo.split()[3].point(lambda v: v * 0.55)
    glowl = Image.new('RGBA', logo.size, (227, 38, 58, 0)); glowl.putalpha(a)
    lx, ly = (W - lw) // 2, (H - lh) // 2
    glow.paste(glowl, (lx, ly), glowl)
    glow = glow.filter(ImageFilter.GaussianBlur(18))
    out = Image.alpha_composite(bg, glow)
    out.alpha_composite(logo, (lx, ly))
    out.convert('RGB').save(os.path.join(STORE, 'feature_graphic_1024x500.png'), optimize=True)


INDEX_BODY = ('<img class="icon" src="store/play-icon-512.png" alt="%s" width="160" height="160"><h1>%s</h1>'
              '<p>İstanbul\'un gece sokaklarında drag yarışı: 15 özgün araç, Boğaz, Taksim, Beyoğlu ve Kadıköy, 15 rakipli kariyer, '
              'ruhsatına kadar giden 1v1 bahisler ve 4 oyunculu yarışlar. Tamamen çevrimdışı; reklam ve satın alma yok. · '
              'Drag racing through Istanbul\'s night streets: 15 original cars, the Bosphorus, Taksim, Beyoğlu and Kadıköy, '
              'a career against 15 rivals, 1v1 bets up to pink slips and 4-player races. Fully offline; no ads, no purchases.</p>'
              % (NAME, NAME))


def write(name, body):
    title = dict((f, (tr, en)) for f, tr, en in PAGES)[name]
    page = ((head('%s / %s – %s' % (title[0], title[1], NAME), LEGAL_CSS) if name != 'index.html' else head(NAME))
            + nav() + body + footer())
    with open(os.path.join(OUT, name), 'w', encoding='utf-8', newline='\n') as f:
        f.write(page)


def main():
    global OUT
    to_repo = len(sys.argv) == 1
    if not to_repo: OUT = os.path.abspath(sys.argv[1])
    os.makedirs(OUT, exist_ok=True)
    if to_repo:
        store_art()
        store_privacy()
    links = ''.join('<li><a href="%s">%s / %s</a></li>' % (f, tr, en) for f, tr, en in PAGES[1:])
    write('index.html', INDEX_BODY + '<ul class="links">%s</ul>' % links)
    write('privacy-policy.html', legal_page('privacy'))
    write('terms.html', legal_page('terms'))
    write('licenses.html', legal_page('licenses'))
    icon = os.path.join(STORE, 'play_icon_512.png')
    if os.path.exists(icon):
        os.makedirs(os.path.join(OUT, 'store'), exist_ok=True)
        shutil.copyfile(icon, os.path.join(OUT, 'store', 'play-icon-512.png'))
    print('ok', VERSION, OUT, sorted(os.listdir(OUT)))


if __name__ == '__main__':
    main()
