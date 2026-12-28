using UnityEngine;

/// <summary>One attack. Times are seconds from its start.</summary>
public class Move
{
    public string name, clip;
    public float time;             // whole length
    public float hitFrom, hitTo;   // when the blade hurts
    public float next;             // earliest start of the next attack in the combo
    public float damage;
    public float reach = 1.3f, radius = 1.7f;
    public float push = 3, lift;   // knockback away and up, metres per second
    public float stop = .045f;     // hit-stop
    public float chase = 5;        // how far it slides to reach the target
    public bool finisher;
    public bool slam;              // drives airborne enemies into the ground
}

/// <summary>How a body stands, walks and runs. Idle loops over 0 to 1; walk and run hold one step, 0 to .5, starting as the left foot lands.</summary>
public class Gait
{
    public string idle, walk, run;
    public float idleRate = .6f, walkRate = 1.2f, runRate = 2.3f;   // loops per second
    public float lean = 1;
    public bool armed;
    public Vector3 wrist;        // how the weapon is held at rest

    public static readonly Gait Hero = new Gait
    {
        armed = true, wrist = new Vector3(96, 0, 0),
        idle = @"0 hips 0,16,0 torso 10,12,0 head -8,-24,0 arm_l -20,0,-24 forearm_l -64,0,0 arm_r 16,0,26 forearm_r -40,0,0 leg_l -30,-12,-6 shin_l 38,0,0 leg_r 10,14,9 shin_r 34,0,0;
            .5 hips 0,16,0 torso 14,14,0 head -11,-26,0 arm_l -16,0,-29 forearm_l -58,0,0 arm_r 20,0,31 forearm_r -34,0,0 leg_l -37,-12,-6 shin_l 52,0,0 leg_r 5,14,9 shin_r 48,0,0",
        walk = @"0 hips 0,6,0 torso 4,-10,0 arm_l 24,0,-10 forearm_l -18,0,0 arm_r -20,0,10 forearm_r -30,0,0 leg_l -26,0,0 shin_l 6,0,0 leg_r 20,0,0 shin_r 22,0,0;
            .12 hips 0,3,2 torso 5,-5,-2 arm_l 14,0,-10 forearm_l -20,0,0 arm_r -12,0,10 forearm_r -28,0,0 leg_l -15,0,0 shin_l 16,0,0 leg_r 10,0,0 shin_r 50,0,0;
            .28 torso 4,0,0 arm_l 0,0,-9 forearm_l -24,0,0 arm_r 2,0,9 forearm_r -24,0,0 leg_l 3,0,0 shin_l 5,0,0 leg_r -20,0,0 shin_r 48,0,0;
            .4 hips 0,-4,0 torso 4,6,0 arm_l -12,0,-9 forearm_l -28,0,0 arm_r 14,0,9 forearm_r -20,0,0 leg_l 14,0,0 shin_l 8,0,0 leg_r -28,0,0 shin_r 22,0,0",
        run = @"0 hips 4,12,0 torso 12,-24,0 head -12,12,0 arm_l 48,0,-14 forearm_l -74,0,0 arm_r -46,0,12 forearm_r -84,0,0 leg_l -44,0,0 shin_l 16,0,0 leg_r 26,0,0 shin_r 62,0,0;
            .1 hips 6,8,4 torso 15,-16,-5 head -15,8,0 arm_l 36,0,-15 forearm_l -80,0,0 arm_r -34,0,13 forearm_r -80,0,0 leg_l -30,0,0 shin_l 42,0,0 leg_r 10,0,0 shin_r 104,0,0 up 0,-.04,0;
            .25 hips 4,0,3 torso 13,0,-3 head -12,0,0 arm_l -2,0,-15 forearm_l -88,0,0 arm_r 4,0,15 forearm_r -78,0,0 leg_l 6,0,0 shin_l 24,0,0 leg_r -34,0,0 shin_r 112,0,0;
            .39 hips 4,-9,0 torso 10,18,0 head -10,-9,0 arm_l -38,0,-13 forearm_l -88,0,0 arm_r 38,0,15 forearm_r -72,0,0 leg_l 32,0,0 shin_l 14,0,0 leg_r -62,0,0 shin_r 78,0,0 foot_l 30,0,0 up 0,.05,0"
    };

