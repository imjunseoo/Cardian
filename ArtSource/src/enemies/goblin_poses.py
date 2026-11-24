"""Moss goblin keyframes for PixelLab animate_with_skeleton_v3 (64x48, facing WEST = forward is -x).
Rig = estimate_custom_skeleton on base_c02.png (job 78b1e711...)."""
import json, math, sys, copy

W, H = 64.0, 48.0
RIG = [{"name": "hips", "side": "mid", "parent": None, "estimate": None},
       {"name": "right_hip", "side": "near", "parent": "hips", "estimate": "RIGHT HIP"},
       {"name": "right_knee", "side": "near", "parent": "right_hip", "estimate": "RIGHT KNEE"},
       {"name": "right_ankle", "side": "near", "parent": "right_knee", "estimate": "RIGHT LEG"},
       {"name": "left_hip", "side": "far", "parent": "hips", "estimate": "LEFT HIP"},
       {"name": "left_knee", "side": "far", "parent": "left_hip", "estimate": "LEFT KNEE"},
       {"name": "left_ankle", "side": "far", "parent": "left_knee", "estimate": "LEFT LEG"},
       {"name": "chest", "side": "mid", "parent": "hips", "estimate": None},
       {"name": "neck", "side": "mid", "parent": "chest", "estimate": "NECK"},
       {"name": "head", "side": "mid", "parent": "neck", "estimate": None},
       {"name": "head_top", "side": "mid", "parent": "head", "estimate": None},
       {"name": "right_shoulder", "side": "near", "parent": "chest", "estimate": "RIGHT SHOULDER"},
       {"name": "right_elbow", "side": "near", "parent": "right_shoulder", "estimate": "RIGHT ELBOW"},
       {"name": "right_wrist", "side": "near", "parent": "right_elbow", "estimate": "RIGHT ARM"},
       {"name": "sword_grip", "side": "near", "parent": "right_wrist", "estimate": None},
       {"name": "sword_mid", "side": "near", "parent": "sword_grip", "estimate": None},
       {"name": "sword_tip", "side": "near", "parent": "sword_mid", "estimate": None},
       {"name": "left_shoulder", "side": "far", "parent": "chest", "estimate": "LEFT SHOULDER"},
       {"name": "left_elbow", "side": "far", "parent": "left_shoulder", "estimate": "LEFT ELBOW"},
       {"name": "left_wrist", "side": "far", "parent": "left_elbow", "estimate": "LEFT ARM"}]
BASE = {
    "hips": (32.5, 40.5), "right_hip": (31.2, 40.6), "right_knee": (30.1, 43.6), "right_ankle": (29.9, 46.2),
    "left_hip": (34.0, 40.6), "left_knee": (34.3, 44.2), "left_ankle": (35.6, 46.6),
    "chest": (33.0, 37.5), "neck": (33.6, 34.6), "head": (33.0, 28.0), "head_top": (33.0, 22.8),
    "right_shoulder": (30.4, 34.9), "right_elbow": (28.5, 37.7), "right_wrist": (26.2, 39.4),
    "sword_grip": (26.5, 39.8), "sword_mid": (22.0, 33.0), "sword_tip": (18.5, 25.5),
    "left_shoulder": (36.8, 34.3), "left_elbow": (38.6, 37.8), "left_wrist": (38.3, 40.8),
}
ORDER = [j["name"] for j in RIG]
ZB = {j["name"]: {"near": 2, "mid": 1, "far": 0}[j["side"]] for j in RIG}
SWORD = math.dist(BASE["sword_grip"], BASE["sword_tip"])  # ~16.4
UPPER = ["chest", "neck", "head", "head_top", "right_shoulder", "right_elbow", "right_wrist", "sword_grip",
         "sword_mid", "sword_tip", "left_shoulder", "left_elbow", "left_wrist"]


class Pose(dict):
    def __init__(self, src=None):
        super().__init__(copy.deepcopy(dict(src or BASE)))
        self.z = dict(getattr(src, "z", ZB))

    def body(self, dx=0, dy=0, lean=0.0, crouch=0.0):
        """lean: px the head moves along +x (positive = backward for a west-facing goblin)."""
        for n in ("hips", "right_hip", "left_hip"):
            x, y = self[n]; self[n] = (x + dx, y + dy + crouch)
        f = {"chest": 0.35, "neck": 0.7, "right_shoulder": 0.7, "left_shoulder": 0.7}
        for n in UPPER:
            x, y = self[n]; k = f.get(n, 1.0 if n in ("head", "head_top") else 0.85)
            self[n] = (x + dx + lean * k, y + dy + crouch)
        return self

    def sword(self, grip, ang, ln=SWORD, z=None):
        a = math.radians(ang); gx, gy = grip
        self["sword_grip"] = grip
        self["sword_mid"] = (gx + math.cos(a) * ln / 2, gy + math.sin(a) * ln / 2)
        self["sword_tip"] = (gx + math.cos(a) * ln, gy + math.sin(a) * ln)
        self["right_wrist"] = (gx - 0.3, gy - 0.4)
        if z is not None:
            for k in ("sword_grip", "sword_mid", "sword_tip", "right_wrist", "right_elbow"):
                self.z[k] = z
        return self

    def arm(self, side, elbow, wrist=None):
        self[f"{side}_elbow"] = elbow
        if wrist:
            self[f"{side}_wrist"] = wrist
        return self

    def leg(self, side, knee, ankle):
        self[f"{side}_knee"] = knee; self[f"{side}_ankle"] = ankle
        return self

    def js(self, nd=2):
        out = []
        for k in ORDER:
            x, y = self[k]
            d = {"label": k, "x": round(min(max(x / W, 0), 1), nd), "y": round(min(max(y / H, 0), 1), nd)}
            if self.z[k]:
                d["z_index"] = self.z[k]
            out.append(d)
        return out


