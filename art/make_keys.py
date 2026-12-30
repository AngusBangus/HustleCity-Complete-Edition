"""The key maps: one list, three pictures and docs/KEYS.md. Change the list here, never the pictures or KEYS.md.

    python art/make_keys.py              writes docs/KEYS.md
    python art/make_keys.py --check      says whether docs/KEYS.md is what this list makes
    python art/make_keys.py --html OUT FONTS   the three pages, to be photographed by a browser without a window:
        msedge --headless=new --window-size=W,H --screenshot=art/<name>.png OUT/<name>.html   (sizes: PAGES)
    FONTS: a folder with b500, b600 (Barlow), c700, c800 (Barlow Condensed) .woff2, from @fontsource, SIL OFL.

Where each line comes from: game/truekeys.ini and scripts/lib/hc_config.luau of the pack, and each mod's own settings."""
import base64, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
KEYS_MD = os.path.join(HERE, '..', 'docs', 'KEYS.md')
RED, BLUE, GREEN, GOLD, GREY = '#d2433f', '#3b7be0', '#2f9e58', '#c98a1b', '#596073'

# group, caps, words, keys lit on the board (None: the caps themselves), joined with + or not
ALL_COL = {'hc': (RED, 'HustleCity'), 'menu': (BLUE, 'Mod menus'), 'move': (GREEN, 'Moves and emotes'), 'car': (GOLD, 'Car and radio'), 'game': (GREY, 'The game')}
ALL = [
 ('hc', 'Mouse 5', 'Hold: the wheel', 'M5', 0), ('hc', 'Num 0', 'TRAP app', 'n0', 0), ('hc', 'Num 1', 'The pack', 'n1', 0), ('hc', 'Num 3', 'Your files', 'n3', 0),
 ('hc', 'Num 8|2|4|6|5', 'Move and pick in lists', 'n8|n2|n4|n6|n5', 0), ('hc', 'U', 'Bandage', 'U', 0), ('hc', 'Ctrl|O', 'Dealing on and off', 'Ctrl|O', 1),
 ('hc', 'Y', 'Yes to a text', 'Y', 0), ('hc', 'I', 'Ignore a text, cancel a hand-over', 'I', 0), ('hc', 'Num .', 'Book a text for later', 'n.', 0),
 ('hc', 'E', 'Hold: hand over, or talk', 'E', 0), ('hc', 'Right click|E', 'Question a gang man', 'MR|E', 1), ('hc', 'Mouse 4', 'On foot: auto, burst, semi', 'M4', 0),
 ('hc', 'K', 'Load an import, at the trunk', 'K', 0), ('hc', 'Up|Down', 'Hold: car windows', '↑|↓', 0), ('hc', 'Num *|Pause', 'Mark a bug', 'n*|Pause', 0),
 ('menu', 'F2', 'Outfit Bag', 'F2', 0), ('menu', 'B', 'Outfit Bag, at an open trunk', 'B', 0), ('menu', 'F3', 'Total Pain', 'F3', 0), ('menu', 'F4', 'Kerosene', 'F4', 0),
 ('menu', 'F5', 'Character editor (Modmee)', 'F5', 0), ('menu', 'F8', 'Subwoofer', 'F8', 0), ('menu', 'Home', 'VISE', 'Home', 0), ('menu', 'T', 'Homestead, on foot', 'T', 0),
 ('menu', 'J|K', 'Hotel fast travel, at a hotel', 'J|K', 0), ('menu', 'Ctrl|F', 'Hotel mod settings', 'Ctrl|F', 1), ('menu', 'Ctrl|Shift|L', 'Garage Lens on and off', 'Ctrl|Shift|L', 1),
 ('menu', 'F9', 'VODKA: frames per second', 'F9', 0), ('menu', 'F10', 'VODKA: settings', 'F10', 0), ('menu', 'F11', 'VODKA: hide a warning. Stops Gore VI', 'F11', 0),
 ('move', '`', 'Hold: emote wheel', '`', 0), ('move', 'Y', 'People dance along', 'Y', 0), ('move', 'Right click|X', 'Roll (Total Pain)', 'MR|X', 1), ('move', 'Shift|Space', 'Space twice: dive (Total Pain)', 'Shift|Space', 1),
 ('move', 'Ctrl', 'While running: slide', 'Ctrl', 0), ('move', 'C', 'Other shoulder (Total Pain)', 'C', 0), ('move', 'Left', 'Hold: night vision goggles', '←', 0), ('move', 'F6', 'Sit', 'F6', 0), ('move', 'F', 'Bag on the back seat, at the door', 'F', 0),
 ('car', 'Mouse 4', 'In a car: flash to pass', 'M4', 0), ('car', 'Q', 'Hold: radio menu', 'Q', 0), ('car', ',|.', 'Last and next station', ',|.', 0), ('car', '\\', 'Hold: cinematic view', '\\', 0),
 ('car', 'Alt', 'Tap, then mouse: how hard W presses', 'Alt', 0), ('car', 'Num 8|5|4|6', 'Fly. 8 and 5: lean a bike', 'n8|n5|n4|n6', 0), ('car', 'Ctrl|Shift|I', 'Auto indicators', 'Ctrl|Shift|I', 1),
 ('car', 'F12', 'Tune in to Spotify. Then:', 'F12', 0), ('car', 'P', 'Play and pause', 'P', 0), ('car', ',|.', 'Back and forward 10 seconds', ',|.', 0), ('car', 'PgUp|PgDn', 'Last and next song', 'PgUp|PgDn', 0),
 ('car', '[|]', 'Volume', '[|]', 0), ('car', 'Home', 'Spotify panel', 'Home', 0), ('car', 'Left|Num pad', 'Hold Left: browse', '←|n7|n9|n8|n2|n4|n6|n5|n-|n+', 1),
 ('game', 'W|A|S|D', 'Move', 'W|A|S|D', 0), ('game', 'Shift|Ctrl|Space', 'Run, crouch, jump', 'Shift|Ctrl|Space', 0), ('game', 'E', 'Talk, use', 'E', 0), ('game', 'F', 'Get in and out', 'F', 0),
 ('game', 'R', 'Reload. Empty hands: grab', 'R', 0), ('game', 'Q', 'Cover', 'Q', 0), ('game', 'G', 'Throw. In a car: horn', 'G', 0), ('game', 'H', 'In a car: headlights', 'H', 0), ('game', 'G|H', 'To a person: yes, no', 'G|H', 0),
 ('game', 'X', 'Gun away. In a car: duck', 'X', 0), ('game', 'B', 'Ping. Car with nitro: W and B', 'B', 0), ('game', 'Tab', 'Weapon wheel', 'Tab', 0), ('game', 'Caps', 'Focus', 'Caps', 0),
 ('game', '1 - 9', 'Pick a weapon', '1|2|3|4|5|6|7|8|9', 0), ('game', 'V', 'Camera. Aiming: down the sight', 'V', 0), ('game', 'Wheel', 'Next weapon. Pressed: hit', '', 0), ('game', 'Z', 'Rest', 'Z', 0),
 ('game', 'N|M|L', 'Phone, map, radar', 'N|M|L', 0), ('game', 'F7', 'First person', 'F7', 0), ('game', 'Right|Q', 'Hold Right: Jason or Lucia', '→|Q', 1), ('game', 'Mouse', 'Left: hit, shoot. Right: aim', 'ML|MR', 0), ('game', 'Esc', 'Pause menu', 'Esc', 0)]