    public static readonly Gait Grunt = new Gait
    {
        idleRate = .9f, walkRate = 1.5f, runRate = 2.5f,
        idle = @"0 torso 30,6,3 head -26,0,-6 arm_l -34,0,-16 forearm_l -30,0,0 arm_r -28,0,14 forearm_r -36,0,0 leg_l -48,-10,-8 shin_l 70,0,0 leg_r -30,12,10 shin_r 66,0,0;
            .5 torso 36,-6,-3 head -34,0,6 arm_l -42,0,-22 forearm_l -20,0,0 arm_r -38,0,22 forearm_r -24,0,0 leg_l -56,-10,-8 shin_l 84,0,0 leg_r -38,12,10 shin_r 80,0,0",
        walk = @"0 hips 0,10,0 torso 32,-16,0 head -28,6,4 arm_l -10,0,-14 forearm_l -28,0,0 arm_r -52,0,14 forearm_r -24,0,0 leg_l -58,0,0 shin_l 44,0,0 leg_r 2,0,0 shin_r 54,0,0;
            .12 hips 0,6,4 torso 36,-8,-5 head -32,3,3 arm_l -18,0,-16 forearm_l -30,0,0 arm_r -46,0,16 forearm_r -28,0,0 leg_l -48,0,0 shin_l 62,0,0 leg_r -10,0,0 shin_r 86,0,0;
            .3 torso 32,2,-2 head -28,0,-1 arm_l -36,0,-15 forearm_l -28,0,0 arm_r -28,0,15 forearm_r -30,0,0 leg_l -22,0,0 shin_l 52,0,0 leg_r -52,0,0 shin_r 92,0,0;
            .42 hips 0,-7,0 torso 31,12,0 head -27,-4,-3 arm_l -48,0,-14 forearm_l -24,0,0 arm_r -14,0,14 forearm_r -28,0,0 leg_l -4,0,0 shin_l 50,0,0 leg_r -64,0,0 shin_r 66,0,0",
        run = @"0 hips 4,14,0 torso 40,-20,0 head -40,6,0 arm_l 34,0,-34 forearm_l -20,0,0 arm_r 14,0,30 forearm_r -30,0,0 leg_l -62,0,0 shin_l 32,0,0 leg_r 22,0,0 shin_r 58,0,0;
            .1 hips 6,8,5 torso 46,-12,-6 head -46,4,0 arm_l 30,0,-38 forearm_l -26,0,0 arm_r 20,0,34 forearm_r -26,0,0 leg_l -50,0,0 shin_l 62,0,0 leg_r 4,0,0 shin_r 106,0,0;
            .25 hips 4,0,2 torso 42,0,-3 head -42,0,0 arm_l 24,0,-34 forearm_l -30,0,0 arm_r 28,0,34 forearm_r -24,0,0 leg_l -12,0,0 shin_l 40,0,0 leg_r -50,0,0 shin_r 108,0,0;
            .39 hips 4,-10,0 torso 38,14,0 head -38,-4,0 arm_l 18,0,-30 forearm_l -30,0,0 arm_r 34,0,34 forearm_r -20,0,0 leg_l 24,0,0 shin_l 26,0,0 leg_r -76,0,0 shin_r 74,0,0 foot_l 28,0,0 up 0,.05,0"
    };

    public static readonly Gait Brute = new Gait
    {
        idleRate = .35f, walkRate = .75f, runRate = 1.05f, lean = .4f,
        idle = @"0 torso 10,0,0 head -8,0,0 arm_l -10,0,-14 forearm_l -26,0,0 arm_r -10,0,14 forearm_r -26,0,0 leg_l -14,-12,-6 shin_l 20,0,0 leg_r -6,12,6 shin_r 18,0,0;
            .5 torso 15,0,0 head -12,0,0 arm_l -6,0,-20 forearm_l -32,0,0 arm_r -6,0,20 forearm_r -32,0,0 leg_l -19,-12,-6 shin_l 30,0,0 leg_r -11,12,6 shin_r 28,0,0",
        walk = @"0 hips 0,12,0 torso 12,-20,4 head -8,8,-3 arm_l 24,0,-16 forearm_l -26,0,0 arm_r -30,0,16 forearm_r -40,0,0 leg_l -30,-6,-3 shin_l 12,0,0 leg_r 16,6,3 shin_r 22,0,0;
            .1 hips 0,9,4 torso 18,-15,-7 head -13,6,3 arm_l 20,0,-19 forearm_l -34,0,0 arm_r -26,0,19 forearm_r -34,0,0 leg_l -24,-6,-3 shin_l 28,0,0 leg_r 8,6,3 shin_r 40,0,0;
            .28 torso 12,0,-9 head -8,0,5 arm_l 0,0,-16 forearm_l -32,0,0 arm_r -4,0,16 forearm_r -32,0,0 leg_l -4,-6,-3 shin_l 16,0,0 leg_r -24,6,6 shin_r 56,0,0;
            .42 hips 0,-8,0 torso 11,14,-4 head -7,-5,2 arm_l -20,0,-15 forearm_l -38,0,0 arm_r 16,0,15 forearm_r -28,0,0 leg_l 10,-6,-3 shin_l 16,0,0 leg_r -36,6,3 shin_r 34,0,0",
        run = @"0 hips 0,14,0 torso 18,-24,4 head -14,10,-3 arm_l 34,0,-18 forearm_l -36,0,0 arm_r -40,0,18 forearm_r -50,0,0 leg_l -38,-4,-3 shin_l 14,0,0 leg_r 20,4,3 shin_r 30,0,0;
            .1 hips 0,10,5 torso 25,-17,-8 head -20,7,3 arm_l 28,0,-22 forearm_l -44,0,0 arm_r -34,0,22 forearm_r -44,0,0 leg_l -30,-4,-3 shin_l 36,0,0 leg_r 10,4,3 shin_r 56,0,0;
            .28 torso 18,0,-10 head -14,0,5 arm_l 0,0,-18 forearm_l -42,0,0 arm_r -4,0,18 forearm_r -42,0,0 leg_l -4,-4,-3 shin_l 20,0,0 leg_r -32,4,6 shin_r 70,0,0;
            .42 hips 0,-10,0 torso 16,17,-4 head -12,-6,2 arm_l -28,0,-17 forearm_l -48,0,0 arm_r 24,0,17 forearm_r -38,0,0 leg_l 14,-4,-3 shin_l 16,0,0 leg_r -46,4,3 shin_r 42,0,0"
    };
}