def P():
    return Pose()


def lerp(a, b, t):
    p = Pose(a)
    for k in ORDER:
        (x0, y0), (x1, y1) = a[k], b[k]
        p[k] = (x0 + (x1 - x0) * t, y0 + (y1 - y0) * t)
    p.z = dict(b.z if t >= 0.5 else a.z)
    return p


def shoulder():
    """idle key: blade carried on the shoulder, pointing back-up."""
    p = P().body(0.5, 0, lean=0.5)
    p.sword((30.5, 35.5), -55, z=0).arm("right", (29.0, 37.5))
    p.arm("left", (38.0, 38.0), (37.0, 40.5))
    return p


def lower():
    a, b = P(), shoulder()
    return [lerp(a, b, t) for t in (0.3, 0.6, 0.85, 1.0)]


def walk_in():
    R = shoulder()
    G = 46.4
    steps = [((27.5, G), (29.0, 43.5), (36.5, G), (35.8, 43.8), 0.0),
             ((30.0, 45.2), (30.0, 42.8), (34.0, G), (34.5, 43.9), 0.7),
             ((32.5, 44.6), (31.4, 42.3), (31.5, G), (33.0, 43.9), -0.4),
             ((36.0, G), (34.8, 43.8), (28.0, G), (29.5, 43.5), 0.0),
             ((34.5, G), (34.2, 43.9), (30.5, 45.2), (30.5, 42.8), 0.7),
             ((31.5, G), (32.6, 43.9), (33.0, 44.6), (32.0, 42.3), -0.4)]
    F = []
    for na, nk, fa, fk, dy in steps:
        p = Pose(R).body(-0.4, dy, lean=-0.6)
        p.leg("right", nk, na).leg("left", fk, fa)
        F.append(p)
    return F


def attack():
    F = []
    p = P().body(0.8, 0, lean=1.0, crouch=1.0)          # 1 crouch, blade drawn back over the head
    p.sword((31.0, 32.0), -60, z=0).arm("right", (30.0, 35.0))
    F.append(p)
    p = P().body(1.2, 0, lean=1.5, crouch=1.4)          # 2 deeper wind-up, blade behind
    p.sword((33.5, 30.0), -25, z=0).arm("right", (32.0, 33.0))
    F.append(p)
    p = P().body(-2.0, -1.5, lean=-1.0, crouch=0)       # 3 hop forward, blade overhead
    p.sword((29.5, 26.5), -95, z=2).arm("right", (29.5, 31.0))
    p.leg("right", (28.0, 42.0), (27.0, 45.0)).leg("left", (34.0, 42.5), (35.5, 45.0))
    F.append(p)
    p = P().body(-4.0, -0.5, lean=-2.0, crouch=0.5)     # 4 swinging down in front
    p.sword((23.5, 31.0), -150, z=2).arm("right", (26.0, 33.5))
    p.leg("right", (26.0, 43.0), (24.5, 46.2)).leg("left", (33.5, 43.8), (35.0, 46.6))
    F.append(p)
    p = P().body(-5.0, 0.5, lean=-2.5, crouch=1.5)      # 5 IMPACT: lunge, blade forward-down
    p.sword((21.5, 38.0), 165, z=2).arm("right", (24.5, 36.0))
    p.leg("right", (24.5, 43.2), (23.0, 46.2)).leg("left", (33.5, 43.8), (35.5, 46.6))
    F.append(p)
    p = P().body(-4.6, 0.6, lean=-2.0, crouch=1.6)      # 6 hold (blade bites)
    p.sword((22.0, 38.5), 160, z=2).arm("right", (25.0, 36.5))
    p.leg("right", (24.5, 43.2), (23.0, 46.2)).leg("left", (33.5, 43.8), (35.5, 46.6))
    F.append(p)
    p = P().body(-2.0, 0.3, lean=-0.8, crouch=0.8)      # 7 recover, blade lifting
    p.sword((25.0, 36.0), -150, z=2)
    p.leg("right", (27.5, 43.4), (26.5, 46.2))
    F.append(p)
    F.append(P())                                         # 8 stance
    return F


