#!/usr/bin/env python3
"""Builds this game's own models with the Model-Storage kit.

  python3 Tools/build_models.py <path to a Model-Storage checkout>

Writes Assets/Resources/Models/*.glb. Rig.cs animates the parts by name:
  hips torso head arm_ forearm_ leg_ shin_   posed by the clips in Moves.cs
  foot_                                      turned to stay flat on the ground
  sway_*                                     swing freely (hair, jacket tails, feelers, key chain)
Everything is modelled for a 1.8 m person facing +Z (so +X is the left side), then scaled.
"""
import math
import pathlib
import sys

STORE = pathlib.Path(sys.argv[1])
OUT = pathlib.Path(__file__).parent.parent / "Assets/Resources/Models"
sys.path[:0] = [str(STORE / "src"), str(STORE)]
from kit import *  # noqa: E402,F403
from glb import write  # noqa: E402
from creature import shrink  # noqa: E402


# shapes ---------------------------------------------------------------------------------------------------
def body(rows, n=14, k=2.5, soft=50):
    """Smooth upright shape. rows: (y, half width, half depth[, z[, x]]). k: 2 is an ellipse, more is squarer."""
    out = []
    for y, rx, rz, *at in rows:
        z, x = at[0] if at else 0, at[1] if len(at) > 1 else 0
        ring = []
        for i in range(n):
            a = math.tau * (i + .5) / n
            s, c = math.sin(a), math.cos(a)
            ring.append((x + rx * math.copysign(abs(s) ** (2 / k), s), y, z + rz * math.copysign(abs(c) ** (2 / k), c)))
        out.append(ring)
    return loft(out).smooth(soft)


def shell(rows, a0, a1, thick, n=16, k=2.5):
    """Curved plate or open garment: the part of body(rows) from angle a0 to a1 (degrees, 0 is the front, 90 the left side)."""
    def pt(row, a, grow):
        y, rx, rz, *at = row
        s, c = math.sin(math.radians(a)), math.cos(math.radians(a))
        return ((rx + grow) * math.copysign(abs(s) ** (2 / k), s), y, (at[0] if at else 0) + (rz + grow) * math.copysign(abs(c) ** (2 / k), c))
    turn = [a0 + (a1 - a0) * i / n for i in range(n + 1)]
    return flip(loft([[pt(w, a, thick) for a in turn] + [pt(w, a, 0) for a in turn[::-1]] for w in rows])).smooth(50), [pt(w, a0, thick) for w in rows]


def limb(path, r, n=10):
    return tube(path, r, n).smooth(60)


def blob(x, y, z, sub=2):
    return ico(1, sub).sc(x, y, z).smooth(80)


def lock(start, way, length, r, droop=.0, c="hair_brown", flat=.7):
    """One curved, pointed lock of hair. way = direction, droop bends the tip down (or up if negative)."""
    a, d = np.array(start, float), np.array(way, float)
    d /= np.linalg.norm(d)
    path = [a + d * length * t + np.array([0, -droop * length * t * t, 0]) for t in (0, .22, .48, .75, 1)]
    return tube(path, [r * .85, r, r * .78, r * .42, r * .03], 6).smooth(38).c(c)


def eye(iris, x=.062, y=1.625, z=.137, s=1.0):
    m = blob(.034 * s, .045 * s, .014).at(x, y, z).c("white")
    m += blob(.022 * s, .034 * s, .012).at(x - .003, y - .002, z + .008).c(iris)
    m += blob(.011 * s, .019 * s, .009).at(x - .003, y - .002, z + .0155).c("black")
    return m + blob(.006 * s, .008 * s, .006).at(x + .006, y + .013, z + .021).c("glow_white")


def fist(c):
    """Closed left hand around a front-to-back grip. Origin at its middle."""
    m = box(.082, .092, .088, .022).at(0, -.046, 0).c(c)
    for i in range(4):
        m += limb([(-.03, .03 - i * .02, .052), (.012, .032 - i * .021, .058), (.043, .03 - i * .02, .036)], .0125, 6).c(c)
    return m + limb([(-.03, .03, .01), (-.05, .008, .045), (-.022, -.008, .066)], .0155, 6).c(c)


