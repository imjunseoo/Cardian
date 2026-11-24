"""Skeleton keyframes for PixelLab animate_with_skeleton_v3 (heroine, 64x48, facing east, view side).
Rig = estimate_custom_skeleton on base_c06.png (job 977b6481...). Coordinates in canvas pixels;
`dump(tag)` prints {"first": [...], "frames": [[...], ...]} as fractions.
Visual sides: near_* = back limbs (left in the image), far_* = front limbs (right, sword hand)."""
import json, math, sys, copy

W, H = 64.0, 48.0
BASE = {
    "pelvis": (32.5, 39.5), "chest": (32.8, 35.0), "neck": (32.4, 33.2), "head": (33.5, 27.5),
    "head_front": (36.1, 29.4),
    "near_shoulder": (30.5, 33.75), "near_elbow": (32.3, 36.4), "near_wrist": (35.8, 36.7),
    "far_shoulder": (34.3, 32.7), "far_elbow": (35.6, 34.8), "far_wrist": (37.2, 35.1),
    "sword_hilt": (38.5, 34.8), "sword_mid": (41.5, 32.5), "sword_tip": (44.5, 30.2),
    "near_hip": (31.5, 39.1), "near_knee": (30.1, 42.8), "near_ankle": (28.5, 45.8), "near_toe": (27.5, 47.3),
    "far_hip": (33.6, 39.1), "far_knee": (36.0, 42.7), "far_ankle": (35.6, 46.0), "far_toe": (37.5, 47.3),
    "coat_1": (28.0, 40.5), "coat_2": (25.0, 42.0), "coat_tip": (22.5, 42.5),
    "hair_1": (29.5, 28.0), "hair_2": (28.5, 31.0), "hair_tip": (27.5, 32.5),
}
ORDER = list(BASE)
ZBASE = {k: (2 if k.startswith("near") else 0 if k.startswith("far") else 1) for k in ORDER}
for k in ("sword_hilt", "sword_mid", "sword_tip"):
    ZBASE[k] = 0
SWORD_LEN = math.dist(BASE["sword_hilt"], BASE["sword_tip"])  # ~7.6px
UPPER = ["chest", "neck", "head", "head_front", "near_shoulder", "near_elbow", "near_wrist",
         "far_shoulder", "far_elbow", "far_wrist", "sword_hilt", "sword_mid", "sword_tip",
         "hair_1", "hair_2", "hair_tip"]
HEAD = ["head", "head_front", "hair_1", "hair_2", "hair_tip"]


class Pose(dict):
    def __init__(self, src=None):
        super().__init__(copy.deepcopy(src or BASE))
        self.z = dict(ZBASE)

    def mv(self, names, dx, dy):
        for n in names:
            x, y = self[n]
            self[n] = (x + dx, y + dy)
        return self

    def body(self, dx=0, dy=0, lean=0.0, crouch=0.0):
        """whole upper body + pelvis by (dx,dy); pelvis/hips lowered by crouch; lean = px the
        head moves forward relative to the pelvis (chest 0.4, neck/shoulders 0.75, head 1)."""
        self.mv(["pelvis", "near_hip", "far_hip", "coat_1"], dx, dy + crouch)
        f = {"chest": 0.4, "neck": 0.75, "near_shoulder": 0.75, "far_shoulder": 0.75}
        for n in UPPER:
            k = f.get(n, 1.0) if n not in ("near_elbow", "near_wrist", "far_elbow", "far_wrist",
                                         "sword_hilt", "sword_mid", "sword_tip") else 0.9
            x, y = self[n]
            self[n] = (x + dx + lean * k, y + dy + crouch)
        self.mv(["coat_2", "coat_tip"], dx * 0.6, (dy + crouch) * 0.8)
        return self

    def sword(self, hilt, ang, ln=None, z=None):
        ln = ln or SWORD_LEN
        a = math.radians(ang)
        hx, hy = hilt
        self["sword_hilt"] = (hx, hy)
        self["sword_mid"] = (hx + math.cos(a) * ln / 2, hy + math.sin(a) * ln / 2)
        self["sword_tip"] = (hx + math.cos(a) * ln, hy + math.sin(a) * ln)
        if z is not None:
            for k in ("sword_hilt", "sword_mid", "sword_tip", "far_wrist", "far_elbow"):
                self.z[k] = z
        return self

    def arm(self, side, elbow, wrist):
        self[f"{side}_elbow"] = elbow
        self[f"{side}_wrist"] = wrist
        return self

    def leg(self, side, knee, ankle, toe=None):
        self[f"{side}_knee"] = knee
        self[f"{side}_ankle"] = ankle
        if toe is None:
            ox, oy = BASE[f"{side}_toe"][0] - BASE[f"{side}_ankle"][0], 1.3
            toe = (ankle[0] + ox, min(47.4, ankle[1] + oy))
        self[f"{side}_toe"] = toe
        return self

    def coat(self, c2, tip):
        self["coat_2"], self["coat_tip"] = c2, tip
        return self

    def hair(self, dx, dy):
        return self.mv(["hair_2", "hair_tip"], dx, dy)

    def grip(self, hand_off=(-1.3, 0.3)):
        """put the sword hand (far_wrist) on the hilt"""
        hx, hy = self["sword_hilt"]
        self["far_wrist"] = (hx + hand_off[0], hy + hand_off[1])
        return self

    def js(self):
        out = []
        for k in ORDER:
            x, y = self[k]
            out.append({"label": k, "x": round(min(max(x / W, 0), 1), 4), "y": round(min(max(y / H, 0), 1), 4),
                        "z_index": self.z[k]})
        return out