HC_COL = {'open': (BLUE, 'Open'), 'deal': (GREEN, 'Deal'), 'you': (RED, 'You and the street'), 'list': (GOLD, 'In menus')}
HC = [
 ('open', 'Mouse 5', 'The wheel: hold it, point, let go', 'M5', 0), ('open', 'Num 0', 'TRAP app', 'n0', 0), ('open', 'Num 1', 'The pack: what you carry', 'n1', 0), ('open', 'Num 3', 'Your files: people, gangs, hits', 'n3', 0), ('open', 'F2', 'Outfit bag. B: at an open trunk', 'F2|B', 0),
 ('deal', 'Ctrl|O', 'Dealing on and off', 'Ctrl|O', 1), ('deal', 'Y', 'Yes to a text', 'Y', 0), ('deal', 'I', 'Ignore a text, cancel a hand-over', 'I', 0), ('deal', 'Num .', 'Book a text for later', 'n.', 0), ('deal', 'E', 'Hold: hand over, or talk', 'E', 0), ('deal', 'K', 'Load an import, at the back of your car', 'K', 0),
 ('you', 'U', 'Put on a bandage', 'U', 0), ('you', 'Mouse 4', 'On foot: auto, burst, semi', 'M4', 0), ('you', 'Right click|E', 'Question a man at gunpoint', 'MR|E', 1), ('you', 'Right click|X', 'Roll. Needs Total Pain', 'MR|X', 1), ('you', 'Shift|Space', 'Space twice: dive. Needs Total Pain', 'Shift|Space', 1), ('you', 'Up|Down', 'Hold, in a car: windows up or down', '↑|↓', 0),
 ('list', 'Num 8|2|4|6', 'Move', 'n8|n2|n4|n6', 0), ('list', 'Num 5', 'Pick', 'n5', 0), ('list', 'Arrows|Space', 'Move and pick', '←|→|↑|↓|Space', 0), ('list', 'Left click', 'Pick, in the pack and files', 'ML', 0), ('list', 'Right click', 'Back, in the pack and files. Ctrl too', 'MR|Ctrl', 0), ('list', 'Num *', 'Mark a bug (Pause does it too)', 'n*|Pause', 0)]

