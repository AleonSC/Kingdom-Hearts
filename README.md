# Kingdom-Hearts

A plain arena for testing Kingdom Hearts 3 style movement and combat. Unity **6000.7.1f1** (6.7 LTS), URP.

**Play:** open this folder in Unity Hub, open `Assets/Scenes/Arena.unity`, press Play. The first open downloads packages, so it takes a few minutes.

| Action | Keyboard + mouse | Gamepad |
| --- | --- | --- |
| Move / camera | WASD / mouse | Sticks |
| Attack (3 hits + finisher, ground and air) | Left click | A / Cross |
| Jump, double jump, hold to glide | Space | B / Circle |
| Roll (moving), guard (still), air dash (in air) | Shift | X / Square |
| Counter | Attack right after a guard | same |
| Cancel any attack or spell | Shift | X / Square |
| Lock on / switch target | Tab / wheel | RB, R1 / D-pad |
| Airstep: slow time, warp to an enemy | Hold right click + attack | RT, R2 + attack |
| Fire, Blizzard, Thunder, Cure | 1 2 3 4 | LB, L1 + face button |
| Form change, then form finisher (full gold gauge) | E | Y / Triangle |
| In the form: blink (moving or in air), 360° barrier (still, hold to keep it up) | Shift | X / Square |
| Restart / hide help | R / H | Start / Select |

## Change things

| What | Where |
| --- | --- |
| Speed, jump height, HP, MP | Top of `Assets/Scripts/Player.cs` |
| Two-sword form: moves | `Moves.Form` in `Assets/Scripts/Moves.cs` |
| Attack timing, damage, knockback, poses | `Assets/Scripts/Moves.cs` |
| Idle, walk and run | `Gait` at the top of `Assets/Scripts/Moves.cs` |
| Swing of hair, jacket, feelers, key chain | `AddSways` in `Assets/Scripts/Rig.cs` |
| Enemy stats | `Grunt` and `Brute` in `Assets/Scripts/Enemy.cs` |
| Wave size | `Game` object in the scene |
| Models | `Tools/build_models.py`, built with the kit from the Model-Storage repo |
