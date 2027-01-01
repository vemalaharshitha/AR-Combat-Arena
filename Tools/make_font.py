"""Draws the game's own typeface (capitals, digits and signs with cut corners) and writes it as a TrueType file.

Usage: python Tools/make_font.py Assets/ARCombatArena/Art/Fonts/ArenaDisplay.ttf
Small letters use the shapes of the capitals. Needs nothing but Python.
"""
import math, struct, sys

H, S, W, K, M = 700, 100, 520, 120, 350  # Height, stroke, usual width, corner cut, middle.
I = S / 2  # Strokes are drawn along their centre line.


def area(p):
    return sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(p, p[1:] + p[:1])) / 2


def wind(p, clockwise=True):
    return p if (area(p) < 0) == clockwise else p[::-1]


def offset(points, d, closed):
    out, n = [], len(points)
    for i, p in enumerate(points):
        a = points[i - 1] if closed or i else None
        b = points[(i + 1) % n] if closed or i < n - 1 else None
        def normal(u, v):
            l = math.hypot(v[0] - u[0], v[1] - u[1])
            return (-(v[1] - u[1]) / l, (v[0] - u[0]) / l)
        if a is None or b is None:
            m = normal(p, b) if a is None else normal(a, p)
            out.append((p[0] + m[0] * d, p[1] + m[1] * d))
            continue
        m1, m2 = normal(a, p), normal(p, b)
        k = d / (1 + m1[0] * m2[0] + m1[1] * m2[1])
        out.append((p[0] + (m1[0] + m2[0]) * k, p[1] + (m1[1] + m2[1]) * k))
    return out


def line(*points):
    """An open stroke. Its ends are pushed out by half a stroke, so it reaches the edge of the letter."""
    return [wind(offset(list(points), I, False) + offset(list(points), -I, False)[::-1])]


def ring(*points):
    a, b = offset(list(points), I, True), offset(list(points), -I, True)
    if abs(area(a)) < abs(area(b)): a, b = b, a
    return [wind(a), wind(b, False)]


def lean(x0, y0, x1, y1, width=S):
    """A diagonal with flat ends."""
    a = width / 2 * math.hypot(x1 - x0, y1 - y0) / abs(y1 - y0)
    return [wind([(x0 - a, y0), (x0 + a, y0), (x1 + a, y1), (x1 - a, y1)])]


def box(x0, y0, x1, y1):
    return [wind([(x0, y0), (x1, y0), (x1, y1), (x0, y1)])]


L, R, B, T = I, W - I, I, H - I
TIP = 150


def octagon(w=W):
    r = w - I
    return ring((L, B + K), (L, T - K), (L + K, T), (r - K, T), (r, T - K), (r, B + K), (r - K, B), (L + K, B))