PAD_COL = {'list': (GOLD, 'HustleCity menus'), 'deal': (RED, 'HustleCity in the street'), 'menu': (BLUE, 'Other mods'), 'game': (GREY, 'The game')}
PAD = [
 ('list', 'RB|Down', 'The wheel: hold RB, press D-pad down, point with the right stick, let go of RB', 'RB|DOWN', 1), ('list', 'D-pad', 'Move, in TRAP, the pack, your files and lists', 'UP|DOWN|LEFT|RIGHT', 0), ('list', 'A', 'Pick', 'A', 0), ('list', 'B', 'Back', 'B', 0), ('list', 'A', 'Placing a table or pot: put it down', 'A', 0), ('list', 'B', 'Placing: take it back', 'B', 0), ('list', 'LT|RT', 'Placing: turn it', 'LT|RT', 0),
 ('deal', 'LT|Y', 'Hand over in your car, samples, the Plug', 'LT|Y', 1), ('deal', 'Y', 'Hold: door of your trap house', 'Y', 0), ('deal', 'LB|A', 'Yes to a text', 'LB|A', 1), ('deal', 'LB|B', 'Ignore a text, cancel a hand-over', 'LB|B', 1), ('deal', 'LB|X', 'Book a text for later', 'LB|X', 1),
 ('menu', 'RB|Left', 'Kerosene', 'RB|LEFT', 1), ('menu', 'Down', 'Hotel fast travel, at a hotel', 'DOWN', 0), ('menu', 'Up', 'The upper of two places', 'UP', 0), ('menu', 'RB|R3', 'Hotel mod settings', 'RB|RS', 1), ('menu', 'B', 'While running: slide', 'B', 0),
 ('game', 'L|L3', 'Move, run', 'LS', 0), ('game', 'R|R3', 'Look, look behind', 'RS', 0), ('game', 'L3|R3', 'Focus', 'LS|RS', 1), ('game', 'A|B', 'Jump and climb, crouch', 'A|B', 0), ('game', 'X', 'Hit. With a gun: reload', 'X', 0), ('game', 'Y', 'Use, get in and out', 'Y', 0),
 ('game', 'LT|RT', 'Aim, shoot. In a car: brake, gas', 'LT|RT', 0), ('game', 'LB', 'Gun away. Hold: weapon wheel', 'LB', 0), ('game', 'RB', 'Cover', 'RB', 0), ('game', 'Up|Down', 'Phone, radar', 'UP|DOWN', 0), ('game', 'Left', 'Radio', 'LEFT', 0), ('game', 'Right', 'Set off explosives', 'RIGHT', 0),
 ('game', 'View', 'Map', 'VIEW', 0), ('game', 'Menu', 'Pause menu', 'MENU', 0)]
