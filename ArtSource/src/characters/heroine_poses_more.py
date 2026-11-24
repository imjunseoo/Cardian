"""Keyframes for the remaining heroine tags."""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from heroine_poses_core import *


def walk_in():
    """8-frame loop, sword lowered (idle hold), contact/down/pass/up x2."""
    R = relaxed()
    G = 46.0
    # (near ankle, near knee, near toe), (far ...), body dy, near-arm wrist swing
    legs = [
        ((28.0, G), (29.6, 42.6), (26.8, 47.2), (36.2, G), (35.8, 42.5), (38.2, 47.3), 0.0, -1.5),   # contact A
        ((29.2, 45.4), (30.6, 42.8), (28.2, 46.9), (35.0, G), (35.2, 42.9), (37.0, 47.3), 0.8, -1.0),  # down
        ((32.2, 44.4), (33.4, 42.0), (33.6, 45.6), (33.2, G), (33.6, 42.8), (35.2, 47.3), 0.2, 0.0),   # pass
        ((34.8, 45.2), (35.2, 41.9), (36.6, 46.4), (30.8, G), (32.0, 42.7), (32.8, 47.3), -0.5, 1.0),  # up
        ((36.0, G), (35.6, 42.5), (38.0, 47.3), (28.2, G), (29.8, 42.6), (27.0, 47.2), 0.0, 1.5),      # contact B
        ((35.0, G), (35.1, 42.9), (37.0, 47.3), (29.4, 45.4), (30.8, 42.8), (28.4, 46.9), 0.8, 1.0),  # down
        ((33.2, G), (33.6, 42.8), (35.2, 47.3), (32.2, 44.4), (33.4, 42.0), (33.6, 45.6), 0.2, 0.0),  # pass
        ((30.8, G), (32.0, 42.7), (32.8, 47.3), (34.8, 45.2), (35.2, 41.9), (36.6, 46.4), -0.5, -1.0), # up
    ]
    F = []
    for i, (na, nk, nt, fa, fk, ft, dy, sw) in enumerate(legs):
        p = Pose(R).body(0.6, dy, lean=0.8)
        p.leg("near", nk, na, nt).leg("far", fk, fa, ft)
        p.arm("near", (30.2 + sw * 0.4, 37.0 + dy), (30.6 + sw, 39.4 + dy))
        p.coat((26.6 - abs(sw) * 0.2, 43.2 + dy * 0.5), (25.2 - (i % 4 == 2) * 0.6, 45.0 + dy * 0.5))
        p.hair(0, -0.4 if dy > 0.5 else 0.3)
        F.append(p)
    return F


