"""Same pose, different ways of placing the pixels — a look sheet for three decisions (study note
InariStudy/analysis/06, section 8): outer outline, resolution, accent area. Riet's own `stance` frame 1 is the
only picture used; the variants are made from it by rule, inside cardian.gpl. NO INARI art or colour is read or
used here (principles only). Nothing is written to Assets: this only makes
    ArtSource/previews/style/style_compare_riet.png  and the variant PNGs next to it (for the technique measures).
  A  as she is now (ink outline 0, PixelLab frame snapped to the palette)
  B  same ink outline, but: stray 1-2 px dots merged into their neighbours, each material in two values
     (lit / shade), the light moved to the top (hair crown, shoulders, blade's upper edge)
  C  = B with the outer ink line gone: the edge is the surface itself (dark coat = its own dark edge), a light rim
     on top of the hair, only thin things (the blade) keep a dark edge
  D  = C with a larger accent area (the coat's lining / tail in red k l) — a design change, shown only as a mock
  E  = C at twice the pixels (a rough enlargement, NOT redrawn: only to show the screen size it would take)
Run: python ArtSource/src/ch2/style_compare.py"""
from ch2_kit import *
from ch2_sheets import load, board
from pl_import import to_index
from PIL import ImageDraw
import goblin_variants as gv

HAIR = [K[k] for k in "defW5678c4"]
COAT = [K[k] for k in "ab"]
INKS = [K["0"]]


def comps4(mask):
    return components(mask, conn8=False)


def despeckle(img, keep=(), face=None):
    """merge same-colour blobs of 1-2 px into the commonest neighbouring colour (not ink, not transparent)"""
    out = img.copy()
    H, W = img.shape
    for key in np.unique(img[img >= 0]):
        if KEYS[key] in keep or key in INKS:
            continue
        for c in comps4(out == key):
            if c.sum() > 2:
                continue
            ring = dilate(c, 1, diag=False) & ~c
            if face is not None and (c & face).any():
                continue                              # meant dots: the eye, the mouth, the hairpin
            vals = [v for v in out[ring] if v >= 0 and v not in INKS]
            if vals:
                out[c] = max(set(vals), key=vals.count)
    return out


def two_values(img):
    """hair and coat in two values, lit from above: top-facing pixels light, the rest base, undersides shade"""
    out = img.copy()
    H, W = img.shape
    for group, (light, base, shade) in ((HAIR, ("f", "e", "d")), (COAT, ("b", "a", "1"))):
        g = np.isin(img, group)
        up = np.zeros_like(g); up[1:] = g[:-1]
        up2 = np.zeros_like(g); up2[2:] = g[:-2]
        dn = np.zeros_like(g); dn[:-1] = g[1:]
        out[g] = K[base]
        out[g & ~up] = K[light]                      # nothing of the same material above it: a top face
        if group is HAIR:
            out[g & up & ~up2] = K[light]            # hair: the crown is two rows of light
            out[g & ~dn] = K[shade]                  # hanging ends in shade
            ys = np.where(g.any(1))[0]
            lo = ys.min() + int((ys.max() - ys.min()) * 0.62)
            out[(np.mgrid[0:H, 0:W][0] >= lo) & g & (out == K[base]) & (np.mgrid[0:H, 0:W][1] % 3 == 0)] = K[shade]
    return out


def edge_as_face(img):
    """the outer ink line becomes the surface next to it (one step darker; a light rim where a light material
    faces up). Thin things keep their dark edge."""
    out = img.copy()
    H, W = img.shape
    op = img >= 0
    outer = (img == K["0"]) & dilate(~np.pad(op, 1)[1:-1, 1:-1] | ~op, 1, diag=False)
    for y, x in zip(*np.where(outer)):
        nb = [img[yy, xx] for yy in range(max(0, y - 1), min(H, y + 2)) for xx in range(max(0, x - 1), min(W, x + 2))
              if img[yy, xx] >= 0 and img[yy, xx] != K["0"]]
        if not nb:
            continue
        k = KEYS[max(set(nb), key=nb.count)]
        top = y == 0 or img[y - 1, x] < 0
        thin = len(nb) <= 2
        if thin:
            continue                                  # a blade / fingertip: keep the dark edge
        if k in "defW":
            new = "W" if top else ("d" if k != "d" else "c")
        elif k in "ab1":
            new = "a" if top and k == "b" else "1"
        elif k in "st":
            new = "t" if top else "u"
        elif k in "uv":
            new = "v"
        elif k in "ij":
            new = "i" if top else "2"
        else:
            new = darker(k)
        out[y, x] = K[new]
    return out