def clash_key(dx=-1.0, ang=-135, lean=-1.5):
    p = P().body(dx, 0, lean=lean, crouch=0.8)
    p.sword((25.0 + dx, 35.5), ang, z=2).arm("right", (27.5 + dx, 36.0))
    p.arm("left", (36.0 + dx, 37.0), (30.5 + dx, 37.5))
    p.leg("right", (27.5, 43.2), (26.0, 46.2)).leg("left", (35.0, 44.0), (37.0, 46.6))
    return p


def clash_set():
    F = [clash_key()]
    F.append(clash_key(1.5, -125, 1.5))   # pushed back
    F.append(clash_key(0.5, -130, 0.5))   # recovers toward the clash
    # stagger 4 (parry success): knocked back, blade flung up, wobbling
    p = P().body(3.0, 0, lean=3.0, crouch=0.5)
    p.sword((32.0, 31.0), -70, z=0).arm("right", (31.0, 34.0)).arm("left", (39.5, 36.0), (41.0, 38.0))
    p.leg("left", (36.5, 44.0), (38.0, 46.6))
    F.append(p)
    p = P().body(3.5, 0.5, lean=1.0, crouch=2.0)
    p.sword((30.0, 40.0), 150, z=2).arm("right", (30.5, 38.0))
    p.leg("left", (37.0, 44.0), (38.5, 46.6))
    F.append(p)
    p = P().body(2.5, 0.3, lean=-1.0, crouch=1.5)
    p.sword((28.0, 40.0), 140, z=2)
    F.append(p)
    p = P().body(1.0, 0, lean=0, crouch=0.6)
    p.sword((27.0, 39.0), -130, z=2)
    F.append(p)
    # hurt 4
    p = P().body(2.0, 0, lean=2.5, crouch=0.5)
    p.sword((29.5, 38.5), -140, z=2).arm("left", (39.5, 36.5), (41.0, 38.5))
    F.append(p)
    p = P().body(2.5, 0.3, lean=3.0, crouch=1.2)
    p.sword((30.0, 39.0), -150, z=2).arm("left", (40.0, 37.0), (41.5, 39.0))
    F.append(p)
    p = P().body(1.5, 0.2, lean=1.2, crouch=0.8)
    p.sword((28.0, 39.0), -130, z=2)
    F.append(p)
    p = P().body(0.5, 0, lean=0.3, crouch=0.3)
    p.sword((27.0, 39.5), -122, z=2)
    F.append(p)
    return F


def death():
    F = []
    p = P().body(2.0, 0, lean=3.0, crouch=0.6)
    p.sword((30.0, 38.0), -100, z=2).arm("left", (40.0, 37.0), (41.5, 39.0))
    F.append(p)
    p = P().body(2.5, 0.5, lean=2.0, crouch=3.0)
    p.sword((29.5, 41.5), 150, z=2)
    F.append(p)
    p = P().body(3.0, 0.5, lean=3.5, crouch=4.5)
    p.sword((27.0, 45.0), 175, z=2)
    p.leg("right", (28.0, 44.5), (27.0, 46.6)).leg("left", (33.0, 44.5), (35.5, 46.6))
    F.append(p)
    # 4-8: tipping over backwards and lying on the back (head to the right)
    lie = {"hips": (35.0, 44.5), "right_hip": (34.0, 44.5), "right_knee": (30.5, 42.5), "right_ankle": (27.5, 45.5),
           "left_hip": (35.5, 45.0), "left_knee": (31.5, 43.5), "left_ankle": (28.5, 46.5),
           "chest": (38.5, 44.5), "neck": (41.0, 44.5), "head": (45.5, 43.5), "head_top": (49.5, 44.0),
           "right_shoulder": (40.0, 43.5), "right_elbow": (38.0, 41.5), "right_wrist": (35.5, 42.5),
           "sword_grip": (25.0, 46.0), "sword_mid": (17.0, 46.3), "sword_tip": (9.0, 46.5),
           "left_shoulder": (40.5, 45.5), "left_elbow": (42.0, 46.5), "left_wrist": (44.0, 46.5)}
    start = F[-1]
    for t in (0.45, 0.8, 1.0, 1.0, 1.0):
        q = Pose(start)
        for k in ORDER:
            (x0, y0), (x1, y1) = start[k], lie[k]
            q[k] = (x0 + (x1 - x0) * t, y0 + (y1 - y0) * t)
        F.append(q)
    return F


TAGS = {"lower_walk": lambda: lower() + walk_in(), "attack": attack, "clash_set": clash_set, "death": death}

if __name__ == "__main__":
    t = sys.argv[1]
    if t == "first":
        print(json.dumps(P().js(), separators=(",", ":")))
    elif t == "rig":
        print(json.dumps(RIG, separators=(",", ":")))
    else:
        print(json.dumps([f.js() for f in TAGS[t]()], separators=(",", ":")))
