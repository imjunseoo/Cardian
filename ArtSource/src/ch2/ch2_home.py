"""Chapter 2 home furniture (request D, script 13-3: side-quest rewards / Guruk's shop) — first pass.
Assets/Art/Field/home_wool_rug, home_mill_model, home_gear_chime, home_mushroom_pot, home_plate_frame (+ _b)
Drawn with home.py's Iso boxes, so size / light / anchor match the chapter 1 furniture:
layer `prop`, 1 frame, all 1x1, canvas bottom centre = the FRONT corner of the cell (the furniture rule).
Run: python ArtSource/src/ch2/ch2_home.py [--no-build]"""
from rig import *
from home import Iso, done, LW, DW, rim, legs
from village import _h

NONE = lambda p, z: None


def wool_rug():
    """a sheepskin: fluffy cream, a strand of moss still in it"""
    s = Iso(1, 1)

    def top(a, b):
        th = math.atan2(b - 8, a - 8)
        r = math.hypot(a - 8, b - 8)
        edge = 6.3 + 0.7 * math.sin(th * 7) + 0.4 * math.sin(th * 3 + 1)
        if r > edge:
            return None
        if r > edge - 1.0:
            return "e"
        return "W" if _h(int(a), int(b), 5) % 5 == 0 else ("e" if _h(int(a), int(b), 9) % 13 == 0 else "f")
    s.box(1, 15, 1, 15, 0, 1, {"top": top, "front": NONE, "side": NONE})
    img = done(s, "d")
    h, w = img.shape
    for x, y, k in ((w // 2 - 4, h - 11, "y"), (w // 2 - 3, h - 11, "z"), (w // 2 - 3, h - 10, "y")):
        img[y, x] = K[k]
    return img


WHEEL = """
    ..0000..
    .0ig2g0.
    0g2ih2g0
    0i2hhi20
    0gih2ig0
    .0g2ig0.
    ..0000..
"""


def mill_model():
    """a tabletop model of the mill: a little house on a stand with its water wheel"""
    s = Iso(1, 1)
    legs(s, 3.5, 12.5, 3.5, 12.5, 6, spec=LW)
    s.box(2.5, 13.5, 2.5, 13.5, 6, 8, rim(LW, "h", a1=13.5, b1=13.5))                      # stand
    s.box(5, 11, 5, 10, 8, 14, {"top": "2", "front": "s", "side": "s"})                      # the mill house
    for k in range(4):                                                                        # its roof (ridge along gx)
        s.box(4.5, 11.5, 4.5 + k, 10.5 - k, 14 + k, 15 + k, {"top": "l", "front": "l", "side": "t"})
    s.box(4.5, 11.5, 7, 8, 18, 19, "m")
    s.stamp(parse(WHEEL), 7, 10.5, 8, dx=-1, dy=0)                                            # wheel on the +gy wall
    s.box(8.5, 9.5, 10, 10.2, 8, 11, {"front": "i", "side": "i", "top": "i"})                 # door
    return done(s)


CHIME = """
    0ggggggggggggg0
    .6....6.....6..
    .6....6.....6..
    0h0...6....0h0.
    hgh..0h0...hgh.
    0h0.0hgh0..0h0.
    ....hg0gh...6..
    ....0hgh0...6..
    .....0h0...0h0.
    ...........hgh.
    ...........0h0.
"""


def gear_chime():
    """a wind chime of small gears on a brass stand"""
    s = Iso(1, 1)
    s.box(5, 11, 5, 11, 0, 2, {"top": "h", "front": "g", "side": "g"})
    s.box(7.5, 8.5, 7.5, 8.5, 2, 30, {"all": "h", "front": "g"})
    s.stamp(parse(CHIME), 8, 8, 30, dx=0, dy=10)
    return done(s)


SHROOMS = """
    ......0000.....
    ....008898800..
    ...0898W88W890.
    .000899888990..
    089W0077770000.
    0898907770898W0
    .000.0760899890
    .....076.07770.
    .....076..676..
"""


def mushroom_pot():
    s = Iso(1, 1)
    s.box(5, 11, 5, 11, 0, 6, {"top": "i", "front": "j", "side": "j"})
    s.box(4.5, 11.5, 4.5, 11.5, 6, 8, {"top": "2", "front": "m", "side": "m"})
    s.box(5.5, 10.5, 5.5, 10.5, 8, 8.5, "2")
    s.stamp(parse(SHROOMS), 8, 8, 8, dy=1)
    return done(s)


def plate_frame(rot=False):
    """a piece of a broken engraved plate in a wooden frame, leaning against the wall behind it"""
    s = Iso(1, 1, rot)

    def face(a, z):
        if a < 3.5 or a >= 12.5 or z < 2 or z >= 18:
            return "g"                                            # frame
        if a + z * 0.9 > 24:                                      # the broken-off corner: bare backing board
            return "i"
        if abs(a + z * 0.9 - 24) < 1.0:
            return "3"
        pat = (int(a) * 7 + int(z) * 3) % 11
        if int(z) in (6, 10, 14) and 5 <= a < 11 and pat not in (0, 4):
            return "B"
        if int(a) == 8 and 5 <= z < 15 and pat % 3 == 0:
            return "A"
        return "6" if _h(int(a), int(z), 3) % 9 == 0 else "5"
    s.box(2.5, 13.5, 1, 2.5, 0, 19, {"top": "h", "front": face, "side": "g"})
    s.box(2.5, 13.5, 2.5, 4, 0, 1, {"top": "g", "front": "j", "side": "j"})        # foot rail
    return done(s)


PIECES = {"home_wool_rug": wool_rug, "home_mill_model": mill_model, "home_gear_chime": gear_chime,
          "home_mushroom_pot": mushroom_pot, "home_plate_frame": plate_frame, "home_plate_frame_b": lambda: plate_frame(True)}


def main(build=True):
    out = {}
    for name, fn in PIECES.items():
        img = fn()
        out[name] = img
        a = Asset(f"Assets/Art/Field/{name}.aseprite", img.shape[1], img.shape[0], ["prop"], preview_bg=(168, 116, 58))
        a.add(img)
        export(a, "ch2", build=build, s=4)
    return out


if __name__ == "__main__":
    out = main("--no-build" not in sys.argv)
    from ch2_sheets import board
    print({n: v.shape[::-1] for n, v in out.items()})
    print(board([[to_rgba(v) for v in out.values()]], os.path.join(PREV, "_dbg_home.png"), s=5, bg=(168, 116, 58)))
