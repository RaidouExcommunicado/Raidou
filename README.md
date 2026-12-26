# Raidou
Projek Dahsyat


Projek tergempar, seakan-akan Little Nightmare dengan feature yg lebih mantap dan kasar mengalah perbualan orang Melaka

## Getting started

1. Install Unity **6000.3.7f1** through Unity Hub.
2. Open this folder as a project.
3. Open `Assets/_Project/Scenes/MainMenu.unity` and press Play.

## Controls

The movement and controls are modelled on Little Nightmares 2.

| Action | Keyboard and mouse | Xbox controller |
|---|---|---|
| Move | WASD | Left stick |
| Run | Left Shift | X |
| Jump | Space | A |
| Sneak | Left Ctrl or C (hold) | LT or LB |
| Slide | Sneak while running | Sneak while running |
| Grab | Left mouse (hold) | RT or RB |
| Throw a carried object | Jump while holding it | Jump while holding it |
| Open or close the bag | Tab or I | Y |
| Put the flashlight away | Right mouse or E | B |
| Aim the flashlight | Move the mouse, or arrow keys | Right stick |

Holding grab does the thing in front of you:

- **Ledge:** jump and hold grab to hang. Push toward it, up, or jump to pull yourself up. Let go to drop.
- **Railing or climbable wall:** climb in any direction.
- **Lever or switch:** pull it.
- **Item, such as a battery:** put it in the bag.
- **Small object:** carry it. A thrown object makes a noise that enemies walk toward.
- **Heavy object:** push and pull it.

Enemies nearby do not notice a sneaking player unless they see them. Falling into a pit puts the player back on the last safe spot.

Once the mouse has moved, the flashlight points toward it and the player turns to face that way, so they can walk one way while lighting another. Put the mouse on an enemy to aim straight at it. Running and grabbing turn the player back to where they are going. The flashlight is put away while climbing, dragging or carrying.

When playing inside Unity, click the Game view first, and turn off the keyboard button in its toolbar. Otherwise Unity's own shortcuts can react to the game's keys, for example Ctrl+D while sneaking to the right.

The first enemies in Level 1 freeze while the light is on them and cannot catch the player. When it leaves them they give chase, even if the player is sneaking.

Being caught leads to the game over screen. **Retry** continues from the last checkpoint. Starting a new game from the main menu clears the checkpoints.

## The bag

The flashlight can only be taken out through the bag. The game is paused while the bag is open. It cannot be opened while climbing or while holding something.

| In the bag | Mouse and keyboard | Xbox controller |
|---|---|---|
| Move an item | Drag it, or select it with WASD and press Space | A, then the stick, then A |
| Use an item | Right click, double click or E | X |
| Close | Tab, I or Esc | B or Y |

- The bag has 8 by 2 slots, which are never drawn. The flashlight takes 4 by 2 and a battery takes 1. Things in the way of a moved item make room when they can.
- The flashlight shines for 3 minutes on a full battery. The light fades near the end.
- Use a battery, or drop it on the flashlight, to fill it up again.
- The bag is saved at checkpoints and goes along to the next level. After a retry it is as it was at the checkpoint, and batteries picked up since then are back in the level.

The picture of the open bag, `Art/UI/Inventory/Bag.png`, shows the rucksack on the player model: red cloth, two buckled straps, a patch and a bedroll. If one changes, change the other. The slots lie on the bottom of the bag, at `Slots` in the `InventoryScreen` prefab.

The number of slots and the starting items are on the `Inventory` component of the `Player` object in each level. The battery life is on `Flashlight`.

To add a new item:

1. Choose **Create > Raidou > Inventory Item Data** in `Data/Items` and fill in its name, size in slots and picture. The picture is seen from above and has the same proportions as its slots.
2. Copy the `BatteryPickup` prefab, change its model and set `Item` to the new item.
3. For an item that does something, add a component to the player that implements `IItemUser`. `Flashlight` is an example.

## The world

The story on the opening screen is the source: the land above is toxic, Gabe was born in his parents' own bunker, and after they die he finds out how much security they built to keep him inside. Everything in the levels should be something that family would own, build or leave behind. This section gives the story away.

These parts were added to the story to explain what the player meets:

- **House rules.** Gabe's parents taught him three rules, and each rule is a machine: no running indoors (Nanny), lights out at nine (Lamplighter), nobody goes outside (Warden). The rules are written up in his bedroom and again before each machine.
- **Blood and bodies.** They are outsiders who forced the hatch to find shelter. The machines killed them, wrapped them and hung them up. The writing in blood is their warnings to each other. The only blood in Gabe's bedroom is on and around his parents' sickbed.