public static class Moves
{
    // Ground combo ---------------------------------------------------------------------------------------------
    static readonly Move Slash1 = new Move
    {
        name = "slash1", time = .46f, hitFrom = .11f, hitTo = .2f, next = .27f, damage = 10,
        clip = @"0 torso 0,20,0 arm_r 0,20,70 forearm_r -40,0,0;
            .09 torso 6,55,0 head 0,-40,0 arm_r 0,45,100 forearm_r -45,0,0 wrist 150,0,0 arm_l -50,0,-20 forearm_l -50,0,0 leg_l -30,0,0 shin_l 25,0,0 leg_r 22,0,0 shin_r 12,0,0 up 0,-.07,0;
            .2 torso 12,-50,0 head 0,35,0 arm_r 0,-85,82 forearm_r -8,0,0 wrist 165,0,0 arm_l 35,0,-35 forearm_l -40,0,0 leg_l -42,0,0 shin_l 38,0,0 leg_r 32,0,0 shin_r 12,0,0 up 0,-.12,0;
            .3 torso 12,-58,0 head 0,40,0 arm_r 0,-105,78 forearm_r -15,0,0 wrist 165,0,0 arm_l 35,0,-35 forearm_l -40,0,0 leg_l -42,0,0 shin_l 38,0,0 leg_r 32,0,0 shin_r 12,0,0 up 0,-.12,0;
            .46 torso 4,-15,0 arm_r 0,-40,45 forearm_r -40,0,0 leg_l -16,0,0 shin_l 20,0,0 leg_r 12,0,0 shin_r 14,0,0 up 0,-.04,0"
    };
    static readonly Move Slash2 = new Move
    {
        name = "slash2", time = .46f, hitFrom = .1f, hitTo = .19f, next = .27f, damage = 10,
        clip = @"0 torso 12,-58,0 head 0,40,0 arm_r 0,-105,78 forearm_r -30,0,0 wrist 165,0,0 leg_l -42,0,0 shin_l 38,0,0 leg_r 32,0,0 shin_r 12,0,0 up 0,-.12,0;
            .08 torso 10,-62,0 head 0,45,0 arm_r 0,-125,65 forearm_r -40,0,0 wrist 150,0,0 leg_l -20,0,0 shin_l 25,0,0 leg_r 10,0,0 shin_r 20,0,0 up 0,-.07,0;
            .19 torso 4,48,0 head 0,-35,0 arm_r 0,30,112 forearm_r -5,0,0 wrist 165,0,0 arm_l -40,0,-45 forearm_l -30,0,0 leg_r -40,0,0 shin_r 36,0,0 leg_l 30,0,0 shin_l 12,0,0 up 0,-.11,0;
            .3 torso 2,56,0 head 0,-40,0 arm_r 0,42,118 forearm_r -10,0,0 wrist 160,0,0 arm_l -40,0,-45 forearm_l -30,0,0 leg_r -40,0,0 shin_r 36,0,0 leg_l 30,0,0 shin_l 12,0,0 up 0,-.11,0;
            .46 torso 4,16,0 arm_r 0,10,50 forearm_r -40,0,0 leg_r -14,0,0 shin_r 20,0,0 leg_l 10,0,0 shin_l 14,0,0 up 0,-.04,0"
    };
    static readonly Move Slash3 = new Move
    {
        name = "slash3", time = .5f, hitFrom = .12f, hitTo = .28f, next = .34f, damage = 11, radius = 2, push = 2.5f, lift = 4.5f,
        clip = @"0 torso 2,56,0 arm_r 0,42,100 forearm_r -20,0,0 wrist 160,0,0 up 0,-.08,0;
            .08 root 0,30,0 torso 14,40,0 arm_r 0,40,80 forearm_r -20,0,0 wrist 165,0,0 arm_l -30,0,-40 leg_l -30,0,0 shin_l 50,0,0 leg_r 16,0,0 shin_r 30,0,0 up 0,-.18,0;
            .3 root 0,-330,0 torso 0,-20,0 arm_r 0,-30,105 forearm_r -5,0,0 wrist 170,0,0 arm_l 0,0,-80 forearm_l -20,0,0 leg_l -24,0,0 shin_l 20,0,0 leg_r 26,0,0 shin_r 20,0,0 up 0,-.05,0;
            .36 root 0,-360,0 torso 0,-30,0 arm_r 0,-40,105 forearm_r -5,0,0 wrist 170,0,0 arm_l 0,0,-70 forearm_l -20,0,0 leg_l -24,0,0 shin_l 20,0,0 leg_r 26,0,0 shin_r 20,0,0 up 0,-.05,0;
            .5 root 0,-360,0 torso 4,0,0 arm_r 0,0,40 forearm_r -40,0,0 leg_l -16,0,0 shin_l 20,0,0 leg_r 12,0,0 shin_r 14,0,0 up 0,-.04,0"
    };
    static readonly Move GroundFinish = new Move
    {
        name = "finisher", time = .85f, hitFrom = .3f, hitTo = .42f, next = .66f, damage = 26, reach = 1.6f, radius = 2.5f, push = 11, lift = 7, stop = .13f, chase = 6, finisher = true,
        clip = @"0 torso 0,20,0 arm_r -40,0,40 forearm_r -40,0,0 up 0,-.1,0;
            .22 root -8,0,0 torso -22,18,0 head 14,0,0 arm_r -188,0,10 forearm_r -35,0,0 wrist 120,0,0 arm_l -165,0,-14 forearm_l -40,0,0 leg_l -50,0,0 shin_l 70,0,0 leg_r 24,0,0 shin_r 55,0,0 up 0,.42,0;
            .28 root -4,0,0 torso -24,18,0 head 14,0,0 arm_r -195,0,10 forearm_r -35,0,0 wrist 120,0,0 arm_l -170,0,-14 forearm_l -40,0,0 leg_l -50,0,0 shin_l 70,0,0 leg_r 24,0,0 shin_r 55,0,0 up 0,.4,0;
            .38 root 10,0,0 torso 42,-14,0 head -30,0,0 arm_r -98,0,-6 forearm_r -6,0,0 wrist 165,0,0 arm_l 40,0,-40 forearm_l -20,0,0 leg_l -72,0,0 shin_l 74,0,0 leg_r 34,0,0 shin_r 20,0,0 up 0,-.3,0;
            .62 root 10,0,0 torso 44,-14,0 head -30,0,0 arm_r -96,0,-6 forearm_r -6,0,0 wrist 165,0,0 arm_l 40,0,-40 forearm_l -20,0,0 leg_l -72,0,0 shin_l 74,0,0 leg_r 34,0,0 shin_r 20,0,0 up 0,-.3,0;
            .85 torso 6,0,0 arm_r 0,0,20 forearm_r -30,0,0 leg_l -16,0,0 shin_l 20,0,0 leg_r 12,0,0 shin_r 14,0,0 up 0,-.04,0"
    };