PAD_NOTE = 'HustleCity works with a controller only in part. Read from the files of 0.2.2, not tried in the game.'
PAD_KB = 'Keyboard or mouse only, in 0.2.2: bandage, fire mode, questioning a gang man, loading an import. Dealing on and off is in the wheel.'
PAD_OLD = 'The picture is still that of 0.2.1.1. New in 0.2.2 and not in it: the wheel on RB and D-pad down, and the D-pad, A and B in the pack and your files. The tables below are right.'
PAGES = {'all-keys': (2160, 1530), 'hustlecity-keys': (1800, 970), 'controller': (1800, 1390)}

def table(rows, col, g):
    out = ['## ' + col[g][1], '', '| Key | What |', '|---|---|']
    for q, caps, words, _, plus in rows:
        if q == g:
            c = [('`` ` ``' if k == '`' else '`%s`' % k) for k in caps.split('|')]
            out.append('| %s | %s |' % ((' + ' if plus else ' ').join(c), words))
    return '\n'.join(out) + '\n'

def markdown():
    s = ['''# All keys

<!-- made by art/make_keys.py: change the list there -->
<p align="center"><img src="../art/all-keys.png" alt="Keyboard map with every key in use" width="100%"></p>

Num Lock has to be on. You can search this list with Ctrl+F. [Only HustleCity](#only-hustlecity) and the [controller](#controller) are further down.

The keys are those of the key setup in the pack (`truekeys.ini`). If you kept your own, the game's keys may differ. Some keys belong to mods that are only linked: they do nothing until you have that mod.
''']
    s += [table(ALL, ALL_COL, g) for g in ALL_COL]
    s.append('Police sirens with VIbrant have no key here: hold `Mouse 5` in a police car and pick Sirens. Without Total Pain, `C` looks behind you.\n')
    s.append('# Only HustleCity\n\n<p align="center"><img src="../art/hustlecity-keys.png" alt="The keys of HustleCity alone" width="100%"></p>\n')
    s.append('# Controller\n\n<p align="center"><img src="../art/controller.png" alt="Controller map" width="100%"></p>\n\n' + PAD_OLD + '\n\n**' + PAD_NOTE + '** ' + PAD_KB + '\n\nThe names are those of an Xbox controller. On PlayStation: A is Cross, B Circle, X Square, Y Triangle, LB and RB are L1 and R1, LT and RT are L2 and R2, Menu is Options. HustleCity itself reads Xbox controllers and the DualSense.\n')
    s += [table(PAD, PAD_COL, g).replace('| Key |', '| Button |') for g in PAD_COL]
    return '\n'.join(s)

def lit_of(rows):
    lit = {}
    for g, _, _, ks, _ in rows:
        for k in filter(None, ks.split('|')):
            if g not in lit.setdefault(k, []): lit[k].append(g)
    return lit
def css_paint(gs, col):
    n = len(gs)
    return col[gs[0]][0] if n == 1 else 'linear-gradient(90deg,' + ','.join('%s %.1f%% %.1f%%' % (col[g][0], i*100/n, (i+1)*100/n) for i, g in enumerate(gs)) + ')'
def svg_paint(key, gs, col, defs):
    if not gs: return '#22232d'
    if len(gs) == 1: return col[gs[0]][0]
    n = len(gs); i = 'p' + key
    defs.append('<linearGradient id="%s">%s</linearGradient>' % (i, ''.join('<stop offset="%.3f" stop-color="%s"/><stop offset="%.3f" stop-color="%s"/>' % (j/n, col[g][0], (j+1)/n, col[g][0]) for j, g in enumerate(gs))))
    return 'url(#%s)' % i