| Part of the bunker | Rooms, in the order the player crosses them |
|---|---|
| Family home, Level 1 | Bedroom, corridor, kitchen, water tank, food store, schoolroom, guards' store, lock room |
| Lower bunker, Level 1 | Watch room, grow room, records room, workshop, gates 3 to 1, storeroom, lift |
| Way out, Level 2 | Air plant, airlock, surface hatch |

When adding something, ask what the family or the outsiders used it for. Signs, drawings and name plates are the `Sign` prefabs in `Prefabs/Environment/Bunker`. They all use one picture, `Art/Textures/Bunker/Signs.png`.

## The lower bunker

The lift after the lock room falls into the lower bunker, the second half of Level 1. Each room teaches one hunter. This section gives the solutions away.

| Hunter | Where | What it does | How to survive |
|---|---|---|---|
| Nanny | Grow room | Blind and faster than the player. Hears running and walking, broken glass, switches and doors | Sneak or stand still. Throw a block to send her elsewhere. Repeated throws teach her to go for the thrower |
| Lamplighter | Records room | Comes to the flashlight, faster the longer it shines. Shares the room with guards that freeze in light | Use the light in short bursts and step aside after switching it off. Turn on a lamp to keep it busy |
| Warden | Workshop and beyond | Faster than the player, but cannot turn once he charges. Leads the player more after every miss | Stand in front of the barricade and dodge. Two hits open the way out. Then run, slide and drop the shutters |

In the scene, everything that affects play is under `Lower Bunker`, grouped by room. Each hunter's speeds, hearing and timing are on its prefab in `Prefabs/Characters`.

### Adding things to a level

| To make | Do this |
|---|---|
| A ledge | Any solid object on the `Ground`, `Obstruction`, `Interactable` or `Climbable` layer works. The top can be up to 10 units above the floor |
| A climbable surface | Put it on the `Climbable` layer. For open shapes such as railings, add a box trigger on that layer |
| A battery | Use the `BatteryPickup` prefab. No two pickups in a level may lie in exactly the same place |
| A small object | Use the `ThrowableBlock` prefab, or add `Carryable` |
| A heavy object | Add `Draggable` and a `BoxCollider` |
| An enemy that ignores the flashlight | Untick `Freezes In Light` on its `EnemyAI` |
| A hunter | Drop in `Nanny`, `Lamplighter` or `Warden`. The room needs a baked `NavMeshSurface` for agent type `Creature`, or `Giant` for the Warden |
| A face that fills the screen when an enemy catches the player | Add `JumpscareFace` to the enemy. The level needs a `JumpscareCamera` |
| A scripted scare | Add `FallingBody` or `LungingScare`, and start it from a `TriggerZone` |
| A checkpoint | Add `Checkpoint` to a trigger collider and give it a higher `Order` than the one before |
| A switch that does anything | Use the `WallSwitch` prefab and choose what it runs under `On Pulled` |
| A door or shutter | Use `LiftDoor`, `Shutter` or `ShutterWide`, and call `Open`, `Close` or `CloseToGap` from a switch or trigger |
| Something only the Warden can smash | Add `Breakable`, or use `Barricade`, `LowGate`, `CrateRow` or `WeakWall` |
| A sound that hunters hear | Call `Noise.Make(position, radius)` |
| Blood | Drop in the `BloodDecal` prefab, point its blue arrow into the surface, choose a pattern and press **Stick To Surface**. Press it again after moving the stain or the surface |
| A corpse or a lamp | Use the `CoveredBody`, `HangingBody`, `HangingLamp`, `HangingLampRed`, `EmergencyLight` or `ExitLight` prefab |
| A broken robot | Use the `DeadGuard` or `HangingGuard` prefab |
| A camera that watches the player | Use the `SecurityCamera` prefab. It only looks; it does not alert anyone |
| A dirty surface | Use a material with the `Raidou/Grimy Surface` shader. Tick `Object moves` if the object can move |
| A door switch | Add `DoorSwitch` to a collider and assign the door |

The signs, furniture and other things that tell the story are under `Story` in each level, grouped by room. The placed blood, corpses and lamps are under `Dressing`, and under `Lower Bunker` for the second half of Level 1. Fog and ambient light are in each level under **Window > Rendering > Lighting**, and the camera effects are in `Settings/PostProcessing/GameplayPostProcessing`.