def open_hand(c):
    m = box(.05, .085, .078, .018).at(0, -.04, 0).c(c)
    for i in range(4):
        z = .03 - i * .02
        m += limb([(0, -.035, z), (-.006, -.075, z + .002), (-.022, -.105 + abs(i - 1) * .006, z + .004)], [.0125, .012, .009], 6).c(c)
    return m + limb([(-.005, .015, .035), (-.014, -.012, .06), (-.024, -.045, .062)], [.015, .014, .01], 6).c(c)


def both(m, side):
    return m if side > 0 else m.flip("x")


# hero -----------------------------------------------------------------------------------------------------
def hero(form=False):
    """form: the outfit and closed left hand for the two-sword form."""
    o = Obj()
    cloth, trim, pipe, skin = ("white", "black", "gold", "skin1") if form else ("charcoal", "red", "lightgray", "skin1")
    hips = body([(.80, .12, .10), (.86, .165, .125), (.96, .165, .12), (1.01, .15, .105)]).c(cloth)
    hips += body([(.965, .172, .127), (.972, .177, .132), (1.0, .175, .13), (1.007, .168, .124)]).c("leather_dark")
    hips += box(.07, .05, .022, .008).at(0, .962, .128).c("gold") + box(.036, .024, .03, .004).at(0, .975, .128).c("charcoal")
    o.node("hips", hips, (0, .92, 0))

    shirt = body([(.985, .15, .1), (1.1, .14, .115), (1.25, .155, .13), (1.36, .15, .122), (1.43, .09, .078)], 18, 2.2).c(trim)
    shirt += limb([(0, 1.40, -.005), (0, 1.53, 0)], [.056, .05], 10).c(skin)
    # Open jacket: a shell round the back and sides, leaving the red shirt showing in front.
    jacket, rim = shell([(1.0, .164, .118, -.004), (1.1, .167, .123, -.004), (1.25, .192, .138, -.004), (1.36, .205, .131, -.006), (1.42, .157, .103, -.008), (1.45, .085, .075, -.01)], 24, 336, .009, 22)
    jacket = jacket.c(cloth)
    edge = limb(rim, .0125, 6).c(pipe)
    pocket = box(.07, .012, .012, .004).rz(-12).at(.142, 1.09, .108).c(pipe)
    pull = (box(.012, .045, .01, .003) + blob(.011, .011, .009, 1).at(0, 0, .005)).at(rim[0][0], rim[0][1], rim[0][2] + .014).c("gold")
    jacket += (edge + pocket + pull).mx()
    hood = limb(curve([(.1, 1.43, .075), (.15, 1.445, 0), (.12, 1.44, -.1), (0, 1.41, -.15), (-.12, 1.44, -.1), (-.15, 1.445, 0), (-.1, 1.43, .075)]), .036, 8).c(cloth)
    hood += blob(.115, .095, .05).rx(-14).at(0, 1.35, -.15).c(cloth)
    neck = limb(curve([(.052, 1.46, .035), (.045, 1.385, .105), (0, 1.345, .13), (-.045, 1.385, .105), (-.052, 1.46, .035)]), .0055, 5).c("silver")
    neck += extrude(star(4, .032, .012), .012, .003).at(0, 1.325, .136).c("gold")
    o.node("torso", shirt + jacket + hood + neck, (0, .98, 0), "hips")
    for q, n in ((1, "l"), (-1, "r")):
        tail = loft([[(.012, 1.02, -.128), (.165, 1.02, -.06), (.17, 1.02, -.075), (.014, 1.02, -.145)],
                     [(.012, .92, -.15), (.18, .92, -.075), (.187, .92, -.09), (.014, .92, -.167)],
                     [(.035, .80, -.18), (.17, .84, -.105), (.175, .84, -.12), (.037, .80, -.195)]]).smooth(40).c(cloth)
        tail = (flip(tail) + limb([(.035, .80, -.188), (.17, .84, -.112)], .009, 5).c(pipe)).at(0, 0, -.014)
        o.node(f"sway_tail_{n}", both(tail, q), (q * .08, 1.02, -.11), "torso")

    head = body([(1.478, .03, .035, .062), (1.49, .062, .062, .045), (1.525, .102, .1, .024), (1.575, .13, .127, .01), (1.64, .142, .14, 0), (1.71, .14, .14, -.006), (1.77, .115, .118, -.012), (1.81, .06, .065, -.015)], 16, 2.25, 80).c(skin)
    face = eye("blue") + limb([(.03, 1.672, .147), (.062, 1.683, .143), (.095, 1.672, .127)], [.005, .0085, .003], 5).c("hair_brown")
    face += limb([(.032, 1.655, .148), (.062, 1.668, .145), (.095, 1.652, .128)], [.003, .006, .004], 5).c("black")
    face += blob(.018, .034, .024, 1).rx(-8).at(.146, 1.61, -.012).c(skin)
    head += face.mx() + cone(.017, .04, 6).rx(62).at(0, 1.583, .133).smooth(60).c(skin)
    head += limb([(-.028, 1.536, .125), (0, 1.53, .13), (.03, 1.539, .124)], [.002, .0045, .002], 5).c("red_dark")
    cap = body([(1.60, .125, .06, -.09), (1.66, .152, .11, -.055), (1.72, .155, .137, -.03), (1.78, .132, .125, -.024), (1.83, .07, .075, -.022)], 14, 2.2, 60).c("hair_brown")
    b, h = "hair_brown", "wood_dark"
    top = Mesh()
    for x, y, z, dx, dy, dz, ln, r, dr, c in (
        (0, 1.79, .02, .1, 1, -.15, .22, .062, .1, b), (.07, 1.77, .02, .75, 1, .05, .22, .06, .3, h), (-.07, 1.77, .02, -.65, 1, -.1, .23, .062, .25, b),
        (.12, 1.71, -.01, 1, .5, .05, .2, .055, .5, b), (-.12, 1.71, -.01, -1, .55, .1, .2, .055, .5, h),
        (.125, 1.66, .035, .8, -.3, .35, .15, .042, .35, h), (-.125, 1.66, .035, -.8, -.3, .35, .15, .042, .35, b),
        # Fringe, swept to one side.
        (.09, 1.76, .1, .35, -.45, .8, .15, .042, .55, b), (.04, 1.785, .115, .1, -.35, .95, .155, .043, .65, h), (-.02, 1.79, .115, -.3, -.3, .95, .165, .045, .6, b), (-.08, 1.77, .1, -.55, -.4, .75, .165, .043, .55, b)):
        top += lock((x, y, z), (dx, dy, dz), ln, r, dr, c)
    o.node("head", head + cap + top, (0, 1.48, 0), "torso")
    back = Mesh()
    for x, y, z, dx, dy, dz, ln, r, dr, c in (
        (0, 1.77, -.09, 0, .75, -1, .27, .068, .15, b), (.08, 1.74, -.09, .6, .5, -1, .25, .062, .3, h), (-.08, 1.74, -.09, -.6, .55, -1, .25, .062, .3, b),
        (.05, 1.67, -.12, .35, .05, -1, .23, .06, .2, b), (-.05, 1.67, -.12, -.35, .05, -1, .23, .06, .2, h), (.11, 1.65, -.08, 1, .1, -.7, .19, .052, .4, b), (-.11, 1.65, -.08, -1, .1, -.7, .19, .052, .4, b),
        (.06, 1.59, -.11, .5, -.55, -.8, .16, .046, -.1, h), (-.06, 1.59, -.11, -.5, -.55, -.8, .16, .046, -.1, b), (0, 1.58, -.125, 0, -.6, -.9, .17, .048, -.1, b)):
        back += lock((x, y, z), (dx, dy, dz), ln, r, dr, c)
    o.node("sway_hair", back, (0, 1.68, -.05), "head")

    for q, n in ((1, "l"), (-1, "r")):
        x = .235
        up = limb([(x - .05, 1.385, 0), (x - .01, 1.38, 0), (x + .008, 1.3, 0), (x + .012, 1.205, 0)], [.062, .073, .07, .077], 12).c(cloth)
        up += limb([(x + .012, 1.218, 0), (x + .012, 1.198, 0)], .081, 12).c(pipe)
        up += limb([(x + .012, 1.24, 0), (x + .015, 1.11, 0)], [.046, .043], 10).c(skin) + blob(.045, .045, .045).at(x + .015, 1.11, 0).c(skin)
        lo = limb([(x + .015, 1.11, 0), (x + .017, 1.03, .004), (x + .018, .93, .014)], [.043, .046, .034], 10).c(skin)
        lo += limb([(x + .018, .955, .012), (x + .018, .905, .016)], [.045, .042], 10).c("black") + limb([(x + .018, .94, .013), (x + .018, .925, .014)], .049, 10).c("gold")
        lo += (fist("black") if q < 0 or form else open_hand("black")).at(x + .018, .855, .022)
        o.node(f"arm_{n}", both(up, q), (q * x, 1.38, 0), "torso")
        o.node(f"forearm_{n}", both(lo, q), (q * (x + .015), 1.11, 0), f"arm_{n}")

        x = .085
        th = body([(.40, .118, .122, 0, x + .018), (.415, .128, .132, 0, x + .018), (.52, .122, .127, .002, x + .014), (.70, .108, .115, 0, x + .008), (.86, .092, .108, 0, x + .002), (.92, .07, .09, 0, x)], 14, 2.3).c(cloth)
        th += body([(.402, .124, .128, 0, x + .018), (.407, .134, .138, 0, x + .018), (.437, .133, .137, 0, x + .018), (.442, .124, .128, 0, x + .018)], 14, 2.3).c(trim)
        th += box(.022, .15, .13, .008).at(x + .125, .54, -.005).c("lightgray" if form else "darkgray") + box(.026, .03, .136, .006).at(x + .127, .665, -.005).c(pipe) + blob(.008, .012, .012, 1).at(x + .143, .68, -.005).c("gold")
        th += limb([(x + .05, .60, .118), (x - .045, .50, .122)], .009, 5).c(pipe)
        sh = limb([(x + .004, .50, 0), (x + .004, .40, .002), (x + .004, .29, -.012), (x + .004, .17, 0)], [.057, .055, .058, .045], 10).c(skin)
        sh += limb([(x + .004, .26, -.009), (x + .004, .13, 0)], [.06, .056], 10).c("white") + limb([(x + .004, .262, -.009), (x + .004, .243, -.007)], .063, 10).c(trim)
        shoe = sect([(-.125, .03, .12, .1, .08), (-.095, .024, .2, .145, .11), (-.02, .024, .215, .16, .11), (.05, .024, .165, .18, .12), (.13, .024, .135, .195, .13), (.2, .026, .115, .17, .1), (.235, .035, .08, .1, .06)], .33).smooth(42).c("darkgray" if form else "amber")
        sole = sect([(-.135, 0, .032, .105), (-.1, 0, .036, .158), (.05, 0, .036, .19), (.14, 0, .036, .206), (.215, 0, .036, .178), (.25, .006, .034, .1)], .3).c("charcoal")
        toe = sect([(.135, .03, .143, .2, .13), (.205, .03, .122, .176, .104), (.243, .034, .085, .108, .064)], .33).smooth(42).c("gold" if form else "yellow")
        straps = sum(limb([(-.096 + i * .004, .06, .02 + i * .07), (-.055, .19 - i * .035, .025 + i * .07), (.055, .19 - i * .035, .025 + i * .07), (.096 - i * .004, .06, .02 + i * .07)], .0135, 6) for i in range(2)).c(cloth)
        shoe += sole + toe + straps + body([(.19, .062, .07, -.045), (.2, .073, .08, -.045), (.228, .073, .08, -.045), (.238, .062, .07, -.045)], 12, 2.2).c(cloth) + box(.03, .03, .014, .004).at(.0, .183, .035).c("gold")
        o.node(f"leg_{n}", both(th, q), (q * x, .9, 0), "hips")
        o.node(f"shin_{n}", both(sh, q), (q * (x + .004), .48, 0), f"leg_{n}")
        o.node(f"foot_{n}", both(shoe.at(x + .004, 0, 0), q), (q * (x + .004), .13, -.02), f"shin_{n}")
    return shrink(o, .92)