    // Air combo ------------------------------------------------------------------------------------------------
    const string Tuck = " leg_l -62,0,0 shin_l 80,0,0 leg_r -12,0,0 shin_r 60,0,0";
    static readonly Move Air1 = new Move
    {
        name = "air1", time = .42f, hitFrom = .09f, hitTo = .18f, next = .25f, damage = 9, lift = 3.2f, push = 1.5f, chase = 7,
        clip = "0 torso 0,40,0 arm_r 0,30,90 forearm_r -40,0,0" + Tuck +
               ";.08 root 0,20,-14 torso 4,50,0 arm_r 0,45,120 forearm_r -40,0,0 wrist 150,0,0 arm_l -60,0,-20" + Tuck +
               ";.19 root 6,-20,10 torso 12,-46,0 head 0,30,0 arm_r 0,-90,72 forearm_r -5,0,0 wrist 165,0,0 arm_l 30,0,-60" + Tuck +
               ";.28 root 6,-24,10 torso 12,-54,0 head 0,34,0 arm_r 0,-108,66 forearm_r -12,0,0 wrist 165,0,0 arm_l 30,0,-60" + Tuck +
               ";.42 torso 4,-10,0 arm_r 0,-20,50 forearm_r -30,0,0 arm_l 0,0,-40 leg_l -40,0,0 shin_l 55,0,0 leg_r -5,0,0 shin_r 40,0,0"
    };
    static readonly Move Air2 = new Move
    {
        name = "air2", time = .42f, hitFrom = .09f, hitTo = .18f, next = .25f, damage = 9, lift = 3.2f, push = 1.5f, chase = 7,
        clip = "0 torso 12,-54,0 arm_r 0,-108,66 forearm_r -30,0,0 wrist 165,0,0" + Tuck +
               ";.08 root 0,-24,10 torso 8,-60,0 arm_r 0,-122,50 forearm_r -40,0,0 wrist 150,0,0 arm_l 20,0,-50" + Tuck +
               ";.19 root -4,24,-12 torso 0,46,0 head 0,-30,0 arm_r 0,30,128 forearm_r -5,0,0 wrist 165,0,0 arm_l -50,0,-50" + Tuck +
               ";.28 root -4,28,-12 torso 0,54,0 head 0,-34,0 arm_r 0,40,134 forearm_r -10,0,0 wrist 165,0,0 arm_l -50,0,-50" + Tuck +
               ";.42 torso 4,10,0 arm_r 0,10,60 forearm_r -30,0,0 arm_l 0,0,-40 leg_l -40,0,0 shin_l 55,0,0 leg_r -5,0,0 shin_r 40,0,0"
    };
    static readonly Move Air3 = new Move
    {
        name = "air3", time = .48f, hitFrom = .09f, hitTo = .28f, next = .33f, damage = 10, radius = 2, lift = 4, push = 1.5f, chase = 7,
        clip = "0 torso 0,30,0 arm_r -90,0,30 forearm_r -30,0,0" + Tuck +
               ";.06 root -20,0,0 torso -10,0,0 arm_r -170,0,15 forearm_r -20,0,0 wrist 150,0,0 arm_l -60,0,-40" + Tuck +
               ";.3 root 345,0,0 torso 24,0,0 arm_r -95,0,5 forearm_r -5,0,0 wrist 165,0,0 arm_l 20,0,-50 leg_l -80,0,0 shin_l 100,0,0 leg_r -60,0,0 shin_r 100,0,0" +
               ";.36 root 360,0,0 torso 24,0,0 arm_r -80,0,5 forearm_r -5,0,0 wrist 165,0,0 arm_l 20,0,-50" + Tuck +
               ";.48 root 360,0,0 torso 4,0,0 arm_r -20,0,40 forearm_r -30,0,0 arm_l 0,0,-40 leg_l -40,0,0 shin_l 55,0,0 leg_r -5,0,0 shin_r 40,0,0"
    };
    static readonly Move AirFinish = new Move
    {
        name = "airfinisher", time = .78f, hitFrom = .27f, hitTo = .42f, next = .6f, damage = 24, reach = 1.2f, radius = 2.4f, push = 9, lift = 3, stop = .12f, chase = 8, finisher = true, slam = true,
        clip = "0 torso 0,20,0 arm_r -90,0,30" + Tuck +
               ";.2 root -25,0,0 torso -26,0,0 head 16,0,0 arm_r -195,0,8 forearm_r -40,0,0 wrist 120,0,0 arm_l -180,0,-10 forearm_l -40,0,0 leg_l 10,0,0 shin_l 95,0,0 leg_r 20,0,0 shin_r 95,0,0" +
               ";.26 root -28,0,0 torso -28,0,0 head 16,0,0 arm_r -200,0,8 forearm_r -40,0,0 wrist 120,0,0 arm_l -185,0,-10 forearm_l -40,0,0 leg_l 10,0,0 shin_l 95,0,0 leg_r 20,0,0 shin_r 95,0,0" +
               ";.38 root 45,0,0 torso 36,0,0 head -30,0,0 arm_r -60,0,0 forearm_r -5,0,0 wrist 165,0,0 arm_l 30,0,-40 leg_l -70,0,0 shin_l 60,0,0 leg_r -20,0,0 shin_r 40,0,0" +
               ";.56 root 40,0,0 torso 36,0,0 head -30,0,0 arm_r -52,0,0 forearm_r -5,0,0 wrist 165,0,0 arm_l 30,0,-40 leg_l -70,0,0 shin_l 60,0,0 leg_r -20,0,0 shin_r 40,0,0" +
               ";.78 torso 4,0,0 arm_r -20,0,40 forearm_r -30,0,0 arm_l 0,0,-40 leg_l -40,0,0 shin_l 55,0,0 leg_r -5,0,0 shin_r 40,0,0"
    };