ROWS = [(0, 0, [('Esc', 1), (None, 1)] + [('F%d' % i, 1) if i else (None, .5) for i in (1, 2, 3, 4, 0, 5, 6, 7, 8, 0, 9, 10, 11, 12)]),
 (0, 1.3, [(c, 1) for c in '`1234567890-='] + [('Back', 2)]), (0, 2.3, [('Tab', 1.5)] + [(c, 1) for c in 'QWERTYUIOP[]'] + [('\\', 1.5)]),
 (0, 3.3, [('Caps', 1.75)] + [(c, 1) for c in "ASDFGHJKL;'"] + [('Enter', 2.25)]), (0, 4.3, [('Shift', 2.25)] + [(c, 1) for c in 'ZXCVBNM,./'] + [('RShift', 2.75)]),
 (0, 5.3, [('Ctrl', 1.5), ('Win', 1.25), ('Alt', 1.25), ('Space', 6.25), ('RAlt', 1.25), ('Fn', 1.75), ('RCtrl', 1.75)]),
 (15.3, 0, [('PrtSc', 1), ('ScrLk', 1), ('Pause', 1)]), (15.3, 1.3, [('Ins', 1), ('Home', 1), ('PgUp', 1)]), (15.3, 2.3, [('Del', 1), ('End', 1), ('PgDn', 1)]), (16.3, 4.3, [('↑', 1)]), (15.3, 5.3, [('←', 1), ('↓', 1), ('→', 1)]),
 (18.6, 1.3, [('Num', 1), ('n/', 1), ('n*', 1), ('n-', 1)]), (18.6, 2.3, [('n7', 1), ('n8', 1), ('n9', 1)]), (18.6, 3.3, [('n4', 1), ('n5', 1), ('n6', 1)]), (18.6, 4.3, [('n1', 1), ('n2', 1), ('n3', 1)]), (18.6, 5.3, [('n0', 2), ('n.', 1)])]
def board(rows, col, U, G):
    lit = lit_of(rows); used = set()
    def key(k, x, y, w, h=1):
        g = lit.get(k); used.add(k); t = {'RCtrl': 'Ctrl', 'RShift': 'Shift', 'RAlt': 'Alt', 'nE': 'Ent'}.get(k, k[1:] if k[0] == 'n' and len(k) == 2 else k)
        return '<div class="k%s%s" style="left:%.1fpx;top:%.1fpx;width:%.1fpx;height:%.1fpx%s">%s</div>' % (' on' if g else '', ' s' if len(t) > 1 else '', x*(U+G), y*(U+G), w*(U+G)-G, h*(U+G)-G, ';--c:' + css_paint(g, col) if g else '', t)
    b = ''
    for x, y, ks in ROWS:
        for k, w in ks:
            if k: b += key(k, x, y, w)
            x += w
    b += key('n+', 21.6, 2.3, 1, 2) + key('nE', 21.6, 4.3, 1, 2)
    defs = []; P = lambda k: svg_paint(k, lit.get(k), col, defs)
    m = ('<path d="M75 4h0c42 0 66 30 66 72v104c0 46-26 78-66 78S9 226 9 180V76C9 34 33 4 75 4z" fill="#22232d"/>'
      '<path d="M73 4C33 5 9 34 9 76v34h64z" fill="%s" stroke="#0b0b11" stroke-width="4"/><path d="M77 4c40 1 64 30 64 72v34H77z" fill="%s" stroke="#0b0b11" stroke-width="4"/><rect x="66" y="34" width="18" height="44" rx="9" fill="#0b0b11"/>'
      '<rect x="2" y="124" width="15" height="34" rx="6" fill="%s" stroke="#0b0b11" stroke-width="3"/><rect x="2" y="164" width="15" height="34" rx="6" fill="%s" stroke="#0b0b11" stroke-width="3"/>'
      '<text x="26" y="148" class="mt">5</text><text x="26" y="188" class="mt">4</text><text x="34" y="80" class="mt">L</text><text x="106" y="80" class="mt">R</text>') % (P('ML'), P('MR'), P('M5'), P('M4'))
    lost = set(lit) - used - {'ML', 'MR', 'M4', 'M5'}
    assert not lost, 'no such key on the board: %s' % lost
    return '<div class=b>%s</div><svg class=m width="150" height="262" viewBox="0 0 150 262"><defs>%s</defs>%s</svg>' % (b, ''.join(defs), m)