# enemies --------------------------------------------------------------------------------------------------
def grunt():
    """Plain small enemy: a dark, hunched, big-headed creature with glowing eyes, claws and long feelers."""
    o, k, d = Obj(), "black", "navy"
    o.node("hips", body([(.80, .06, .06), (.85, .12, .11), (.95, .135, .12), (1.02, .11, .095)]).c(k), (0, .92, 0))
    chest = body([(.97, .11, .09), (1.06, .125, .105), (1.2, .175, .135), (1.33, .185, .13), (1.41, .11, .09), (1.47, .06, .06)]).c(k)
    chest += sum(cone(.035 - i * .004, .1, 5).rx(-105).at(0, 1.36 - i * .11, -.105 - (.02 if i == 1 else 0)) for i in range(3)).c(d)
    o.node("torso", chest, (0, .98, 0), "hips")
    head = blob(.235, .215, .22).at(0, 1.65, .02).c(k)
    head += (blob(.05, .068, .03).rz(-14).at(.092, 1.655, .212).c("glow_yellow") + limb([(.03, 1.70, .225), (.09, 1.742, .205), (.16, 1.735, .165)], [.006, .016, .005], 5).c(d)).mx()
    o.node("head", head, (0, 1.46, 0), "torso")
    for q, n in ((1, "l"), (-1, "r")):
        path = curve([(.07, 1.83, 0), (.13, 2.02, -.03), (.2, 2.12, -.13), (.25, 2.06, -.25), (.24, 1.98, -.3)])
        f = limb(path, np.linspace(.038, .003, len(path)), 7).c(k)
        o.node(f"sway_feeler_{n}", both(f, q), (q * .07, 1.83, 0), "head")
        x = .21
        up = limb([(x - .06, 1.36, 0), (x, 1.36, 0), (x + .02, 1.24, 0), (x + .025, 1.1, 0)], [.055, .062, .045, .04], 9).c(k)
        lo = limb([(x + .025, 1.1, 0), (x + .03, .98, .005), (x + .03, .86, .02)], [.041, .046, .06], 9).c(k) + blob(.062, .07, .06).at(x + .03, .82, .025).c(k)
        for i in range(3):
            z = -.02 + i * .042
            lo += limb([(x + .03, .79, z), (x + .036, .71, z + .008), (x + .01, .625, z + .016)], [.026, .021, .002], 6).c(d)
        lo += limb([(x + .0, .83, .06), (x - .02, .77, .1), (x - .035, .70, .1)], [.024, .018, .002], 6).c(d)
        o.node(f"arm_{n}", both(up, q), (q * x, 1.36, 0), "torso")
        o.node(f"forearm_{n}", both(lo, q), (q * (x + .025), 1.1, 0), f"arm_{n}")
        x = .085
        o.node(f"leg_{n}", both(limb([(x, .92, 0), (x + .01, .7, .005), (x + .01, .48, 0)], [.085, .068, .048], 9).c(k), q), (q * x, .9, 0), "hips")
        o.node(f"shin_{n}", both(limb([(x + .01, .48, 0), (x + .01, .32, -.012), (x + .01, .12, 0)], [.049, .054, .042], 9).c(k), q), (q * (x + .01), .48, 0), f"leg_{n}")
        foot = sect([(-.09, 0, .1, .1, .06), (0, 0, .15, .14, .08), (.1, 0, .1, .16, .09), (.2, 0, .06, .1, .05), (.27, .03, .07, .025, .02)], .33).smooth(50).c(d)
        o.node(f"foot_{n}", both(foot.at(x + .01, 0, 0), q), (q * (x + .01), .12, 0), f"shin_{n}")
    return shrink(o, .68)