    public static readonly Move[] Ground = { Slash1, Slash2, Slash3, GroundFinish };
    public static readonly Move[] Air = { Air1, Air2, Air3, AirFinish };

    /// <summary>Opener when the target is far: a long sliding thrust.</summary>
    public static readonly Move Lunge = new Move
    {
        name = "lunge", time = .55f, hitFrom = .2f, hitTo = .31f, next = .36f, damage = 12, reach = 1.5f, chase = 9, push = 4,
        clip = @"0 torso 10,30,0 arm_r 20,0,20 forearm_r -70,0,0 up 0,-.1,0;
            .12 root 14,0,0 torso 16,50,0 head -20,-40,0 arm_r 45,0,14 forearm_r -95,0,0 wrist 100,0,0 arm_l -80,0,-10 leg_l -70,0,0 shin_l 70,0,0 leg_r 40,0,0 shin_r 20,0,0 up 0,-.2,0;
            .24 root 16,0,0 torso 22,-45,0 head -28,38,0 arm_r -95,-4,8 forearm_r -4,0,0 wrist 172,0,0 arm_l 50,0,-30 forearm_l -10,0,0 leg_l -78,0,0 shin_l 74,0,0 leg_r 46,0,0 shin_r 8,0,0 up 0,-.28,0;
            .38 root 14,0,0 torso 20,-45,0 head -26,38,0 arm_r -92,-4,8 forearm_r -4,0,0 wrist 172,0,0 arm_l 50,0,-30 forearm_l -10,0,0 leg_l -74,0,0 shin_l 72,0,0 leg_r 44,0,0 shin_r 8,0,0 up 0,-.26,0;
            .55 torso 4,-10,0 arm_r -20,0,20 forearm_r -40,0,0 leg_l -16,0,0 shin_l 20,0,0 leg_r 12,0,0 shin_r 14,0,0 up 0,-.04,0"
    };

    /// <summary>From the ground at an airborne target: leaps up to it and carries on into the air combo.</summary>
    public static readonly Move Rise = new Move
    {
        name = "rise", time = .5f, hitFrom = .16f, hitTo = .3f, next = .34f, damage = 10, radius = 2, lift = 5.5f, push = 1, chase = 9,
        clip = "0 torso 24,20,0 arm_r 30,0,20 forearm_r -20,0,0 leg_l -50,0,0 shin_l 80,0,0 leg_r -30,0,0 shin_r 70,0,0 up 0,-.25,0" +
               ";.12 torso 20,30,0 arm_r 40,0,15 forearm_r -10,0,0 wrist 165,0,0 arm_l -30,0,-20 leg_l -20,0,0 shin_l 40,0,0 leg_r 10,0,0 shin_r 30,0,0" +
               ";.28 root -10,-30,0 torso -16,-20,0 head -10,0,0 arm_r -165,0,10 forearm_r -5,0,0 wrist 165,0,0 arm_l 30,0,-40 leg_l -60,0,0 shin_l 85,0,0 leg_r 16,0,0 shin_r 20,0,0" +
               ";.5 torso 0,0,0 arm_r -40,0,50 forearm_r -30,0,0 arm_l 0,0,-50 leg_l -40,0,0 shin_l 55,0,0 leg_r -5,0,0 shin_r 40,0,0"
    };