def chain_thrust():
    F = []
    # 1 crouch, back hand to the hip (dagger), sword drawn back
    p = P().body(-0.5, 0, lean=-0.5, crouch=1.2)
    p.sword((35.0, 37.0), 175, z=0).grip((1.0, -0.4)).arm("far", (35.5, 35.5), p["far_wrist"])
    p.arm("near", (30.0, 37.0), (29.5, 39.5))
    F.append(p)
    # 2 throw: back arm whips forward-up, body twisting
    p = P().body(0.5, 0, lean=1.0, crouch=0.8)
    p.sword((34.0, 37.5), 175, z=0).grip((1.0, -0.4)).arm("far", (35.0, 36.0), p["far_wrist"])
    p.arm("near", (36.0, 32.0), (41.0, 30.0)).z.update({"near_elbow": 3, "near_wrist": 3})
    F.append(p)
    # 3 pulled: leaning hard forward, back leg trailing, front knee tucked
    p = P().body(2.0, -0.5, lean=2.5, crouch=0.5)
    p.sword((34.5, 37.0), 178, z=0).grip((1.0, -0.4)).arm("far", (35.5, 35.5), p["far_wrist"])
    p.arm("near", (38.5, 32.0), (43.5, 31.0)).z.update({"near_elbow": 3, "near_wrist": 3})
    p.leg("near", (29.0, 42.5), (25.5, 44.5), (24.0, 45.5)).leg("far", (38.0, 41.0), (37.5, 44.5), (39.5, 45.5))
    p.coat((23.5, 40.0), (19.5, 39.5)).hair(-1.5, -0.5)
    F.append(p)
    # 4 dash: sword cocked at the hip for the thrust
    p = P().body(3.0, -0.5, lean=2.5, crouch=0.5)
    p.sword((36.0, 36.5), 0, z=3).grip().arm("far", (35.0, 35.0), p["far_wrist"])
    p.arm("near", (37.5, 33.5), (42.5, 33.0))
    p.leg("near", (29.5, 42.5), (26.0, 45.0), (24.5, 46.0)).leg("far", (39.5, 41.5), (39.5, 45.0), (41.5, 46.0))
    p.coat((23.5, 40.0), (19.5, 39.5)).hair(-1.5, -0.5)
    F.append(p)
    # 5 IMPACT thrust: lunge, arm and blade fully forward, level
    p = P().body(4.0, 0.5, lean=3.0, crouch=1.2)
    p.sword((45.0, 35.0), 0, z=3).grip().arm("far", (41.5, 34.0), p["far_wrist"])
    p.arm("near", (32.0, 36.0), (29.0, 37.0))
    p.leg("far", (41.0, 42.5), (42.0, 46.0), (44.0, 47.3)).leg("near", (29.5, 43.3), (26.5, 46.2), (25.0, 47.4))
    p.coat((23.5, 40.5), (20.0, 40.0)).hair(-1.6, -0.4)
    F.append(p)
    # 6 hold
    p = P().body(3.8, 0.6, lean=2.6, crouch=1.3)
    p.sword((44.0, 35.5), 4, z=3).grip().arm("far", (40.8, 34.3), p["far_wrist"])
    p.leg("far", (41.0, 42.6), (42.0, 46.0), (44.0, 47.3)).leg("near", (29.5, 43.3), (26.5, 46.2), (25.0, 47.4))
    p.coat((24.0, 41.5), (21.0, 41.5))
    F.append(p)
    # 7 recover
    p = P().body(1.5, 0.3, lean=0.8, crouch=0.6)
    p.sword((40.0, 35.0), -20, z=3).grip()
    p.leg("far", (38.0, 42.7), (38.0, 46.0), (40.0, 47.3))
    F.append(p)
    F.append(P())
    return F