def P():
    return Pose()


# ------------------------------------------------------------------ tags
def slash():
    F = []
    # 1 anticipation: weight back, sword drawn up over the front shoulder
    p = P().body(-1, 0, lean=-1.0, crouch=0.5)
    p.sword((35.5, 29.5), -120, z=1).grip().arm("far", (36.5, 32.0), p["far_wrist"])
    p.arm("near", (30.5, 36.5), (32.0, 37.5)).hair(0.5, 0)
    F.append(p)
    # 2 wind-up: sword cocked behind the head, back arched
    p = P().body(-1.5, -0.5, lean=-1.5, crouch=0.3)
    p.sword((33.0, 26.5), -160, z=0).grip((0.8, 0.8)).arm("far", (35.5, 29.5), p["far_wrist"])
    p.arm("near", (30.0, 36.0), (31.5, 37.5)).coat((24.5, 42.5), (22.0, 43.5))
    F.append(p)
    # 3 swing: lunging, blade sweeping over the top (smear frame)
    p = P().body(1.5, 0, lean=1.5, crouch=0.8)
    p.sword((38.5, 28.5), -60, z=3).grip().arm("far", (37.5, 31.0), p["far_wrist"])
    p.arm("near", (30.5, 36.0), (29.0, 38.0))
    p.leg("far", (38.5, 42.5), (39.0, 46.0), (41.0, 47.3)).coat((24.0, 41.5), (21.0, 41.5)).hair(-1, 0)
    F.append(p)
    # 4 IMPACT: deep lunge, arm extended, blade forward and slightly down
    p = P().body(3, 0.5, lean=2.5, crouch=1.2)
    p.sword((43.0, 35.0), 15, z=3).grip().arm("far", (40.5, 33.5), p["far_wrist"])
    p.arm("near", (31.5, 36.0), (29.0, 37.0))
    p.leg("far", (40.0, 42.5), (40.5, 46.0), (42.5, 47.3)).leg("near", (30.0, 43.2), (27.5, 46.0), (26.0, 47.4))
    p.coat((24.0, 40.5), (20.5, 40.0)).hair(-1.5, -0.5)
    F.append(p)
    # 5 follow-through: blade drops low in front
    p = P().body(3, 0.8, lean=2.0, crouch=1.4)
    p.sword((42.0, 37.5), 55, z=3).grip().arm("far", (39.5, 35.0), p["far_wrist"])
    p.arm("near", (31.5, 36.5), (29.5, 38.0))
    p.leg("far", (40.0, 42.8), (40.5, 46.0), (42.5, 47.3)).leg("near", (30.0, 43.2), (27.5, 46.0), (26.0, 47.4))
    p.coat((24.5, 41.5), (21.5, 42.0)).hair(-1, 0)
    F.append(p)
    # 6 settle
    p = P().body(2.5, 0.6, lean=1.5, crouch=1.0)
    p.sword((41.0, 37.0), 45, z=3).grip().arm("far", (38.5, 34.8), p["far_wrist"])
    p.leg("far", (39.5, 42.8), (40.0, 46.0), (42.0, 47.3)).leg("near", (30.0, 43.0), (27.8, 46.0), (26.3, 47.4))
    p.coat((25.0, 42.0), (22.5, 43.0))
    F.append(p)
    # 7 recover: stepping back, blade rising to guard
    p = P().body(1.0, 0.3, lean=0.5, crouch=0.5)
    p.sword((39.5, 35.5), -15, z=3).grip()
    p.leg("far", (37.5, 42.8), (37.5, 46.0), (39.5, 47.3))
    F.append(p)
    # 8 back to stance
    F.append(P())
    return F


TAGS = {"slash": slash}


def dump(tag):
    frames = TAGS[tag]()
    return {"first": P().js(), "frames": [f.js() for f in frames]}


if __name__ == "__main__":
    tag = sys.argv[1]
    print(json.dumps(dump(tag), separators=(",", ":")))
