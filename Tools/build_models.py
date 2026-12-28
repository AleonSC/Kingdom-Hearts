#!/usr/bin/env python3
"""Builds this game's own models with the Model-Storage kit.

  python3 Tools/build_models.py <path to a Model-Storage checkout>

Writes Assets/Resources/Models/*.glb. Part names (hips, torso, arm_l, ...) are what Rig.cs animates.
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
from packs.characters import human, vestm  # noqa: E402


def swept_hair(c):
    """Big spikes swept back and to the sides."""
    top = dome(.15, 9, 3, .16).at(0, 1.665, -.012) + box(.28, .14, .13, .03).at(0, 1.55, -.085)
    for a, b, r, h in ((-20, 0, .07, .2), (-60, 0, .075, .24), (-95, 0, .07, .22), (-35, 45, .07, .22), (-35, -45, .07, .22),
                       (-75, 55, .065, .22), (-75, -55, .065, .22), (0, 75, .055, .17), (0, -75, .055, .17), (-115, 35, .06, .18), (-115, -35, .06, .18)):
        top += cone(r, h, 5).at(0, .1, 0).rx(a).rz(b).at(0, 1.68, -.02)
    for x, lean in ((-.07, 14), (0, -6), (.07, -16)):  # fringe
        top += cone(.045, .13, 4).rx(158).rz(lean).at(x, 1.80, .115)
    return top.c(c)


def hero():
    jacket = vestm("charcoal").sc(1.03, 1, 1.03)
    front = box(.1, .4, .03, .008).at(0, 1.0, .125).c("red")
    collar = torus(.105, .035, 9, 5).at(0, 1.44, -.01).c("charcoal")
    chain = box(.03, .05, .015).at(0, 1.33, .15).c("gold")
    cuff = pipe(.062, .045, .07, 8).at(.25, .86, .015).c("gold")
    shoe = sect([(-.09, 0, .15, .15), (.05, 0, .17, .16), (.17, 0, .15, .16), (.23, .0, .08, .1)], .3).at(.09, 0, 0).c("amber")
    strap = box(.18, .035, .06).at(.09, .09, .04).c("charcoal")
    shorts = tube([(.09, .92, 0), (.1, .7, .0), (.1, .42, .0)], [.1, .115, .125], 7).c("charcoal")
    hem = pipe(.13, .1, .035, 7).at(.1, .41, 0).c("red")
    return shrink(human(skin="skin1", shirt="charcoal", pants="charcoal", shoes="amber", style="bald", sleeves=.5, gloves="black", belt="red",
                        head=swept_hair("hair_brown"), torso=jacket + front + collar + chain, arm=cuff, leg=shoe + strap + shorts + hem, hs=1.1), .92)


def grunt():
    """Plain small enemy: a blank dark figure with two glowing eyes."""
    eyes = ico(.036, 1).sc(1, 1.2, .5).at(.06, 1.63, .14).mx().c("glow_yellow")
    feelers = tube([(.05, 1.78, 0), (.12, 1.95, -.03), (.2, 1.97, -.14)], [.03, .02, .004], 5).mx().c("black")
    k = "black"
    return shrink(human(skin=k, shirt=k, pants=k, shoes=k, gloves=k, style="bald", face=False, hs=1.35, head=ico(.21, 1).at(0, 1.64, 0).c(k) + eyes.at(0, 0, .06) + feelers), .68)


def brute():
    """Plain heavy enemy: wide, pale, slow."""
    k = "slate" if "slate" in COLOURS else "darkgray"
    eyes = box(.2, .03, .03).at(0, 1.6, .13).c("glow_yellow")
    fists = box(.17, .2, .19, .04).at(.27, .68, .02).c("charcoal")
    return shrink(human(skin=k, shirt=k, pants="charcoal", shoes="charcoal", gloves="charcoal", style="bald", face=False, fat=1.75, wide=1.15, head=eyes, arm=fists), 1.25)


def key_sword():
    """Key-shaped blade. Origin at the grip, points up, teeth face +Z (forward when held)."""
    grip = cyl(.019, .17, 8).at(0, -.085, 0).c("charcoal")
    guard = sum(pipe(.13, .105, .028, 14).rx(90).ry(90).sc(1, 1, .8).at(-.014, .02, 0) for _ in (0,)).c("gold")
    shaft = cyl(.021, .74, 8).at(0, .12, 0).c("steel") + cyl(.034, .05, 8).at(0, .12, 0).c("gold") + cyl(.03, .035, 8).at(0, .85, 0).c("gold")
    teeth = (box(.026, .035, .2).at(0, .83, .1) + box(.026, .035, .2).at(0, .66, .1) + box(.026, .2, .035).at(0, .665, .19) + box(.026, .035, .13).at(0, .745, .07)).c("steel")
    chain = tube([(0, -.09, 0), (0, -.15, -.03), (0, -.21, -.02)], .006, 4).c("steel") + ico(.026, 1).at(0, -.23, -.02).c("gold")
    return Obj(grip + guard + shaft + teeth + chain)


import palette  # noqa: E402
COLOURS = {e[0] for e in palette._ALL}
OUT.mkdir(parents=True, exist_ok=True)
for f in (hero, grunt, brute, key_sword):
    o = f()
    if f is not key_sword:
        o = o.shift(-o.all().lo[1])
    o.anims.clear()  # Rig.cs poses the parts in code
    for label, part in [("body", o.body)] + [(n[0], n[1]) for n in o.nodes]:
        assert not part or part.volume() > 0, f"{f.__name__}: {label} is inside out"
    (OUT / f"{f.__name__}.glb").write_bytes(write(o, f.__name__))
    print(f.__name__, len(o.all().f), "triangles", (o.all().hi - o.all().lo).round(2))