def pad(rows, col):
    lit = lit_of(rows); defs = []; used = set(); out = []
    def P(k): used.add(k); return svg_paint(k, lit.get(k), col, defs)
    def T(x, y, t, s=26, on=1): out.append('<text x="%s" y="%s" class="pt" style="font-size:%spx%s">%s</text>' % (x, y, s, '' if on else ';fill:#777986', t))
    ST = 'stroke="#0b0b11" stroke-width="5"'
    for k, x in (('LT', 190), ('RT', 590)): out.append('<rect x="%d" y="0" width="120" height="66" rx="24" fill="%s" %s/>' % (x, P(k), ST)); T(x+60, 42, k)
    for k, x in (('LB', 165), ('RB', 565)): out.append('<rect x="%d" y="70" width="170" height="46" rx="20" fill="%s" %s/>' % (x, P(k), ST)); T(x+85, 102, k)
    out.append('<path d="M225 122h450c70 0 112 40 134 120l58 190c18 66-10 108-60 108-40 0-66-26-104-78-20-28-44-36-80-36H277c-36 0-60 8-80 36-38 52-64 78-104 78-50 0-78-42-60-108l58-190c22-80 64-120 134-120z" fill="#1b1c25" stroke="#33343f" stroke-width="3"/>')
    for k, x, y, t in (('LS', 255, 225, 'L'), ('RS', 545, 340, 'R')): out.append('<circle cx="%d" cy="%d" r="60" fill="#0f1016"/><circle cx="%d" cy="%d" r="48" fill="%s" %s/>' % (x, y, x, y, P(k), ST)); T(x, y+9, t)
    for k, x, y, w, h, t, tx, ty in (('UP', 333, 278, 44, 58, '↑', 355, 312), ('DOWN', 333, 348, 44, 58, '↓', 355, 388), ('LEFT', 290, 320, 58, 44, '←', 312, 351), ('RIGHT', 362, 320, 58, 44, '→', 398, 351)):
        out.append('<rect x="%d" y="%d" width="%d" height="%d" rx="9" fill="%s" %s/>' % (x, y, w, h, P(k), ST)); T(tx, ty, t, 24)
    for k, x, y in (('Y', 655, 172), ('X', 602, 225), ('B', 708, 225), ('A', 655, 278)): out.append('<circle cx="%d" cy="%d" r="31" fill="%s" %s/>' % (x, y, P(k), ST)); T(x, y+9, k)
    for k, x, t in (('VIEW', 385, 'View'), ('MENU', 471, 'Menu')): out.append('<rect x="%d" y="205" width="62" height="32" rx="16" fill="%s" %s/>' % (x-4, P(k), ST)); T(x+27, 227, t, 17, k in lit)
    assert not set(lit) - used, set(lit) - used
    return '<svg class=pad viewBox="0 0 900 550"><defs>%s</defs>%s</svg>' % (''.join(defs), ''.join(out))
def groups(rows, col):
    r = ''
    for g in col:
        li = ''.join('<li><span class=c>%s</span><em>%s</em></li>' % (('<i>+</i>' if plus else '').join('<b>%s</b>' % c for c in caps.split('|')), w) for q, caps, w, _, plus in rows if q == g)
        r += '<section style="--c:%s"><h2>%s</h2><ul>%s</ul></section>' % (col[g][0], col[g][1], li)
    return r