def arcane_slash():
    F = []
    # 1 step back, blade up vertical in front
    p = P().body(-0.8, 0, lean=-0.5, crouch=0.4)
    p.sword((38.0, 34.0), -88, z=3).grip()
    F.append(p)
    # 2 back hand touches the blade (channel)
    p = P().body(-1.0, 0, lean=-0.6, crouch=0.6)
    p.sword((38.0, 33.5), -90, z=3).grip().arm("near", (34.0, 34.0), (37.0, 30.0))
    p.z.update({"near_elbow": 2, "near_wrist": 4})
    F.append(p)
    # 3 charge held high
    p = P().body(-1.0, -0.3, lean=-0.8, crouch=0.2)
    p.sword((37.5, 31.0), -95, z=3).grip().arm("near", (34.0, 33.0), (37.0, 27.5))
    p.coat((24.5, 42.0), (22.0, 42.5)).hair(0.4, -0.3)
    F.append(p)
    # 4 wind-up: blade swung back over the shoulder
    p = P().body(-1.5, -0.3, lean=-1.5, crouch=0.4)
    p.sword((34.0, 27.0), -150, z=0).grip((0.8, 0.8)).arm("far", (36.0, 29.5), p["far_wrist"])
    p.arm("near", (30.0, 36.0), (31.5, 37.5))
    F.append(p)
    # 5 swing: lunge begins, blade over the top
    p = P().body(1.8, 0, lean=1.8, crouch=0.8)
    p.sword((39.0, 28.0), -50, z=3).grip().arm("far", (38.0, 30.5), p["far_wrist"])
    p.leg("far", (38.5, 42.5), (39.0, 46.0), (41.0, 47.3)).coat((24.0, 41.0), (21.0, 41.0)).hair(-1, 0)
    F.append(p)
    # 6 IMPACT: big diagonal cut, deep lunge, blade forward-down
    p = P().body(3.5, 0.6, lean=3.0, crouch=1.5)
    p.sword((44.0, 36.0), 28, z=3).grip().arm("far", (41.0, 33.5), p["far_wrist"])
    p.arm("near", (31.5, 36.0), (28.5, 37.0))
    p.leg("far", (40.5, 42.5), (41.5, 46.0), (43.5, 47.3)).leg("near", (29.5, 43.3), (26.0, 46.2), (24.5, 47.4))
    p.coat((23.5, 40.0), (19.5, 39.5)).hair(-1.6, -0.4)
    F.append(p)
    # 7 follow-through low
    p = P().body(3.5, 0.9, lean=2.4, crouch=1.7)
    p.sword((42.5, 39.0), 70, z=3).grip().arm("far", (40.0, 36.0), p["far_wrist"])
    p.leg("far", (40.5, 42.8), (41.5, 46.0), (43.5, 47.3)).leg("near", (29.5, 43.3), (26.0, 46.2), (24.5, 47.4))
    p.coat((24.0, 41.5), (21.0, 42.0))
    F.append(p)
    # 8 hold
    p = P().body(3.0, 0.8, lean=2.0, crouch=1.4)
    p.sword((42.0, 38.5), 62, z=3).grip()
    p.leg("far", (40.0, 42.8), (41.0, 46.0), (43.0, 47.3)).leg("near", (29.8, 43.2), (26.5, 46.1), (25.0, 47.4))
    p.coat((24.5, 42.0), (22.0, 43.0))
    F.append(p)
    # 9 recover
    p = P().body(1.2, 0.3, lean=0.6, crouch=0.5)
    p.sword((39.5, 35.5), -20, z=3).grip()
    p.leg("far", (37.5, 42.8), (37.5, 46.0), (39.5, 47.3))
    F.append(p)
    F.append(P())
    return F


def buff():
    F = []
    p = P().body(-0.3, 0, lean=-0.2, crouch=0.2)
    p.sword((38.5, 35.0), -70, z=3).grip()
    F.append(p)
    p = P().body(-0.5, 0, lean=-0.3, crouch=0.3)
    p.sword((38.5, 36.0), -90, z=3).grip().arm("near", (33.5, 36.0), (37.0, 35.0))
    F.append(p)
    p = P().body(-0.5, 0, lean=-0.3, crouch=0.3)
    p.sword((38.5, 36.0), -90, z=3).grip().arm("near", (34.0, 34.0), (37.5, 32.0)).z.update({"near_wrist": 4})
    F.append(p)
    p = P().body(-0.5, -0.2, lean=-0.4, crouch=0.1)
    p.sword((38.5, 36.0), -90, z=3).grip().arm("near", (34.0, 32.5), (37.5, 29.0)).z.update({"near_wrist": 4})
    p.hair(0.3, -0.3)
    F.append(p)
    p = P().body(-0.5, -0.2, lean=-0.4, crouch=0.1)
    p.sword((38.5, 36.0), -92, z=3).grip().arm("near", (32.0, 36.0), (32.0, 38.5))
    F.append(p)
    p = P().body(-0.2, 0, lean=0, crouch=0)
    p.sword((38.5, 35.0), -55, z=3).grip()
    F.append(p)
    return F


def guard():
    F = []
    for t, crouch, ang, hilt, nw in [(0.4, 0.8, -25, (38.0, 34.5), (36.0, 35.5)),
                                     (0.8, 1.4, -15, (37.5, 34.0), (36.5, 33.0)),
                                     (1.0, 1.8, -12, (37.0, 33.5), (37.5, 32.5)),
                                     (1.0, 1.8, -12, (37.0, 33.5), (37.5, 32.5))]:
        p = P().body(-0.8 * t, 0, lean=-0.8 * t, crouch=crouch)
        p.sword(hilt, ang, ln=9.0, z=3).grip()
        p.arm("near", (33.5, 35.0), nw).z.update({"near_elbow": 3, "near_wrist": 4})
        p.leg("near", (29.5, 43.2), (28.0, 46.0), (26.6, 47.4)).leg("far", (37.0, 42.8), (37.0, 46.0), (39.0, 47.3))
        F.append(p)
    return F