def brute():
    """Plain heavy enemy: rounded slabs of armour, huge fists, a small sunken head with one glowing slit."""
    o, k, d, s = Obj(), "slate", "charcoal", "gunmetal"
    hips = body([(.76, .14, .13), (.83, .25, .2), (.95, .27, .21), (1.03, .24, .18)], 14, 3).c(d)
    hips += body([(.96, .278, .218), (.97, .288, .228), (1.02, .284, .222), (1.03, .27, .21)], 14, 3).c(s) + box(.13, .1, .04, .015).at(0, .945, .21).c(s)
    o.node("hips", hips, (0, .92, 0))
    chest = body([(.99, .22, .17), (1.08, .29, .24, .02), (1.22, .34, .28, .03), (1.36, .37, .26, .01), (1.46, .3, .2, -.01), (1.53, .14, .12, -.01)], 16, 2.8).c(k)
    rows = [(1.17, .32, .267, .024), (1.22, .34, .28, .03), (1.36, .37, .26, .01), (1.42, .335, .232, 0)]
    plate = shell(rows, -38, 38, .03, 12, 2.8)[0].c(s) + shell([rows[0], (1.195, .33, .274, .027)], -39, 39, .04, 12, 2.8)[0].c(d)
    core = body([(1.265, .012, .02), (1.28, .022, .03), (1.38, .022, .03), (1.395, .012, .02)], 8).at(0, -.02, .325).c("glow_yellow")
    chest += plate + core + (limb([(.1, 1.34, -.24), (.13, 1.2, -.27), (.12, 1.05, -.22)], .035, 6).c(d)).mx()
    o.node("torso", chest, (0, .98, 0), "hips")
    head = body([(1.46, .08, .08, .05), (1.5, .115, .125, .045), (1.6, .125, .14, .035), (1.68, .11, .12, .025), (1.72, .05, .06, .02)], 14, 2.8).c(k)
    head += body([(1.615, .128, .143, .037), (1.63, .14, .158, .04), (1.665, .13, .145, .035), (1.675, .115, .13, .03)], 14, 2.8).c(s) + box(.17, .026, .03, .008).at(0, 1.578, .165).c("glow_yellow") + box(.19, .05, .02, .008).at(0, 1.566, .158).c("black")
    o.node("head", head, (0, 1.48, 0), "torso")
    for q, n in ((1, "l"), (-1, "r")):
        x = .40
        up = limb([(x - .12, 1.38, 0), (x, 1.38, 0), (x + .01, 1.25, 0), (x + .015, 1.11, 0)], [.1, .11, .095, .08], 10).c(k)
        up += blob(.17, .15, .17).at(x - .01, 1.41, 0).c(s) + limb([(x + .0, 1.37, 0), (x + .002, 1.345, 0)], .168, 14).c(d)
        lo = limb([(x + .015, 1.11, 0), (x + .02, 1.0, .005), (x + .02, .84, .02)], [.085, .115, .125], 10).c(s) + limb([(x + .02, .90, .015), (x + .02, .875, .016)], .135, 12).c(d)
        lo += box(.2, .19, .2, .05).at(x + .02, .64, .02).c(d) + sum(box(.046, .1, .046, .016).at(x + .02 - .072 + i * .048, .645, .13) for i in range(4)).c(k)
        lo += limb([(x - .08, .76, .06), (x - .09, .70, .12)], .034, 7).c(k)
        o.node(f"arm_{n}", both(up, q), (q * x, 1.38, 0), "torso")
        o.node(f"forearm_{n}", both(lo, q), (q * (x + .015), 1.11, 0), f"arm_{n}")
        x = .15
        o.node(f"leg_{n}", both(limb([(x, .9, 0), (x + .01, .68, .005), (x + .01, .48, 0)], [.135, .12, .095], 10).c(d), q), (q * x, .9, 0), "hips")
        sh = limb([(x + .01, .48, 0), (x + .01, .34, 0), (x + .01, .14, 0)], [.095, .12, .125], 10).c(k) + blob(.09, .085, .06).at(x + .01, .47, .08).c(s)
        o.node(f"shin_{n}", both(sh, q), (q * (x + .01), .48, 0), f"leg_{n}")
        foot = sect([(-.17, 0, .12, .2, .16), (-.08, 0, .2, .25, .18), (.08, 0, .17, .27, .2), (.2, 0, .1, .25, .18), (.25, .01, .06, .18, .14)], .25).smooth(40).c(d)
        o.node(f"foot_{n}", both(foot.at(x + .01, 0, 0), q), (q * (x + .01), .13, 0), f"shin_{n}")
    return shrink(o, 1.25)