def accent(img):
    """mock of a red coat lining: the coat's hanging tail (lower left) in crimson, lit edge red"""
    out = img.copy()
    ys, xs = np.where(img >= 0)
    x0, y0 = xs.min(), ys.min()
    H, W = img.shape
    Y, X = np.mgrid[0:H, 0:W]
    tail = np.isin(img, [K[k] for k in "ab1"]) & (Y >= y0 + 16) & (X <= x0 + 9)
    out[tail] = K["k"]
    up = np.zeros_like(tail); up[1:] = tail[:-1]
    out[tail & ~up] = K["l"]
    out[tail & (X <= x0 + 2)] = K["l"]
    return out


def variants():
    _, _, t, _ = load("Characters/heroine.aseprite")
    A = to_index(t["stance"][0])
    ys, xs = np.where(A >= 0)
    Y, X = np.mgrid[0:A.shape[0], 0:A.shape[1]]
    face = (Y >= ys.min() + 4) & (Y <= ys.min() + 10) & (X >= xs.min() + 6) & (X <= xs.min() + 14)
    B = two_values(despeckle(A, keep="hnW", face=face))
    B[face & np.isin(A, [K[k] for k in "1a8tsuhW"])] = A[face & np.isin(A, [K[k] for k in "1a8tsuhW"])]   # her face as drawn
    B = despeckle(B, keep="hnWfb", face=face)
    C = edge_as_face(B)
    D = accent(C)
    big = blank(128, 96); blit(big, C, 32, 48)
    E = gv.resample(big, 2.0, 2.0, 64, 96)
    E = despeckle(E, keep="hnW")
    return {"A": A, "B": B, "C": C, "D": D, "E": E}


def crop(img, pad=2):
    ys, xs = np.where(img >= 0)
    return img[max(0, ys.min() - pad):ys.max() + 1 + pad, max(0, xs.min() - pad):xs.max() + 1 + pad]


def main():
    V = variants()
    d = os.path.join(px.PREVIEWS, "style")
    os.makedirs(d, exist_ok=True)
    for k, im in V.items():                           # one PNG per variant, in its own folder (for the measures)
        os.makedirs(os.path.join(d, "variant_" + k), exist_ok=True)
        to_rgba(crop(im, 0)).save(os.path.join(d, "variant_" + k, "stance1.png"))
    # backdrop pieces to judge the edge on: the forest's misty middle and a darker spot
    import subprocess
    tmp = os.path.join(px.TMP, "_style")
    os.makedirs(tmp, exist_ok=True)
    bgp = os.path.join(tmp, "bg.png")
    subprocess.run([ASEPRITE, "-b", os.path.join(ROOT, "Assets", "Art", "Environment", "forest_bg.aseprite"), "--save-as", bgp],
                   check=True, capture_output=True)
    bg = Image.open(bgp).convert("RGBA")
    s = 8
    names = {"A": "A  now (ink outline)", "B": "B  ink outline + cleanup + top light", "C": "C  no outer line (edge = surface, rim)",
             "D": "D  = C + red lining (mock)", "E": "E  = C at 2x pixels (rough mock)"}
    f = font(12)
    cw = 34 * s
    out = Image.new("RGBA", (5 * cw + 24, 34 * s + 30 + 2 * (40 * 4 + 22) + 16), (28, 26, 46, 255))
    dr = ImageDraw.Draw(out)
    for i, k in enumerate("ABCDE"):
        x = 12 + i * cw
        dr.rectangle([x, 8, x + cw - 9, 8 + 34 * s], fill=(214, 204, 228, 255))
        im = to_rgba(crop(V[k], 0))
        sc = s if k != "E" else s // 2
        big = im.resize((im.width * sc, im.height * sc), Image.NEAREST)
        out.alpha_composite(big, (x + (cw - 8 - big.width) // 2, 8 + 34 * s - big.height - 8))
        dr.text((x, 8 + 34 * s + 4), names[k], fill=(230, 226, 240, 255), font=f)
    for r, (bx, by, lab) in enumerate(((84, 78, "on the forest backdrop, misty middle (x4)"), (8, 78, "on the forest backdrop, dark edge (x4)"))):
        y0 = 8 + 34 * s + 30 + r * (40 * 4 + 22)
        for i, k in enumerate("ABCDE"):
            x = 12 + i * cw
            piece = bg.crop((bx, by, bx + 60, by + 40)).copy()
            im = to_rgba(crop(V[k], 0))
            if k == "E":
                im = im.resize((im.width // 2, im.height // 2), Image.NEAREST)   # same screen size as the others
            piece.alpha_composite(im, (30 - im.width // 2, 38 - im.height))
            out.alpha_composite(piece.resize((240, 160), Image.NEAREST), (x, y0))
        dr.text((12, y0 + 162), lab + ("   (E shown at half size = the screen size it would have if the world kept 240x140)" if r == 0 else ""),
                fill=(230, 226, 240, 255), font=f)
    p = os.path.join(d, "style_compare_riet.png")
    out.save(p)
    print(p)
    return V


if __name__ == "__main__":
    main()