def potion():
    R = relaxed()
    F = []
    for nw, ne, dy, look in [((30.6, 40.0), (30.0, 37.0), 0.0, 0.0),
                             ((33.5, 35.5), (31.0, 37.0), 0.0, 0.0),
                             ((35.5, 31.0), (32.0, 34.5), -0.2, -0.6),
                             ((35.8, 30.2), (32.2, 34.0), -0.2, -1.0),
                             ((33.5, 35.5), (31.0, 37.0), 0.0, -0.2),
                             ((30.6, 39.4), (30.4, 36.8), 0.0, 0.0)]:
        p = Pose(R).body(0, dy, lean=look)
        p.arm("near", ne, nw).z.update({"near_elbow": 3, "near_wrist": 4})
        F.append(p)
    return F


def death():
    F = []
    # 1 staggered back
    p = P().body(-2.0, 0.3, lean=-2.5, crouch=0.8)
    p.sword((36.5, 37.0), 35, z=3).grip().arm("near", (29.0, 35.5), (27.0, 37.5)).hair(1.0, -0.3)
    F.append(p)
    # 2 knees buckle, sword drooping
    p = P().body(-1.5, 0.8, lean=-0.5, crouch=2.5)
    p.sword((36.5, 39.5), 70, z=3).grip()
    p.leg("near", (29.0, 43.5), (28.5, 46.2), (27.0, 47.4)).leg("far", (37.0, 43.0), (35.5, 46.2), (37.5, 47.4))
    F.append(p)
    # 3 on her knees, sword point on the ground
    p = P().body(-1.0, 1.0, lean=1.0, crouch=5.5)
    p.sword((37.5, 40.5), 80, z=3).grip()
    p.leg("near", (29.5, 46.0), (25.5, 46.5), (23.5, 47.0)).leg("far", (36.0, 44.0), (35.5, 46.5), (37.5, 47.4))
    p.coat((26.0, 45.5), (23.5, 46.5)).hair(0, 0.5)
    F.append(p)
    # 4 kneeling, sword slips out of the hand
    p = P().body(-1.0, 1.2, lean=2.0, crouch=5.8)
    p.sword((39.5, 45.0), 5, z=1).arm("far", (36.0, 40.0), (37.5, 42.5))
    p.leg("near", (29.5, 46.0), (25.5, 46.5), (23.5, 47.0)).leg("far", (36.0, 44.0), (35.5, 46.5), (37.5, 47.4))
    p.coat((26.0, 45.5), (23.5, 46.8)).hair(0.5, 1.0)
    F.append(p)
    # 5 torso falls forward
    p = P()
    pts = {"pelvis": (31.0, 43.5), "chest": (34.5, 42.0), "neck": (36.5, 41.5), "head": (39.5, 40.5),
           "head_front": (41.0, 42.5), "near_shoulder": (35.0, 41.0), "near_elbow": (37.5, 43.5),
           "near_wrist": (39.5, 45.5), "far_shoulder": (36.5, 42.0), "far_elbow": (38.5, 44.0),
           "far_wrist": (40.5, 45.8), "near_hip": (30.5, 43.5), "near_knee": (28.0, 46.0), "near_ankle": (24.0, 46.5),
           "near_toe": (22.5, 47.0), "far_hip": (31.5, 43.8), "far_knee": (33.0, 46.2), "far_ankle": (29.0, 46.8),
           "far_toe": (27.5, 47.3), "coat_1": (29.0, 44.0), "coat_2": (26.5, 45.5), "coat_tip": (24.0, 46.5),
           "hair_1": (38.0, 39.5), "hair_2": (40.5, 40.0), "hair_tip": (42.0, 41.0)}
    p.update(pts); p.sword((42.0, 46.0), 2, z=0)
    F.append(p)
    # 6-8 lying down (prone, facing right), settling
    for k, dy in enumerate([0.6, 1.0, 1.0]):
        q = Pose(p)
        lie = {"pelvis": (29.0, 45.5), "chest": (33.0, 45.3), "neck": (35.5, 45.3), "head": (38.5, 44.5),
               "head_front": (40.0, 46.0), "near_shoulder": (34.0, 44.8), "near_elbow": (37.0, 46.2),
               "near_wrist": (40.0, 46.6), "far_shoulder": (35.0, 45.5), "far_elbow": (37.5, 46.6),
               "far_wrist": (40.5, 46.8), "near_hip": (28.5, 45.3), "near_knee": (24.5, 46.0),
               "near_ankle": (20.5, 46.3), "near_toe": (19.0, 47.0), "far_hip": (29.5, 45.7), "far_knee": (25.5, 46.5),
               "far_ankle": (21.5, 46.8), "far_toe": (20.0, 47.3), "coat_1": (27.5, 44.8), "coat_2": (24.0, 45.0),
               "coat_tip": (21.0, 45.5), "hair_1": (37.0, 43.5), "hair_2": (39.5, 43.8), "hair_tip": (41.5, 44.5)}
        for kk, (x, y) in lie.items():
            x0, y0 = pts[kk]
            f = (k + 1) / 3 if k < 2 else 1.0
            q[kk] = (x0 + (x - x0) * min(1.0, 0.6 + 0.4 * f), y0 + (y - y0) * min(1.0, 0.6 + 0.4 * f))
        q.sword((42.5, 46.5), 0, z=0)
        F.append(q)
    return F