    /// <summary>Attack right after a successful guard: a wide spin that throws everyone back.</summary>
    public static readonly Move Counter = new Move
    {
        name = "counter", time = .7f, hitFrom = .1f, hitTo = .36f, next = .5f, damage = 22, reach = 0, radius = 3.6f, push = 10, lift = 6, stop = .11f, chase = 2, finisher = true,
        clip = @"0 torso 10,60,0 arm_r 0,40,90 forearm_r -40,0,0 wrist 160,0,0 up 0,-.2,0;
            .08 root 0,30,0 torso 14,60,0 arm_r 0,40,88 forearm_r -10,0,0 wrist 170,0,0 arm_l -40,0,-50 leg_l -45,0,0 shin_l 70,0,0 leg_r 30,0,0 shin_r 50,0,0 up 0,-.3,0;
            .4 root 0,-700,0 torso 6,-20,0 arm_r 0,-10,95 forearm_r 0,0,0 wrist 172,0,0 arm_l 0,0,-85 leg_l -36,0,0 shin_l 40,0,0 leg_r 34,0,0 shin_r 26,0,0 up 0,-.18,0;
            .5 root 0,-720,0 torso 6,-30,0 arm_r 0,-20,95 forearm_r 0,0,0 wrist 172,0,0 arm_l 0,0,-80 leg_l -36,0,0 shin_l 40,0,0 leg_r 34,0,0 shin_r 26,0,0 up 0,-.18,0;
            .7 root 0,-720,0 torso 4,0,0 arm_r 0,0,30 forearm_r -30,0,0 leg_l -16,0,0 shin_l 20,0,0 leg_r 12,0,0 shin_r 14,0,0 up 0,-.04,0"
    };

    /// <summary>Ends a form: a leap and a slam that hits the whole area.</summary>
    public static readonly Move FormFinish = new Move
    {
        name = "formfinish", time = 1.15f, hitFrom = .6f, hitTo = .72f, next = 1, damage = 90, reach = 0, radius = 8, push = 14, lift = 9, stop = .22f, chase = 3, finisher = true,
        clip = "0 torso 20,0,0 arm_r 20,0,20 leg_l -60,0,0 shin_l 90,0,0 leg_r -50,0,0 shin_r 90,0,0 up 0,-.3,0" +
               ";.35 root 0,-360,0 torso -20,0,0 arm_r -190,0,8 forearm_r -20,0,0 wrist 150,0,0 arm_l -185,0,-10 forearm_l -20,0,0 leg_l -20,0,0 shin_l 90,0,0 leg_r 10,0,0 shin_r 70,0,0 up 0,2.4,0" +
               ";.54 root -10,-360,0 torso -28,0,0 arm_r -200,0,8 forearm_r -30,0,0 wrist 130,0,0 arm_l -190,0,-10 forearm_l -30,0,0 leg_l 10,0,0 shin_l 95,0,0 leg_r 20,0,0 shin_r 95,0,0 up 0,2.5,0" +
               ";.62 root 12,-360,0 torso 44,0,0 head -30,0,0 arm_r -100,0,-4 forearm_r -5,0,0 wrist 165,0,0 arm_l -40,0,-20 leg_l -76,0,0 shin_l 78,0,0 leg_r 36,0,0 shin_r 22,0,0 up 0,-.32,0" +
               ";.95 root 12,-360,0 torso 44,0,0 head -30,0,0 arm_r -100,0,-4 forearm_r -5,0,0 wrist 165,0,0 arm_l -40,0,-20 leg_l -76,0,0 shin_l 78,0,0 leg_r 36,0,0 shin_r 22,0,0 up 0,-.32,0" +
               ";1.15 root 0,-360,0 torso 4,0,0 arm_r 0,0,20 forearm_r -30,0,0 leg_l -16,0,0 shin_l 20,0,0 leg_r 12,0,0 shin_r 14,0,0 up 0,-.04,0"
    };