def page(name, fonts):
    W, H = PAGES[name]
    face = ''.join('@font-face{font-family:%s;font-weight:%d;src:url(data:font/woff2;base64,%s)}' % (n, w, base64.b64encode(open(os.path.join(fonts, f + '.woff2'), 'rb').read()).decode()) for n, w, f in (('B', 500, 'b500'), ('B', 600, 'b600'), ('BC', 700, 'c700'), ('BC', 800, 'c800')))
    if name == 'all-keys': t, sub, body, rows, col, top = 'Keys', 'Num Lock on. Two or more colors: two or more jobs, at different moments.', board(ALL, ALL_COL, 74, 7), ALL, ALL_COL, 700
    elif name == 'hustlecity-keys': t, sub, body, rows, col, top = 'Keys', 'HustleCity alone. Num Lock on.', board(HC, HC_COL, 58, 6), HC, HC_COL, 596
    else: t, sub, body, rows, col, top = 'Controller', PAD_NOTE, pad(PAD, PAD_COL) + '<p class=kb>%s</p>' % PAD_KB, PAD, PAD_COL, 720
    big = name != 'all-keys'
    return '''<!doctype html><meta charset=utf8><style>%s
*{box-sizing:border-box;margin:0;padding:0}html{overflow:hidden}body{width:%dpx;height:%dpx;position:relative;overflow:hidden;color:#fff;font-family:B;background:radial-gradient(700px 420px at 12%% -8%%,rgba(84,66,190,.55),transparent 70%%),radial-gradient(900px 480px at 92%% -6%%,rgba(214,52,58,.42),transparent 70%%),#0b0b11}
h1{position:absolute;left:60px;top:38px;font:800 78px/1 BC}.sub{position:absolute;right:60px;top:74px;font:500 25px B;color:#cfccd6}
.b{position:absolute;left:60px;top:150px}.k{position:absolute;border-radius:9px;background:#1b1c25;box-shadow:inset 0 -3px 0 rgba(0,0,0,.4);color:#777986;font:600 21px B;display:flex;align-items:center;justify-content:center}.k.s{font-size:15px}
.k.on{background:var(--c);color:#fff;font-size:25px;text-shadow:0 1px 3px rgba(0,0,0,.55)}.k.on.s{font-size:17px}.m{position:absolute;right:66px;top:206px}.mt{font:600 22px B;fill:#fff}
.pad{position:absolute;left:450px;top:130px;width:900px}.pt{font-family:B;font-weight:600;fill:#fff;text-anchor:middle}.kb{position:absolute;left:60px;right:60px;bottom:36px;font:500 21px/1.35 B;color:#cfccd6}
.l{position:absolute;left:60px;right:60px;top:%dpx;display:grid;grid-template-columns:repeat(%d,1fr);gap:30px}h2{font:700 33px BC;border-top:5px solid var(--c);padding-top:12px;margin-bottom:12px}
ul{list-style:none}li{margin-bottom:9px;display:flex;gap:10px;align-items:baseline}.c{display:flex;gap:4px;align-items:center;flex:none}b{background:var(--c);border-radius:6px;font:600 17px B;padding:2px 8px}i{font-style:normal;color:#9a98a5;font-size:18px}em{flex:1;font:500 18px/1.3 B;color:#dedbe4;font-style:normal}
%s</style><h1>%s</h1><p class=sub>%s</p>%s<div class=l>%s</div>''' % (face, W, H, top, len(col), '.l b,.l em{font-size:19px}' if big else '', t, sub, body, groups(rows, col))

if __name__ == '__main__':
    a = sys.argv[1:]
    if a[:1] == ['--html']:
        for n in PAGES: open(os.path.join(a[1], n + '.html'), 'w', encoding='utf-8').write(page(n, a[2]))
    elif a[:1] == ['--check']:
        same = open(KEYS_MD, encoding='utf-8').read() == markdown(); print('KEYS GOOD' if same else 'FAIL docs/KEYS.md is not what art/make_keys.py makes'); sys.exit(not same)
    else: open(KEYS_MD, 'w', encoding='utf-8', newline='\n').write(markdown())