def victory():
    F = []
    # 1 flick the blade down-forward
    p = P().body(0.5, 0.2, lean=0.5, crouch=0.6)
    p.sword((40.0, 37.5), 55, z=3).grip()
    F.append(p)
    # 2 snap back up (shake off)
    p = P().body(0, 0, lean=0, crouch=0.3)
    p.sword((39.0, 35.0), -10, z=3).grip()
    F.append(p)
    # 3 bring it in front, upright
    p = P().body(-0.3, 0, lean=-0.2, crouch=0)
    p.sword((37.5, 34.5), -80, z=3).grip()
    F.append(p)
    # 4-6 rest it on the shoulder, stand easy
    for k in range(3):
        p = Pose(relaxed()).body(0, -0.2 * (k == 1), lean=-0.3)
        p.sword((34.5, 31.5), -150 + k * 2, z=0).grip((0.8, 0.8)).arm("far", (35.8, 34.5), p["far_wrist"])
        p.arm("near", (30.5, 36.8), (31.0, 39.2))
        F.append(p)
    return F


TAGS.update({"walk_in": walk_in, "chain_thrust": chain_thrust, "arcane_slash": arcane_slash,
             "buff": buff, "guard": guard, "potion": potion, "death": death, "victory": victory,
             "buff_guard": lambda: buff() + guard(), "potion_victory": lambda: potion() + victory()})

if __name__ == "__main__":
    print(json.dumps(dump(sys.argv[1]), separators=(",", ":")))


