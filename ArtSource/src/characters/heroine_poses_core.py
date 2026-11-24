"""Core-sequence keyframes (lower->idle/ready, parry, clash, clash_push, counter, hurt)."""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from heroine_poses import *


def lerp(a, b, t):
    p = Pose(a)
    for k in ORDER:
        (x0, y0), (x1, y1) = a[k], b[k]
        p[k] = (x0 + (x1 - x0) * t, y0 + (y1 - y0) * t)
    p.z = dict(b.z if t >= 0.5 else a.z)
    return p


def relaxed():
    """idle key: upright, sword lowered pointing down-forward, coat hanging."""
    p = P().body(-0.5, 0, lean=-0.5, crouch=-0.3)
    p.sword((37.8, 38.6), 62, z=3).grip((-1.2, -0.4)).arm("far", (35.6, 35.8), p["far_wrist"])
    p.arm("near", (30.4, 36.8), (30.6, 39.4))
    p.leg("near", (30.6, 42.8), (29.8, 46.0), (28.6, 47.3)).leg("far", (35.0, 42.9), (34.9, 46.0), (36.7, 47.3))
    p.coat((27.0, 43.5), (26.0, 45.5)).mv(["hair_2", "hair_tip"], 0.5, 0.5)
    return p


def lower():
    a, b = P(), relaxed()
    return [lerp(a, b, t) for t in (0.3, 0.6, 0.85, 1.0)]


def clash_key(dx=1.0, ang=-45, shake=0.0):
    p = P().body(dx + shake, 0, lean=1.5, crouch=1.0)
    p.sword((40.0 + dx + shake, 32.2), ang, z=3).grip()
    p.arm("far", (37.6 + dx + shake, 32.6), p["far_wrist"])
    p.arm("near", (34.0 + dx, 35.6), (38.0 + dx + shake, 33.8))
    p.leg("near", (28.6, 43.0), (26.6, 46.0), (25.0, 47.4)).leg("far", (38.0, 42.6), (38.6, 46.0), (40.5, 47.3))
    p.coat((24.0, 41.5), (21.5, 42.0)).hair(-0.8, 0)
    return p


def parry():
    F = []
    p = P().body(-0.5, 0, lean=-0.5, crouch=0.3)
    p.sword((37.8, 33.0), -72, z=3).grip()
    F.append(p)
    p = P().body(-1.0, 0, lean=-1.0, crouch=0.6)
    p.sword((38.0, 32.0), -82, z=3).grip().arm("near", (33.0, 35.5), (36.8, 33.5))
    F.append(p)
    p = P().body(-1.5, 0, lean=-1.5, crouch=0.8)
    p.sword((37.5, 32.5), -68, z=3).grip().arm("near", (32.8, 35.6), (36.4, 34.0)).hair(0.6, 0)
    F.append(p)
    F.append(lerp(clash_key(), p, 0.3))
    return F


def clash():
    return [clash_key(1.0, -45), clash_key(1.0, -44, 0.5), clash_key(1.0, -42, 1.0), clash_key(1.0, -44, 0.5)]


def clash_push():
    a = clash_key(0.4, -47)
    b = clash_key(3.0, -36)
    b.leg("far", (40.5, 42.6), (41.0, 46.0), (43.0, 47.3)).coat((23.5, 41.0), (20.5, 40.5))
    c = clash_key(1.6, -42)
    return [a, b, c]


def counter():
    F = []
    p = P().body(0, 0, lean=-0.5, crouch=1.2)
    p.sword((34.5, 38.0), 155, z=0).grip((1.0, -0.3)).arm("far", (35.0, 35.8), p["far_wrist"])
    p.arm("near", (30.0, 36.5), (29.0, 38.8))
    F.append(p)
    p = P().body(-0.5, 0, lean=-1.0, crouch=1.8)
    p.sword((33.0, 38.6), 168, z=0).grip((1.0, -0.3)).arm("far", (34.2, 36.2), p["far_wrist"])
    p.leg("near", (29.6, 43.2), (28.0, 46.0), (26.6, 47.4))
    F.append(p)
    p = P().body(2.0, 0, lean=1.5, crouch=1.2)
    p.sword((39.5, 36.0), -20, z=3).grip().arm("far", (37.5, 34.5), p["far_wrist"])
    p.leg("far", (39.0, 42.6), (39.5, 46.0), (41.5, 47.3)).coat((24.0, 41.0), (21.0, 41.0)).hair(-1, 0)
    F.append(p)
    p = P().body(4.0, 0, lean=2.5, crouch=1.0)  # IMPACT
    p.sword((44.5, 31.0), -35, z=3).grip().arm("far", (41.0, 31.8), p["far_wrist"])
    p.arm("near", (32.5, 36.0), (30.0, 37.0))
    p.leg("far", (41.0, 42.5), (42.0, 46.0), (44.0, 47.3)).leg("near", (29.5, 43.3), (26.5, 46.2), (25.0, 47.4))
    p.coat((23.5, 40.0), (19.5, 39.5)).hair(-1.6, -0.4)
    F.append(p)
    p = P().body(3.5, -0.3, lean=1.5, crouch=0.6)
    p.sword((41.5, 27.0), -100, z=3).grip().arm("far", (39.8, 29.5), p["far_wrist"])
    p.leg("far", (40.5, 42.6), (41.5, 46.0), (43.5, 47.3)).leg("near", (29.5, 43.2), (26.8, 46.2), (25.3, 47.4))
    p.coat((24.0, 41.0), (20.5, 41.0)).hair(-1, 0)
    F.append(p)
    p = P().body(3.0, 0, lean=1.0, crouch=0.6)
    p.sword((39.5, 27.0), -128, z=1).grip((0.5, 0.6)).arm("far", (38.6, 29.6), p["far_wrist"])
    p.leg("far", (40.0, 42.6), (41.0, 46.0), (43.0, 47.3)).leg("near", (29.8, 43.0), (27.4, 46.0), (25.8, 47.4))
    p.coat((24.5, 41.8), (21.5, 42.5))
    F.append(p)
    p = P().body(1.5, 0, lean=0.5, crouch=0.4)
    p.sword((39.0, 34.0), -40, z=3).grip()
    p.leg("far", (38.0, 42.7), (38.0, 46.0), (40.0, 47.3))
    F.append(p)
    F.append(P())
    return F