Speeds, jump height and timing are on the `Player` object in each level. Keep Level 1 and Level 2 the same.

## Art style

The shapes and painting follow Kena: Bridge of Spirits: rounded, chunky and slightly uneven, with visible brush strokes. The light, blood and gore stay dark. Red means danger and green means the way out.

- **Player:** one skinned mesh, `Art/Models/Characters/Player.asset`, on the skeleton from `Walking.fbx`, so every existing animation works. It uses the `Raidou/Painted Character` shader. The colours are painted on the mesh, so there is no texture.
- **Face:** `PlayerFace` on the `Player` object blinks and widens the eyes near enemies. The mesh has two blend shapes, `Blink` and `Fear`.
- **Hair and scarf:** `SpringBones` on the `Head` and `Spine2` bones makes them swing. Stiffness, gravity and wind are in the Inspector.
- **Objects:** the crates, shelves, doors, beds, railings and other props use the meshes in `Art/Models/Environment/Carved`. Their colliders still use the original simple shapes, so changing a carved mesh does not change how the level plays.
- **Surfaces:** `Raidou/Grimy Surface` paints the strokes. `Painted look > Strength` sets how strong they are, and `Worn edges` how pale the edges get. Set `Albedo` to `PaintedWood` for wood.

Carved meshes store shade in the red vertex colour, edge wear in green and board tone in blue. A mesh without vertex colours still works, but has no worn edges.

## Dust

Every room of the bunker is dusty, and the dust reacts to the player:

- **In the air:** specks and thin haze float in front of the camera and take the colour of the nearest lamps, the flashlight included. They swirl around the player, more when running, and calm down again.
- **On the floor:** a grey layer lies on everything. Steps leave footprints, sliding and dragging clear a strip, and the marks stay until the level is loaded again (up to 6,000 of them).
- **Kicked up:** walking raises a little, running, jumping, landing, sliding and dragging raise more, and sneaking almost none. Thrown objects and the Warden raise dust too.
- **From the ceiling:** a little trickles down now and then, and all of it at once when the camera shakes hard.

The dust is only for looks. Enemies do not see or hear it.

| To change | Do this |
|---|---|
| How much floats in the air | `Max Particles` on `Specks In The Air` and `Haze` in the `Dust` prefab. The prefab sits under the camera in both levels |
| How strongly the player stirs it | `Reach`, `Strength` and `Calm Time` on the same two objects |
| Footprints and the dust per step, jump, landing or slide | `PlayerDust` on the `Player` object in each level |
| How dusty a surface is | `Dust` on its `Raidou/Grimy Surface` material. 0 is clean |
| Dust from a ceiling | Place the `CeilingDust` prefab at the ceiling. The placed ones are under `Ceiling Dust` in each level |
| Dust when something hits the floor | Call `DustPuffs.Kick(position, strength)`. 0.1 is a step and 0.8 is the Warden hitting a wall |

## Project structure

Everything we make lives in `Assets/_Project`, so imported packages and Asset Store content stay separate.

| Folder | Contents |
|---|---|
| `Animations` | Clips and animator controllers, grouped by character or object |
| `Art` | Fonts, materials, models, shaders, textures and UI images |
| `Audio` | Music and sound effects |
| `Data` | The items that fit in the bag |
| `Prefabs` | Characters, environment, items and UI. `Environment/Bunker/` holds the signs, furniture and machines of the bunker |
| `Scenes` | Game scenes. `Level1/` holds the baked NavMeshes |
| `Scripts/Runtime` | Game code (`Raidou.Runtime` assembly) |
| `Scripts/Editor` | Editor-only tools (`Raidou.Editor` assembly) |
| `Settings` | Post-processing profiles |

## Conventions

- Folders, Unity assets, classes and methods use `PascalCase`. Private fields use `camelCase`.
- Source files exported from other tools (FBX, textures, audio) keep their original names, so re-exporting overwrites the right file.
- Inspector values are `[SerializeField] private`. When renaming one, add `[FormerlySerializedAs("oldName")]` or its saved value is lost.
- Move and rename assets inside the Unity Editor, never in File Explorer, so each `.meta` file stays with its asset.
- Scene names and tags used in code are listed in `Scripts/Runtime/Core`.

## Unity CLI and MCP

`.mcp.json` lets AI tools drive the open Editor through the [Unity CLI](https://docs.unity.com/en-us/unity-cli). `com.unity.pipeline` is pinned to 1.1.0 because 1.2.0 does not compile on Unity 6000.3.7f1.