def chain_pull():
    """chain_pull (main session 2026-11-24, 3-frame loop): yanked forward by the chain — back hand
    stretched forward gripping the chain, body leaning hard, feet off the ground (3-4 px), coat and
    hair streaming back, sword cocked low at the hip ready for the thrust."""
    F = []
    for dy, na, nk, nt, fa, fk, ft, ct, hb in [
        (-3.0, (24.5, 41.5), (29.0, 40.5), (22.5, 42.5), (33.5, 42.5), (37.0, 39.5), (35.5, 43.5), (18.0, 36.0), (0, 0)),
        (-3.6, (25.5, 42.2), (29.4, 40.6), (23.5, 43.0), (34.5, 43.2), (37.4, 39.8), (36.5, 44.0), (17.4, 37.0), (-0.4, 0.5)),
        (-3.2, (24.0, 41.0), (28.8, 40.2), (22.0, 42.0), (33.0, 42.0), (37.6, 39.2), (35.0, 43.0), (18.6, 35.4), (0.3, -0.4)),
    ]:
        p = P().body(2.0, dy, lean=4.0, crouch=0)
        p.arm("near", (41.0, 31.5 + dy + 3), (46.0, 30.5 + dy + 3)).z.update({"near_elbow": 3, "near_wrist": 4})
        p.sword((36.0, 37.0 + dy + 3), 4, z=3).grip().arm("far", (34.8, 35.6 + dy + 3), p["far_wrist"])
        p.leg("near", nk, na, nt).leg("far", fk, fa, ft)
        p["coat_1"] = (29.0, 37.5 + dy + 3); p["coat_2"] = (23.5, 36.8 + dy + 3); p["coat_tip"] = ct
        p.hair(-2.0 + hb[0], -1.0 + hb[1])
        F.append(p)
    return F


TAGS.update({"chain_pull": chain_pull})


# ------------------------------------------------------------------ arcane v2 (main 2026-11-24)
# user: "마력베기와 같이 강력한 공격카드는 모션을 개별로 만들어". In place (no dash):
# arcane_charge = low crouch, sword pulled back behind the body at the waist (magic gathers, FX);
# arcane_slash  = step deep, big HORIZONTAL sweep from behind -> arm fully forward (release of the
# crescent wave, FX), hold, recover. Silhouette vs slash: low body, back-low wind-up, free arm
# flung back on the release (T shape), blade level at chest-low height.
def _charge_pose(cdy=0.0, coat=((24.5, 41.2), (21.0, 39.8)), hair=(-1.0, -1.4)):
    p = P().body(0.0, cdy, lean=1.5, crouch=2.0)
    p.sword((29.8, 39.8 + cdy), 192, z=0).grip((1.0, -0.4)).arm("far", (33.0, 37.6 + cdy), p["far_wrist"])
    p.arm("near", (35.0, 37.8 + cdy), (38.0, 38.6 + cdy)).z.update({"near_elbow": 3, "near_wrist": 3})
    p.leg("far", (36.8, 43.3), (37.4, 46.3), (39.3, 47.3)).leg("near", (28.5, 43.4), (25.4, 46.2), (24.0, 47.4))
    p.coat(*coat).hair(*hair)
    return p


def arcane_charge():
    return [
        _charge_pose(0.0, ((24.5, 41.2), (21.0, 39.8)), (-1.0, -1.4)),
        _charge_pose(0.2, ((24.3, 40.6), (20.6, 38.8)), (-1.3, -1.9)),
        _charge_pose(0.3, ((24.6, 41.0), (21.2, 39.2)), (-0.8, -1.7)),
        _charge_pose(0.1, ((24.4, 41.6), (20.8, 40.4)), (-1.2, -1.2)),
    ]