def glyphs():
    g = {}
    g['A'] = W, line((L, 0), (L, T - K), (L + K, T), (R - K, T), (R, T - K), (R, 0)) + box(S - 5, 210, W - S + 5, 210 + S)
    g['B'] = W, ring((L, B), (R - K, B), (R, B + K), (R, M - 62), (R - 62, M), (L, M)) + line((L, M - I), (L, T), (R - K - 20, T), (R - 20, T - K), (R - 20, M + 62), (R - 90, M - 8))
    g['C'] = W, line((R, H - 215), (R, T - K), (R - K, T), (L + K, T), (L, T - K), (L, B + K), (L + K, B), (R - K, B), (R, B + K), (R, 215))
    g['D'] = W, ring((L, B), (R - K, B), (R, B + K), (R, T - K), (R - K, T), (L, T))
    g['E'] = 470, box(0, 0, S, H) + box(0, 0, 470, S) + box(0, H - S, 470, H) + box(0, M - I, 410, M + I)
    g['F'] = 460, box(0, 0, S, H) + box(0, H - S, 460, H) + box(0, M - I - 20, 400, M + I - 20)
    g['G'] = W, line((R, H - 205), (R, T - K), (R - K, T), (L + K, T), (L, T - K), (L, B + K), (L + K, B), (R - K, B), (R, B + K), (R, M), (W * .52, M))
    g['H'] = W, box(0, 0, S, H) + box(W - S, 0, W, H) + box(0, M - I, W, M + I)
    g['I'] = S, box(0, 0, S, H)
    g['J'] = 460, line((410, H), (410, B + K), (410 - K, B), (L + K, B), (L, B + K), (L, 215))
    g['K'] = W, box(0, 0, S, H) + box(0, M - I, 210, M + I) + lean(190, M - I, W - 62, H, S + 6) + lean(190, M + I, W - 62, 0, S + 6)
    g['L'] = 450, box(0, 0, S, H) + box(0, 0, 450, S)
    g['M'] = 660, box(0, 0, S, H) + box(660 - S, 0, 660, H) + lean(330, 250, 62, H, 108) + lean(330, 250, 598, H, 108)
    g['N'] = 550, box(0, 0, S, H) + box(550 - S, 0, 550, H) + lean(550 - 66, 0, 66, H, 110)
    g['O'] = W, octagon()
    g['P'] = W, line((L, 0), (L, T), (R - K, T), (R, T - K), (R, 250 + K), (R - K, 250), (L, 250))
    g['Q'] = W, octagon() + lean(W - 30, -70, W - 190, 190, 92)
    g['R'] = W, line((L, 0), (L, T), (R - K, T), (R, T - K), (R, 270 + K), (R - K, 270), (L, 270)) + lean(W - 60, 0, W - 245, 290, 106)
    s = [(R, H - 190), (R, T - K), (R - K, T), (L + K, T), (L, T - K), (L, M + 88), (L + 88, M), (R - 88, M), (R, M - 88), (R, B + K), (R - K, B), (L + K, B), (L, B + K), (L, 190)]
    g['S'] = W, line(*s)
    g['T'] = 500, box(0, H - S, 500, H) + box(200, 0, 300, H)
    g['U'] = W, line((L, H), (L, B + K), (L + K, B), (R - K, B), (R, B + K), (R, H))
    g['V'] = 560, lean(280 - 18, 0, 60, H, 106) + lean(280 + 18, 0, 500, H, 106) + box(214, 0, 346, 60)
    g['W'] = 780, lean(220, 0, 58, H) + lean(220, 0, 390, 520) + lean(560, 0, 390, 520) + lean(560, 0, 722, H)
    g['X'] = 550, lean(66, 0, 484, H, 112) + lean(484, 0, 66, H, 112)
    g['Y'] = 540, lean(270, 290, 64, H, 108) + lean(270, 290, 476, H, 108) + box(220, 0, 320, 330)
    g['Z'] = 510, box(0, 0, 510, S) + box(0, H - S, 510, H) + lean(68, 30, 442, H - 30, 112)
    d = 500
    r = d - I
    g['0'] = d, octagon(d)
    g['1'] = d, box(220, 0, 320, H) + lean(120, H - 150, 262, H, 104) + box(90, 0, 450, S)
    g['2'] = d, line((L, H - 190), (L, T - K), (L + K, T), (r - K, T), (r, T - K), (r, 430), (L, 130), (L, 30)) + box(0, 0, d, S)
    g['3'] = d, line((L, H - 190), (L, T - K), (L + K, T), (r - K, T), (r, T - K), (r, M + 70), (r - 70, M), (r, M - 70), (r, B + K), (r - K, B), (L + K, B), (L, B + K), (L, 190)) + box(170, M - I, r - 40, M + I)
    g['4'] = d, lean(60, 200, 250, H, 108) + box(0, 140, d, 140 + S) + box(320, 0, 420, 430)
    g['5'] = d, line((d - 20, T), (L, T), (L, 410), (r - K, 410), (r, 410 - K), (r, B + K), (r - K, B), (L + K, B), (L, B + K), (L, 180))
    g['6'] = d, ring((L, B + K), (L, 400), (r - K, 400), (r, 400 - K), (r, B + K), (r - K, B), (L + K, B)) + line((L, 350), (L, T - K), (L + K, T), (r - K, T), (r, T - K), (r, H - 180))
    g['7'] = d, box(0, H - S, d, H) + lean(170, 0, d - 62, H - 40, 108)
    g['8'] = d, ring((L, B + 100), (L, M - 80), (L + 80, M), (r - 80, M), (r, M - 80), (r, B + 100), (r - 100, B), (L + 100, B)) + ring((L + 14, M + 80), (L + 14, T - 100), (L + 114, T), (r - 114, T), (r - 14, T - 100), (r - 14, M + 80), (r - 94, M), (L + 94, M))
    g['9'] = d, [wind([(d - x, H - y) for x, y in c], i != 1) for i, c in enumerate(g['6'][1])]
    dot = lambda x, y, s=116: box(x, y, x + s, y + s)
    g['.'] = 116, dot(0, 0)
    g[','] = 120, [wind([(0, 0), (40, 0), (0, -110), (60, -110), (120, 20), (120, 116), (0, 116)])]
    g[':'] = 116, dot(0, 90) + dot(0, 400)
    g[';'] = 120, dot(0, 400) + g[','][1]
    g['!'] = 116, dot(0, 0) + box(8, 200, 108, H)
    g['?'] = 460, line((L, H - 190), (L, T - K), (L + K, T), (410 - K, T), (410, T - K), (410, 430), (230, 300), (230, 190)) + dot(172, 0)
    g['-'] = 300, box(0, M - 46, 300, M + 46)
    g['_'] = 460, box(0, -90, 460, -10)
    g['+'] = 420, box(0, M - 46, 420, M + 46) + box(164, M - 210, 256, M + 210)
    g['='] = 400, box(0, 410, 400, 496) + box(0, 204, 400, 290)
    g['/'] = 380, lean(50, -40, 330, H + 40, 88)
    g['\\'] = 380, lean(330, -40, 50, H + 40, 88)
    g['%'] = 760, lean(210, 0, 550, H, 84) + [c for c in scaled(octagon(), .5, 0, 350)] + [c for c in scaled(octagon(), .5, 500, 0)]
    g['('] = 220, line((200, H + 20), (I + 10, H - 130), (I + 10, 130), (200, -20))
    g[')'] = 220, line((20, H + 20), (160, H - 130), (160, 130), (20, -20))
    g['['] = 220, line((220, T), (L, T), (L, B), (220, B))
    g[']'] = 220, line((0, T), (170, T), (170, B), (0, B))
    g["'"] = 92, box(0, H - 220, 92, H)
    g['"'] = 250, box(0, H - 220, 92, H) + box(158, H - 220, 250, H)
    g['#'] = 560, lean(150, 0, 210, H, 80) + lean(350, 0, 410, H, 80) + box(0, 190, 560, 270) + box(0, 430, 560, 510)
    g['*'] = 300, box(112, 400, 188, H) + lean(30, 450, 270, 650, 76) + lean(270, 450, 30, 650, 76)
    g['&'] = 580, line((560, 0), (110, 510), (110, T - 70), (180, T), (330, T), (400, T - 70), (400, 480), (L, 230), (L, B + K), (L + K, B), (330, B), (520, 300))
    g['<'] = 380, line((360, 620), (70, M), (360, 80))
    g['>'] = 380, line((20, 620), (310, M), (20, 80))
    g['\u00b7'] = 116, dot(0, M - 58)
    g['\u2022'] = 116, dot(0, M - 58)
    g['\u2013'] = 400, box(0, M - 46, 400, M + 46)
    g['\u2019'] = g["'"]
    g['\u00d7'] = 400, lean(60, 150, 340, 510, 92) + lean(340, 150, 60, 510, 92)
    return g