def hurt():
    F = []
    p = P().body(-2.0, 0, lean=-2.5, crouch=0.5)
    p.sword((37.0, 36.0), 20, z=3).grip().arm("far", (35.0, 34.8), p["far_wrist"])
    p.arm("near", (29.0, 35.0), (27.0, 36.5)).hair(1.0, -0.5)
    p.leg("far", (35.0, 42.8), (34.6, 46.0), (36.5, 47.3))
    F.append(p)
    p = P().body(-2.5, 0.3, lean=-3.0, crouch=1.0)
    p.sword((36.5, 37.0), 40, z=3).grip().arm("far", (34.5, 35.5), p["far_wrist"])
    p.arm("near", (28.5, 35.5), (26.5, 37.5)).hair(1.2, -0.3)
    p.leg("far", (34.8, 42.9), (34.4, 46.0), (36.3, 47.3)).coat((25.5, 43.0), (24.0, 44.5))
    F.append(p)
    p = P().body(-1.5, 0, lean=-1.0, crouch=0.8)
    p.sword((37.5, 35.5), -10, z=3).grip()
    p.leg("far", (35.4, 42.8), (35.0, 46.0), (37.0, 47.3))
    F.append(p)
    p = P().body(-0.5, 0, lean=0, crouch=0.3)
    p.sword((38.2, 35.0), -32, z=3).grip()
    F.append(p)
    return F


TAGS.update({"lower": lower, "parry": parry, "clash": clash, "clash_push": clash_push,
             "counter": counter, "hurt": hurt})

if __name__ == "__main__":
    print(json.dumps(dump(sys.argv[1]), separators=(",", ":")))


def parry_low():
    """v2 (FX session 2026-11-24): catch the goblin's LOW smash in front-low, then drive the blades up
    into the clash. Frame 2 blade tip ~ (+12, +12) from the feet = canvas (44, 35)."""
    F = []
    p = P().body(-0.3, 0, lean=0.3, crouch=0.6)            # 1 drop the blade to the low line
    p.sword((37.5, 35.5), 28, z=3).grip().arm("near", (32.5, 36.5), (35.0, 38.0))
    p.leg("far", (36.8, 42.8), (37.0, 46.0), (39.0, 47.3))
    F.append(p)
    p = P().body(-0.5, 0, lean=0.2, crouch=1.3)            # 2 CONTACT: blade almost level, front-low
    p.sword((37.0, 34.6), 4, z=3).grip().arm("near", (33.5, 35.5), (39.5, 34.3))
    p.z.update({"near_elbow": 3, "near_wrist": 4})
    p.leg("far", (37.5, 42.8), (38.0, 46.0), (40.0, 47.3)).leg("near", (29.5, 43.2), (27.8, 46.0), (26.3, 47.4))
    p.coat((24.5, 41.8), (22.0, 42.2))
    F.append(p)
    p = P().body(-1.2, 0.2, lean=-0.8, crouch=1.5)          # 3 absorb: pushed back a step, blade dips
    p.sword((36.5, 35.4), 12, z=3).grip().arm("near", (32.8, 36.0), (38.8, 35.2))
    p.z.update({"near_elbow": 3, "near_wrist": 4})
    p.leg("far", (37.0, 42.9), (37.2, 46.0), (39.2, 47.3)).leg("near", (29.2, 43.2), (27.5, 46.0), (26.0, 47.4))
    p.hair(0.5, 0)
    F.append(p)
    F.append(lerp(p, clash_key(), 0.6))                     # 4 drive up into the clash
    return F


TAGS.update({"parry_low": parry_low})