# weapon ---------------------------------------------------------------------------------------------------
def key_sword(off=False):
    """off: the dark one for the left hand. Key-shaped blade. Origin at the grip, points up, teeth face +Z (forward when held)."""
    grip = limb([(0, -.085, 0), (0, .085, 0)], .0175, 10).c("charcoal") + sum(limb([(0, y - .004, 0), (0, y + .004, 0)], .0205, 10) for y in (-.05, -.017, .017, .05)).c("gunmetal")
    bow = curve([(0, -.095, .01), (0, -.1, .07), (0, -.04, .115), (0, .05, .108), (0, .105, .06), (0, .11, .015)])
    guard = limb(bow, .0135, 8)
    guard = guard.mz()
    guard += limb([(0, .095, 0), (0, .135, 0)], [.034, .026], 10) + limb([(0, -.105, 0), (0, -.088, 0)], [.02, .026], 10)
    shaft = limb([(0, .12, .014), (0, .87, .014)], .0125, 8) + limb([(0, .12, -.014), (0, .87, -.014)], .0125, 8)
    bands = sum(limb([(0, y, 0), (0, y + .022, 0)], .03, 10) for y in (.14, .5, .85)).c("gold")
    tip = lathe([(.0, .865), (.03, .872), (.034, .9), (.016, .925), (.02, .94), (0, .985)], 10).smooth(35).c("gold")
    # The teeth cut out a small four-pointed star.
    tooth = extrude([(.02, .84), (.2, .87), (.225, .82), (.17, .795), (.2, .755), (.17, .715), (.225, .69), (.2, .64), (.02, .67), (.02, .7), (.12, .7), (.095, .755), (.12, .81), (.02, .81)], .024, .006).ry(-90)
    o = Obj(grip + guard.c("silver" if off else "gold") + shaft.c("obsidian" if off else "steel") + bands + tip + tooth.c("glow_cyan" if off else "chrome"))
    chain = sum(torus(.0095, .003, 8, 4).rx(90).ry(90 * (i % 2)).at(0, -.118 - i * .0165, 0) for i in range(6)).c("silver")
    chain += extrude(star(4, .034, .013), .014, .004).at(0, -.245, 0).c("gold")
    return o.node("sway_chain", chain, (0, -.105, 0))


OUT.mkdir(parents=True, exist_ok=True)
for name, o in (("hero", hero()), ("hero_form", hero(True)), ("grunt", grunt()), ("brute", brute()), ("key_sword", key_sword()), ("key_sword_off", key_sword(True))):
    if not name.startswith("key"):
        o = o.shift(-o.all().lo[1])
    (OUT / f"{name}.glb").write_bytes(write(o, name))
    print(name, len(o.all().f), "triangles", (o.all().hi - o.all().lo).round(2))