def arcane_slash2():
    F = []
    # 1 launch (from the charge): rise a little, front foot lifts to step, blade still behind
    p = P().body(1.0, 0, lean=2.0, crouch=1.8)
    p.sword((30.8, 39.4), 186, z=0).grip((1.0, -0.4)).arm("far", (34.0, 37.2), p["far_wrist"])
    p.arm("near", (36.5, 37.0), (39.5, 37.4)).z.update({"near_elbow": 3, "near_wrist": 3})
    p.leg("far", (38.8, 42.2), (40.0, 45.2), (42.0, 46.2)).leg("near", (29.0, 43.4), (25.8, 46.2), (24.4, 47.4))
    p.coat((24.0, 40.5), (20.5, 39.5)).hair(-1.4, -1.0)
    F.append(p)
    # 2 drag: front foot lands deep, hips turn, hilt whips to the front hip, blade trailing level behind
    p = P().body(2.5, 0.4, lean=2.6, crouch=2.3)
    p.sword((35.2, 39.0), 180, z=0).grip((1.0, -0.3)).arm("far", (37.0, 37.0), p["far_wrist"])
    p.arm("near", (32.0, 37.6), (29.6, 38.2))
    p.leg("far", (40.6, 42.8), (41.8, 46.1), (43.8, 47.3)).leg("near", (29.6, 44.0), (26.4, 46.3), (25.0, 47.4))
    p.coat((23.5, 40.2), (19.8, 39.2)).hair(-1.6, -0.6)
    F.append(p)
    # 3 sweep: blade comes round through the front (foreshortened), arm half out
    p = P().body(3.2, 0.6, lean=3.0, crouch=2.4)
    p.sword((40.6, 37.6), 150, ln=4.5, z=3).grip((0.6, -0.8)).arm("far", (39.6, 36.6), p["far_wrist"])
    p.arm("near", (31.4, 36.8), (28.6, 36.4))
    p.leg("far", (41.2, 42.9), (42.4, 46.2), (44.4, 47.3)).leg("near", (30.6, 44.2), (27.6, 46.4), (26.2, 47.4))
    p.coat((23.5, 40.0), (19.5, 38.8)).hair(-1.8, -0.4)
    F.append(p)
    # 4 RELEASE: arm fully forward at chest-low height, blade level (slightly rising), free arm
    # flung back, deepest lunge -> the crescent wave leaves the blade here
    p = P().body(3.5, 0.6, lean=3.5, crouch=2.4)
    p.sword((46.0, 36.0), -6, z=3).grip().arm("far", (42.8, 35.9), p["far_wrist"])
    p.arm("near", (31.6, 35.6), (28.6, 34.6))
    p.leg("far", (41.8, 42.8), (42.6, 46.2), (44.6, 47.3)).leg("near", (31.8, 44.2), (28.5, 46.3), (27.0, 47.4))
    p.coat((23.0, 39.6), (18.8, 38.2)).hair(-2.0, -0.6)
    F.append(p)
    # 5-6 hold the extended pose (coat and hair settle)
    for k, (c2, ct, hb) in enumerate([((23.4, 40.4), (19.4, 39.6), (-1.6, -0.2)),
                                      ((23.8, 41.0), (20.2, 40.6), (-1.2, 0.0))]):
        p = P().body(3.5, 0.6 + 0.1 * k, lean=3.4, crouch=2.4)
        p.sword((45.8, 36.1 + 0.1 * k), -4 + 2 * k, z=3).grip().arm("far", (42.7, 36.0 + 0.1 * k), p["far_wrist"])
        p.arm("near", (31.6, 35.8 + 0.2 * k), (28.8, 35.2 + 0.4 * k))
        p.leg("far", (41.8, 42.8), (42.6, 46.2), (44.6, 47.3)).leg("near", (31.8, 44.2), (28.5, 46.3), (27.0, 47.4))
        p.coat(c2, ct).hair(*hb)
        F.append(p)
    # 7 recover: rise, pull the front foot back, blade lowers in front
    p = P().body(2.0, 0.3, lean=1.4, crouch=1.2)
    p.sword((41.5, 36.0), 10, z=3).grip().arm("far", (39.0, 35.2), p["far_wrist"])
    p.arm("near", (30.6, 36.6), (30.2, 38.6))
    p.leg("far", (39.2, 42.7), (39.4, 46.0), (41.4, 47.3)).leg("near", (30.4, 43.4), (28.2, 46.2), (26.8, 47.4))
    p.coat((24.5, 41.8), (21.6, 42.2))
    F.append(p)
    # 8 near stance
    p = P().body(0.8, 0.1, lean=0.5, crouch=0.4)
    p.sword((39.2, 35.0), -25, z=3).grip()
    p.leg("far", (37.0, 42.7), (36.6, 46.0), (38.5, 47.3))
    F.append(p)
    F.append(P())  # 9 stance
    return F


TAGS.update({"arcane_charge": arcane_charge, "arcane_slash2": arcane_slash2,
             "arcane_v2": lambda: arcane_charge() + arcane_slash2()})