    // Poses that are not attacks -------------------------------------------------------------------------------
    public const string Jump = @"0 torso 10,0,0 arm_l 30,0,-30 arm_r 30,0,30 leg_l -50,0,0 shin_l 80,0,0 leg_r -40,0,0 shin_r 80,0,0 up 0,-.15,0;
        .12 root -6,0,0 torso -6,0,0 arm_l -130,0,-30 forearm_l -20,0,0 arm_r -40,0,70 forearm_r -10,0,0 leg_l -58,0,0 shin_l 75,0,0 leg_r 16,0,0 shin_r 25,0,0;
        .4 torso 0,0,0 arm_l -70,0,-60 forearm_l -20,0,0 arm_r -20,0,75 forearm_r -10,0,0 leg_l -50,0,0 shin_l 70,0,0 leg_r 10,0,0 shin_r 35,0,0";
    public const string DoubleJump = @"0 root 0,0,0 leg_l -80,0,0 shin_l 110,0,0 leg_r -80,0,0 shin_r 110,0,0 torso 20,0,0;
        .38 root 360,0,0 torso 20,0,0 arm_l 0,0,-50 arm_r 0,0,60 leg_l -90,0,0 shin_l 115,0,0 leg_r -85,0,0 shin_r 115,0,0;
        .5 root 360,0,0 arm_l -40,0,-70 arm_r -20,0,75 leg_l -40,0,0 shin_l 60,0,0 leg_r 5,0,0 shin_r 35,0,0";
    public const string Fall = "0 torso 8,0,0 head 10,0,0 arm_l -20,0,-95 forearm_l -30,0,0 arm_r -10,0,85 forearm_r -20,0,0 leg_l -36,0,0 shin_l 45,0,0 leg_r 6,0,0 shin_r 40,0,0";
    public const string Glide = "0 root 58,0,0 head -45,0,0 arm_l 0,0,-85 arm_r 0,0,85 wrist 100,0,0 leg_l 8,0,-5 shin_l 14,0,0 leg_r 16,0,5 shin_r 22,0,0";
    public const string Roll = @"0 torso 30,0,0 leg_l -60,0,0 shin_l 90,0,0 leg_r -60,0,0 shin_r 90,0,0 up 0,-.3,0;
        .34 root 340,0,0 torso 50,0,0 head 30,0,0 arm_l -60,0,-10 forearm_l -90,0,0 arm_r -50,0,20 forearm_r -70,0,0 leg_l -115,0,0 shin_l 130,0,0 leg_r -110,0,0 shin_r 130,0,0 up 0,-.42,0;
        .48 root 360,0,0 torso 20,0,0 arm_r 10,0,20 forearm_r -30,0,0 leg_l -50,0,0 shin_l 60,0,0 leg_r 20,0,0 shin_r 40,0,0 up 0,-.16,0";
    public const string AirDash = "0 root 72,0,0 head -50,0,0 arm_l 50,0,-14 arm_r 50,0,14 wrist 160,0,0 leg_l 10,0,0 shin_l 12,0,0 leg_r 26,0,0 shin_r 30,0,0";
    public const string Guard = "0 torso 10,24,0 head 0,-20,0 arm_r -92,-52,0 forearm_r -25,0,0 wrist 92,0,60 arm_l -80,20,0 forearm_l -50,0,0 leg_l -34,0,0 shin_l 40,0,0 leg_r 26,0,0 shin_r 24,0,0 up 0,-.12,0";
    public const string Aim = "0 torso 6,-30,0 head 0,28,0 arm_l -92,10,0 forearm_l -4,0,0 arm_r 40,0,40 forearm_r -40,0,0 leg_l -26,0,0 shin_l 28,0,0 leg_r 22,0,0 shin_r 18,0,0 up 0,-.08,0";
    public const string Cast = @"0 torso 0,30,0 arm_r -40,0,30 forearm_r -90,0,0;
        .12 torso -8,34,0 head 0,-20,0 arm_r -150,0,20 forearm_r -40,0,0 wrist 150,0,0 arm_l -30,0,-30 leg_l -20,0,0 shin_l 24,0,0 leg_r 16,0,0 shin_r 16,0,0;
        .2 torso 12,-34,0 head 0,26,0 arm_r -92,-6,4 forearm_r -4,0,0 wrist 172,0,0 arm_l 30,0,-40 leg_l -34,0,0 shin_l 34,0,0 leg_r 26,0,0 shin_r 12,0,0 up 0,-.08,0;
        .42 torso 10,-30,0 head 0,22,0 arm_r -86,-6,4 forearm_r -8,0,0 wrist 172,0,0 arm_l 30,0,-40 leg_l -34,0,0 shin_l 34,0,0 leg_r 26,0,0 shin_r 12,0,0 up 0,-.08,0";
    public const string CastUp = @"0 torso 10,0,0 arm_r -30,0,20 forearm_r -60,0,0;
        .16 torso -8,0,0 head -24,0,0 arm_r -178,0,6 forearm_r -4,0,0 wrist 172,0,0 arm_l 10,0,-40 leg_l -14,0,0 shin_l 14,0,0 leg_r 12,0,0 shin_r 8,0,0;
        .5 torso -8,0,0 head -24,0,0 arm_r -178,0,6 forearm_r -4,0,0 wrist 172,0,0 arm_l 10,0,-40 leg_l -14,0,0 shin_l 14,0,0 leg_r 12,0,0 shin_r 8,0,0";
    public const string Hurt = @"0 root -10,0,0 torso -20,0,0 head -20,0,0 arm_l -60,0,-60 arm_r -60,0,60 leg_l -40,0,0 shin_l 30,0,0 leg_r -20,0,0 shin_r 40,0,0;
        .15 root -22,0,0 torso -16,0,0 head 20,0,0 arm_l -90,0,-50 forearm_l -20,0,0 arm_r -90,0,50 forearm_r -20,0,0 leg_l -55,0,0 shin_l 40,0,0 leg_r -30,0,0 shin_r 45,0,0;
        .45 torso 24,0,0 head 10,0,0 arm_l -10,0,-20 arm_r -10,0,20 leg_l -30,0,0 shin_l 40,0,0 leg_r 10,0,0 shin_r 30,0,0 up 0,-.12,0";
    public const string Dead = @"0 torso -20,0,0 arm_l -60,0,-60 arm_r -60,0,60;
        .5 root -40,0,0 torso -10,0,0 arm_l -60,0,-70 arm_r -60,0,70 leg_l -40,0,0 shin_l 60,0,0 leg_r -30,0,0 shin_r 60,0,0 up 0,-.4,0;
        .8 root -90,0,0 arm_l 0,0,-80 arm_r 0,0,80 leg_l 0,0,-8 leg_r 0,0,8 up 0,-.78,0";