def scaled(contours, k, dx, dy):
    return [[(x * k + dx, y * k + dy) for x, y in c] for c in contours]


def build(path):
    g = glyphs()
    side = 42
    order = [('.notdef', 500, box(0, 0, 400, H)), (' ', 250, [])]
    order += [(c, w + 2 * side, [[(x + side, y) for x, y in p] for p in cs]) for c, (w, cs) in g.items()]
    index = {c: i for i, (c, _, _) in enumerate(order)}
    codes = {ord(c): i for c, i in index.items() if len(c) == 1}
    codes.update({ord(c.lower()): index[c] for c in 'ABCDEFGHIJKLMNOPQRSTUVWXYZ'})
    codes[0xA0] = index[' ']

    glyf, loca, hmtx, points, contours, box_all = b'', [0], b'', 0, 0, [9999, 9999, -9999, -9999]
    for name, advance, shape in order:
        data = b''
        xs = [round(x) for c in shape for x, _ in c]
        ys = [round(y) for c in shape for _, y in c]
        if shape:
            bounds = (min(xs), min(ys), max(xs), max(ys))
            box_all = [min(box_all[0], bounds[0]), min(box_all[1], bounds[1]), max(box_all[2], bounds[2]), max(box_all[3], bounds[3])]
            data = struct.pack('>hhhhh', len(shape), *bounds)
            end = -1
            for c in shape:
                end += len(c)
                data += struct.pack('>H', end)
            data += struct.pack('>H', 0) + b'\x01' * len(xs)
            for values in (xs, ys):
                last = 0
                for v in values:
                    data += struct.pack('>h', v - last)
                    last = v
            data += b'\0' * (-len(data) % 4)
            points, contours = max(points, len(xs)), max(contours, len(shape))
        glyf += data
        loca.append(len(glyf))
        hmtx += struct.pack('>Hh', round(advance), min(xs) if xs else 0)

    pairs = sorted(codes.items())
    segments = [(code, code, (gid - code) & 0xFFFF) for code, gid in pairs] + [(0xFFFF, 0xFFFF, 1)]
    n = len(segments)
    power = 2 ** int(math.log2(n))
    sub = struct.pack('>HHHHHHH', 4, 16 + 8 * n, 0, n * 2, power * 2, int(math.log2(power)), (n - power) * 2)
    sub += b''.join(struct.pack('>H', s[1]) for s in segments) + b'\0\0' + b''.join(struct.pack('>H', s[0]) for s in segments)
    sub += b''.join(struct.pack('>H', s[2]) for s in segments) + b'\0\0' * n
    cmap = struct.pack('>HHHHI', 0, 1, 3, 1, 12) + sub

    names = {0: 'Made for AR Combat Arena', 1: 'Arena Display', 2: 'Regular', 3: 'ArenaDisplay-1', 4: 'Arena Display', 5: 'Version 1.0', 6: 'ArenaDisplay-Regular'}
    records, strings = b'', b''
    for key, value in names.items():
        raw = value.encode('utf-16-be')
        records += struct.pack('>HHHHHH', 3, 1, 0x409, key, len(raw), len(strings))
        strings += raw
    name = struct.pack('>HHH', 0, len(names), 6 + len(records)) + records + strings
    up, down, count = 900, -220, len(order)
    wide = max(a for _, a, _ in order)
    os2 = struct.pack('>HhHHHhhhhhhhhhhh', 4, 560, 600, 5, 0, 600, 600, 0, 100, 600, 600, 0, 350, 50, 350, 0) + b'\0' * 10
    os2 += struct.pack('>IIII', 3, 0, 0, 0) + b'ARCA' + struct.pack('>HHHhhhHH', 0x40, 32, 0x2022, up, down, 0, up, -down) + struct.pack('>II', 1, 0) + struct.pack('>hhHHH', 700, 700, 0, 32, 1)
    tables = {
        b'OS/2': os2, b'cmap': cmap, b'glyf': glyf,
        b'head': struct.pack('>IIIIHHQQhhhhHHhhh', 0x10000, 0x10000, 0, 0x5F0F3CF5, 3, 1000, 3800000000, 3800000000, *box_all, 0, 8, 2, 1, 0),
        b'hhea': struct.pack('>IhhhHhhhhhhhhhhhH', 0x10000, up, down, 0, round(wide), 0, 0, box_all[2], 1, 0, 0, 0, 0, 0, 0, 0, count),
        b'hmtx': hmtx, b'loca': b''.join(struct.pack('>I', v) for v in loca),
        b'maxp': struct.pack('>IHHHHHHHHHHHHHH', 0x10000, count, points, contours, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0),
        b'name': name, b'post': struct.pack('>IIhhIIIII', 0x30000, 0, -100, 50, 0, 0, 0, 0, 0)
    }

    def check(data):
        data += b'\0' * (-len(data) % 4)
        return sum(struct.unpack('>%dI' % (len(data) // 4), data)) & 0xFFFFFFFF

    power = 2 ** int(math.log2(len(tables)))
    head = struct.pack('>IHHHH', 0x10000, len(tables), power * 16, int(math.log2(power)), (len(tables) - power) * 16)
    at, body = 12 + 16 * len(tables), b''
    for tag in sorted(tables):
        head += tag + struct.pack('>III', check(tables[tag]), at + len(body), len(tables[tag]))
        body += tables[tag] + b'\0' * (-len(tables[tag]) % 4)
    whole = bytearray(head + body)
    spot = whole.index(struct.pack('>IIII', 0x10000, 0x10000, 0, 0x5F0F3CF5))
    whole[spot + 8:spot + 12] = struct.pack('>I', (0xB1B0AFBA - check(bytes(whole))) & 0xFFFFFFFF)
    open(path, 'wb').write(whole)
    print(path, len(whole), 'bytes,', count, 'glyphs')


if __name__ == '__main__':
    build(sys.argv[1])