    // Enemies ---------------------------------------------------------------------------------------------------
    public const string ClawReady = "0 torso 26,30,0 head -20,-20,0 arm_r -20,40,120 forearm_r -40,0,0 arm_l 20,0,-40 forearm_l -40,0,0 leg_l -50,0,0 shin_l 80,0,0 leg_r -10,0,0 shin_r 60,0,0 up 0,-.2,0";
    public const string Claw = @"0 torso 26,30,0 arm_r -20,40,120 leg_l -50,0,0 shin_l 80,0,0 leg_r -10,0,0 shin_r 60,0,0;
        .12 root 14,0,0 torso 20,-50,0 head 0,30,0 arm_r -20,-90,80 arm_l 40,0,-40 leg_l -60,0,0 shin_l 50,0,0 leg_r 40,0,0 shin_r 20,0,0;
        .4 root 8,0,0 torso 24,-50,0 head 0,30,0 arm_r -20,-95,70 arm_l 40,0,-40 leg_l -50,0,0 shin_l 50,0,0 leg_r 30,0,0 shin_r 30,0,0 up 0,-.08,0";
    public const string SmashReady = "0 root -6,0,0 torso -22,0,0 head 14,0,0 arm_l -185,0,-14 forearm_l -30,0,0 arm_r -185,0,14 forearm_r -30,0,0 leg_l -20,0,-6 shin_l 24,0,0 leg_r 14,0,6 shin_r 14,0,0 up 0,-.05,0";
    public const string Smash = @"0 torso -22,0,0 arm_l -185,0,-14 arm_r -185,0,14;
        .12 root 10,0,0 torso 58,0,0 head -30,0,0 arm_l -62,0,-4 arm_r -62,0,4 leg_l -60,0,-8 shin_l 76,0,0 leg_r -40,0,8 shin_r 80,0,0 up 0,-.4,0;
        .7 root 10,0,0 torso 58,0,0 head -30,0,0 arm_l -60,0,-4 arm_r -60,0,4 leg_l -60,0,-8 shin_l 76,0,0 leg_r -40,0,8 shin_r 80,0,0 up 0,-.4,0";
    public const string Flinch = @"0 torso -10,0,0;
        .07 root -12,0,0 torso -26,16,0 head -24,0,0 arm_l -40,0,-50 arm_r -40,0,50 leg_l -30,0,0 shin_l 30,0,0 leg_r 10,0,0 shin_r 20,0,0;
        .4 torso 10,0,0 head 10,0,0 arm_l 0,0,-20 arm_r 0,0,20 leg_l -16,0,0 shin_l 24,0,0 leg_r 8,0,0 shin_r 20,0,0 up 0,-.05,0";
    public const string Launched = @"0 root -20,0,0 torso -20,0,0 arm_l -80,0,-50 arm_r -80,0,50;
        .16 root -62,0,0 torso -24,0,0 head -26,0,0 arm_l -130,0,-60 forearm_l -10,0,0 arm_r -110,0,64 forearm_r -30,0,0 leg_l -62,0,0 shin_l 30,0,0 leg_r -34,0,0 shin_r 56,0,0;
        .6 root -84,14,6 torso -12,8,0 head -14,0,0 arm_l -96,0,-74 forearm_l -30,0,0 arm_r -124,0,56 forearm_r -14,0,0 leg_l -36,0,0 shin_l 56,0,0 leg_r -56,0,0 shin_r 34,0,0;
        1.3 root -104,20,10 torso -18,0,0 head -20,0,0 arm_l -120,0,-60 forearm_l -14,0,0 arm_r -100,0,72 forearm_r -30,0,0 leg_l -58,0,0 shin_l 36,0,0 leg_r -34,0,0 shin_r 60,0,0";
    /// <summary>Hits the floor, bounces, lies there, then rolls up onto its feet.</summary>
    public const string Down = @"0 root -90,0,0 torso 10,0,0 arm_l -30,0,-70 arm_r -30,0,70 leg_l -30,0,-8 shin_l 30,0,0 leg_r -14,0,8 shin_r 20,0,0 up 0,-.5,0;
        .1 root -84,0,0 torso -6,0,0 head -14,0,0 arm_l -50,0,-80 arm_r -50,0,80 leg_l -44,0,-8 shin_l 30,0,0 leg_r -30,0,8 shin_r 26,0,0 up 0,-.36,0;
        .2 root -90,0,0 arm_l 0,0,-76 arm_r 0,0,76 leg_l -10,0,-8 shin_l 14,0,0 leg_r 0,0,8 shin_r 6,0,0 up 0,-.5,0;
        .4 root -88,0,0 head 14,0,0 arm_l 10,0,-60 arm_r 10,0,60 leg_l -30,0,-8 shin_l 50,0,0 leg_r -16,0,8 shin_r 36,0,0 up 0,-.49,0;
        .56 root -38,0,0 torso 40,0,0 head 10,0,0 arm_l 30,0,-40 forearm_l -20,0,0 arm_r 30,0,40 forearm_r -20,0,0 leg_l -96,0,-10 shin_l 110,0,0 leg_r -80,0,10 shin_r 106,0,0 up 0,-.34,0;
        .72 torso 40,0,0 head -26,0,0 arm_l -30,0,-24 forearm_l -30,0,0 arm_r -30,0,24 forearm_r -30,0,0 leg_l -70,0,-8 shin_l 100,0,0 leg_r -52,0,8 shin_r 96,0,0 up 0,-.16,0";
}
