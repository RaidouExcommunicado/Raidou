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
| Look around and aim the flashlight | Move the mouse, or arrow keys | Right stick |
| Call the companion | Q | Right stick (click) |
| Hold the companion's hand | Grab next to her, and hold | Grab next to her, and hold |
| Break free from vines | Tap the movement keys again and again | Flick the stick again and again |

Holding grab does the thing in front of you:

- **Ledge:** jump and hold grab to hang. Push toward it, up, or jump to pull yourself up. Let go to drop.
- **Railing, ladder or climbable wall:** climb in any direction.
- **Chain or hanging body:** hang on to it. Move left and right in time with the swing to go higher, up and down to climb, and jump to leap off. Letting go of grab drops the player with the speed they had.
- **The companion, when she is close:** take her hand.
- **Lever or switch:** pull it.
- **Item, such as a battery:** put it in the bag.
- **Small object:** carry it. A thrown object makes a noise that enemies walk toward.
- **Heavy object:** push and pull it.

Enemies nearby do not notice a sneaking player unless they see them. A fall of more than 17 units knocks the player down for a second, and enemies hear it. A fall of more than 42, or into deep water, turns the screen black and puts the player back on the last safe spot, unless something lives in the water.

The head and the flashlight follow the mouse. The body does not: it only turns when the player walks, so they can run one way while lighting another. Put the mouse on an enemy to aim straight at it. Grabbing works on what is in front of the body. The flashlight is put away while climbing, swinging, dragging or carrying.

`PlayerAim` on the `Player` object finds the spot under the mouse, and `AimPose` turns the head and the arm toward it. How far and how fast they turn is in the Inspector.

When playing inside Unity, click the Game view first, and turn off the keyboard button in its toolbar. Otherwise Unity's own shortcuts can react to the game's keys, for example Ctrl+D while sneaking to the right.

The first enemies in Level 1 freeze while the light is on them and cannot catch the player. When it leaves them they give chase, even if the player is sneaking.

Vines on the floor grab whoever steps on them. Every new push loosens them; holding a key down does nothing, and they tighten again during a pause. Pulling is loud, so enemies nearby hear it. Vines stir when the player comes close, and jumping over them or walking around them is safe.

Being caught leads to the game over screen. **Retry** continues from the last checkpoint in the level the player was caught in. Starting a new game from the main menu clears the checkpoints.

## The companion

Wren joins Gabe in the food store in Level 1 and stays with him to the end. She works like Six in Little Nightmares 2: the game moves her, and nobody has to look after her. This section gives the solutions away.

- **Meeting her.** She hums in her nest behind the crates and runs into a corner when someone comes close. Call her twice, then take her hand.
- **Following.** She walks, runs, sneaks, climbs and swings where the player did. If she falls behind or loses the way, she comes back out of sight of the camera.
- **Calling.** She answers and comes closer. If she is close already, she points at a clue in the room. A call is a noise that enemies hear up to 35 units away; while sneaking it is a whisper that nobody hears.
- **Holding hands.** She stays at the player's side, also while running. Hands let go for a jump and find each other again.
- **Helping along.** She pulls at vines that hold the player, slower than wiggling, and pushes heavy things along with them.

Enemies only hunt the player. They neither see nor catch her, so she cannot be used to distract them.

| Place | Level | What it takes two for |
|---|---|---|
| Crates in the food store | 1 | Jump into her hands to be lifted, then hold grab at the edge to pull her up |
| Stuck shutter in the first hall | 1 | She crawls under it when called and opens it from the other side. After 14 seconds she goes by herself |
| First ledge in the lift shaft | `LiftShaft` | Another boost |
| Broken bridge in the air plant | 2 | She jumps over first and kneels at the edge. Run and jump toward her, and she catches the player |
| Hatch pumps | 2, 3 | Solving the lock only unlocks the pump. Hold grab at the free end of the beam while she works the other. The pressure sinks when the player lets go |
| Floor plate in the playroom | 3 | She tries it and is too light, so it takes Little Brother |

She waits below when she is not pulled up, and finds another way once the player is 30 units from the edge.

How she follows is on `Companion` in `Prefabs/Characters/Wren`, and the player's side of it is on `PlayerTeamwork` on the `Player` object. Everything placed for her is under `Companion` in each level.

## The bag

The flashlight can only be taken out through the bag. The game is paused while the bag is open. It cannot be opened while climbing or while holding something.

| In the bag | Mouse and keyboard | Xbox controller |
|---|---|---|
| Move an item | Drag it, or select it with WASD and press Space | A, then the stick, then A |
| Use an item | Right click, double click or E | X |
| Close | Tab, I or Esc | B or Y |

- The bag has 8 by 2 slots, which are never drawn. The flashlight takes 4 by 2 and a battery takes 1. Things in the way of a moved item make room when they can.
- The flashlight shines for 3 minutes on a full battery. The light fades near the end.
- The flashlight has a loose contact. About every 40 seconds of light it wavers, goes dark for 3 seconds and comes back by itself. It never does so in the vines, or while it holds back an enemy closer than 25 units.
- Use a battery, or drop it on the flashlight, to fill it up again.
- The bag is saved at checkpoints and goes along to the next level. After a retry it is as it was at the checkpoint, and batteries picked up since then are back in the level.

The picture of the open bag, `Art/UI/Inventory/Bag.png`, shows the rucksack on the player model: red cloth, two buckled straps, a patch and a bedroll. If one changes, change the other. The slots lie on the bottom of the bag, at `Slots` in the `InventoryScreen` prefab.

The number of slots and the starting items are on the `Inventory` component of the `Player` object in each level. The battery life is on `Flashlight`. How often and how long the light cuts out is on `FlashlightFault`; set `Chance` to 0 to turn that off.

To add a new item:

1. Choose **Create > Raidou > Inventory Item Data** in `Data/Items` and fill in its name, size in slots and picture. The picture is seen from above and has the same proportions as its slots.
2. Copy the `BatteryPickup` prefab, change its model and set `Item` to the new item.
3. For an item that does something, add a component to the player that implements `IItemUser`. `Flashlight` is an example.

## The world

The story on the opening screen is the source: the land above is toxic, Gabe was born in his parents' own bunker, and after they die he finds out how much security they built to keep him inside. Everything in the levels should be something that family would own, build or leave behind. This section gives the story away.

These parts were added to the story to explain what the player meets:

- **House rules.** Gabe's parents taught him three rules, and each rule is a machine: no running indoors (Nanny), lights out at nine (Lamplighter), nobody goes outside (Warden). The rules are written up in his bedroom and again before each machine.
- **The robots in the Outer Lock.** Little Brother, the Dustman and the Governess were the first three robots, built to play with Gabe, clean up after him and teach him. They followed rules 4 to 6: do as your brother does, keep everything tidy, look at me when I speak. They hurt him, so his parents crossed the rules out and shut the robots between the two hatches.
- **Blood and bodies.** They are outsiders who forced the hatch to find shelter. The machines killed them, wrapped them and hung them up. The writing in blood is their warnings to each other. The only blood in Gabe's bedroom is on and around his parents' sickbed.
- **Dad's locks.** The father locked the lift, the airlock and the outer hatch with puzzles, because a key can be found but a small child cannot do sums, plan or remember. The boards next to them are his notes to himself and to Gabe's mother.
- **The robots' order.** Gabe got a new robot on every birthday from his third to his eighth: Dustman, Governess, Little Brother, Nanny, Lamplighter, Warden.
- **The Drowned.** Outsiders who fell into the water tank never came out. The vines followed the pipes there, drank from it and grew the bodies together into one.
- **The lift shaft.** The first lift fell into the lower bunker. The last one still runs, but jams one floor up, so Gabe climbs the rest of the shaft over the chains, counterweights and work flaps that kept the lifts going. The water main that fed all floors runs through it and bursts.
- **Wren.** A small girl, the child of outsiders who forced the hatch. Her mother lifted her onto the crates in the food store, out of the guards' reach, and lies under the sheet below. She lived there for 73 days on one tin a day.
- **The hatch pumps.** Gabe's parents built both hatches so that two people have to pump them open. Nobody was ever meant to go out alone.
- **Vines.** They come from the family's grow room. Nobody has cut them since the parents died, so they followed the water pipes through the bunker, and they have learned to feed on what the machines leave behind.

| Part of the bunker | Rooms, in the order the player crosses them |
|---|---|
| Family home, Level 1 | Bedroom, corridor, kitchen, water tank, food store, schoolroom, guards' store, lock room |
| Lower bunker, Level 1 | Watch room, grow room, records room, workshop, gates 3 to 1, storeroom, lift |
| Lift shaft, between Levels 1 and 2 | Floors 3 to 1, top landing |
| Way out, Level 2 | Air plant, airlock, surface hatch |
| Outer Lock, Level 3 | Inner lock, playroom, dustman's hall, dust room, coat hall, study, long gallery, outer hatch |

When adding something, ask what the family or the outsiders used it for. Signs, drawings and name plates are the `Sign` prefabs in `Prefabs/Environment/Bunker`. They use five pictures in `Art/Textures/Bunker`: `Signs.png`, `SignsLock.png` for the Outer Lock, `SignsPuzzle.png` for the puzzles, `SignsHeights.png` for the heights and `SignsTeam.png` for the companion.

## The lower bunker

The lift after the lock room falls into the lower bunker, the second half of Level 1. Each room teaches one hunter. This section gives the solutions away.

| Hunter | Where | What it does | How to survive |
|---|---|---|---|
| Nanny | Grow room | Blind and faster than the player. Hears running and walking, broken glass, switches and doors | Sneak or stand still. Throw a block to send her elsewhere. Repeated throws teach her to go for the thrower |
| Lamplighter | Records room | Comes to the flashlight, faster the longer it shines. Shares the room with guards that freeze in light | Use the light in short bursts and step aside after switching it off. Turn on a lamp to keep it busy |
| Warden | Workshop and beyond | Faster than the player, but cannot turn once he charges. Leads the player more after every miss | Stand in front of the barricade and dodge. Two hits open the way out. Then run, slide and drop the shutters |

In the scene, everything that affects play is under `Lower Bunker`, grouped by room. Each hunter's speeds, hearing and timing are on its prefab in `Prefabs/Characters`.

## The Outer Lock

The hatch at the end of Level 2 is only the inner one. Level 3 lies between it and the outer hatch, and its robots are harder. None of them reacts to the flashlight. Each can be played with, and each punishes a player who leans on the same trick. This section gives the solutions away.

| Robot | Where | What it does | How to use it | Overdoing it |
|---|---|---|---|---|
| Little Brother | Playroom | Walks exactly where the player walked, 3.5 seconds later. Standing still means being caught | Let him stand on one floor plate while the player stands on the other. Closing a door between you shakes him off for a while | Every time he is shut out he returns sooner and walks closer behind, down to 1.7 seconds. The fourth time he tears the door open for good |
| Dustman | Dust room | Breathes in and drags everything toward its mouth | Hide behind a pillar, hold on to a rail, or throw a block into its mouth to choke it | Hands slip after about 5 seconds of pulling and need time to recover. Blocks choke it for 5, 3 and 1.6 seconds, and it swallows the fourth whole. It spits every block back at the player and pulls 20% harder after each one |
| Governess | Study | Comes faster than the player can run, but stands still while the player looks at her | Point the mouse or the right stick at her, run past, then look away so that she calms down | After 2.5 seconds of staring she loses her temper and charges. Only getting out of her sight, for example behind a shelf, stops her early. Each outburst makes her less patient, down to 1.1 seconds. Quick glances add up too |

The long gallery brings Little Brother and the Governess together. The last door needs both plates, so the player has to keep one robot close and the other away.

Everything that affects play is under `Outer Lock` in the scene, grouped by room. Distances, timing and how fast each robot loses patience are on its prefab in `Prefabs/Characters`. How long the hands hold is on `PlayerGrip` on the `Player` object of Level 3.

## The Drowned

It lives in the pool of blood in Level 1's water tank, and it is not one of the robots. This section gives the solutions away.

| | |
| --- | --- |
| Rule | It is blind and feels what falls in or hangs above the water. After about 1.4 seconds it swims below, the water swells and growls for up to 1.6 seconds, and it snatches upward |
| First meeting | The body that drops from the ceiling wakes it. Its first bite is a warning that catches nobody |
| Getting past | Swing across quickly, or climb up the body: its first real bite reaches 7.5 units above the walkway |
| Distracting it | Drop a block over the edge, or throw it to either side of the walkway. A throw along the walkway flies right across the gap. It chews for 8 seconds, then 5.5, then 3.5, and spits the block back onto the walkway each time. It forgets one meal every 45 seconds |
| If the player overdoes it | Every miss makes it reach higher, up to 15 units, and swell for less long. Climbing higher still works, but the hands tire after about 29 seconds. It refuses the fourth block, throws it at the player and strikes onto the walkway for 18 seconds. Wait until it stands over the edge, then run |
| Falling in | It takes whoever falls in, unless it is chewing further away. **Retry** starts in front of the tank |

It does not mind the flashlight. All its times, heights and distances are on `DrownedAI` in `Prefabs/Characters/Drowned`.

## Heights

Every level has at least one place where the way leads up, or over a drop. This section gives the solutions away.

| Place | Level | What it asks |
|---|---|---|
| Water tank | 1 | The walkway has fallen in. A body drops from the ceiling: run, jump and swing across on it. Something lives in the water, see **The Drowned** |
| Schoolroom shelves | 1 | Two planks are gone. Swing on a chain to the next shelf, then run over a loose board before it tips. A fall hurts, makes noise and ends among the two guards |
| Lift shaft | `LiftShaft` | A whole level that only goes up, in three parts described below |
| Filter ducts | 2 | Jump to catch the ladder, swing from duct to duct and step down on the far side. A ladder leads back up out of the gap |
| Dust pit | 3 | Two chains over a pit in the Dustman's hall. The Dustman breathes through it: the chains swing with the draught, and whoever is in the air drifts with it. Leap when it blows the right way. The sacks break the fall, and steps lead back out |

The lift shaft:

1. **Floor 3 to 2.** A ledge that takes a boost from the companion, a long chain and a counterweight that goes up and down by itself.
2. **The sack lift on floor 2.** A tray and a basket hang on one rope, and the heavier side goes down. Each of the two sacks weighs 10, the tray 2 and Gabe 17. Put both sacks on the tray, stand on it and throw them into the basket. With one sack over there the player is still too heavy; with both, the tray goes up. If it goes up without the player, or the basket has reached the bottom, the sacks come back.
3. **The flood on floor 1.** The water main bursts when the player reaches the first flap. The water rises slowly when it is close and faster when it is far behind, so there is time for mistakes but not for a rest. The yellow and black flaps tip after 0.9 seconds and swing back up. The winch chain sinks while somebody hangs on it, so climb faster than it runs out. Drowning leads to the game over screen, and **Retry** starts from the landing below the flood or the one halfway up.

Swing strength, reach and grip are on `PlayerSwinging`, and fall heights are on `PlayerFalling`, both on the `Player` object. `PlayerGrip` makes hands tire after about half a minute on a chain.

The sections in Levels 1 and 2 are under `Heights`. The shaft is under `Shaft`, and the dust pit under `Outer Lock/Dustman Hall`.

## Puzzles

Gabe's father locked the way out with things a small child could not work out. Every lock has its clue in the same room, can be finished from any state, and shows a lamp that turns from red to green. This section gives the solutions away.

| Lock | Where | How it works | Solution | What guessing costs |
|---|---|---|---|---|
| The scale | Lock room, Level 1 | Both sides must weigh the same. A 9 is bolted to the left. There is a 4, a 6 and an 11 to carry. The needle moves one mark for every unit of difference | No sum makes 9, so the loaded side needs more: 6 beside the 9, 4 and 11 on the other side | 27 ways to place the weights, one of them right, and every weight has to be carried |
| The four names | Lock room, Level 1, behind the plate the scale lifts | Lever down: may leave. Lever up: has to stay. Gabe's drawing shows who goes up in the lift | Mum, Dad and Nanny down, Gabe up | Pulling Gabe's lever springs all four back |
| The sack lift | Lift shaft, floor 2 | The heavier side goes down. The tray has to go up with the player on it | See **Heights** | The tray leaves without the player, and the sacks have to be carried again |
| The water tanks | Airlock, Level 2 | Three tanks hold 8, 5 and 3. The first tap gives, the second takes, until one is empty or the other is full. The middle tank needs exactly 4 | 8 to 5, 5 to 3, 3 to 8, 5 to 3, 8 to 5, 5 to 3 | No water is ever lost, so there is no dead end, but random pouring almost never gets there |
| The pictures | Outer hatch, Level 3 | Three drums with a picture of every robot. They have to show the first three robots in the order they came. Gabe drew a new robot on every birthday | The candles are his age: Dustman with 3, Governess with 4, Little Brother with 5 | 216 combinations. A wrong try turns all drums back and says nothing about what was wrong |

A player who has spent about 100 seconds at a lock gets a second clue: a light comes on over a line of faded chalk. It is there from the start, and the flashlight finds it sooner. Wrong tries bring the hint closer. For the four names the light comes after 45 seconds and falls on the drawing.

The water tanks and the pictures unlock a pump, and the pump opens the hatch. It takes two, see **The companion**.

The puzzles are under `Puzzles` in Levels 1 and 2 and under `Outer Lock/Outer Hatch` in Level 3. Weights, tank sizes, solutions and hint times are on the components. A weight that gets lost comes back to where it started.

### Adding things to a level

| To make | Do this |
|---|---|
| A ledge | Any solid object on the `Ground`, `Obstruction`, `Interactable` or `Climbable` layer works. The top can be up to 10 units above the floor |
| A climbable surface | Put it on the `Climbable` layer. For open shapes such as railings, add a box trigger on that layer |
| A chain to swing on | Use `Chain18` to `Chain40`, named after their length. The top is the pivot. Its red arrow is the direction it swings in. The end should hang 4 to 8 units above the floor the player jumps from. For something stiff, add `SwingRope` to an empty object at the top and assign what swings under `Stiff Body` |
| A chain that sinks | Use the `WinchChain` prefab |
| A platform that moves | Use the `Hoist` prefab and set `Travel`. For another shape, add `Hoist` to a solid object with a kinematic `Rigidbody`. The player rides along on anything with `Platform` |
| A floor that gives way | Use `WorkFlap` or `ShelfFlap`. Set `Return Time` to 0 if it should stay down, but then leave another way back |
| A ladder | Use the `WallLadder` prefab, with its back to the wall |
| A soft landing | Add `SoftGround` to the floor |
| Deep water | Add `DeepWater` to a trigger collider. The level needs a `ScreenFader`, assigned on `PlayerFalling` |
| Water that rises | Add `RisingWater` and call `Burst` from a `TriggerZone`. Checkpoints above it call `BurstAt` under `On Restored` |
| A draught | Add `Draught` to a box trigger. Its red arrow is the way it breathes in |
| A hint in words | Add `HintZone` to a trigger collider. It shows its text once |
| A battery | Use the `BatteryPickup` prefab. No two pickups in a level may lie in exactly the same place |
| A small object | Use the `ThrowableBlock` prefab, or add `Carryable` |
| A heavy object | Add `Draggable` and a `BoxCollider` |
| An enemy that ignores the flashlight | Untick `Freezes In Light` on its `EnemyAI` |
| A hunter | Drop in `Nanny`, `Lamplighter` or `Warden`. The room needs a baked `NavMeshSurface` for agent type `Creature`, or `Giant` for the Warden |
| Something that lives in deep water | Drop in `Drowned` at the height of the surface, in the middle of open water. Assign the `DeepWater` under `Pool` and an empty object on dry land under `Spit Spot`. Call `WakeUnder` from a `TriggerZone`. The water looks like Level 1's blood: for other water, change the material on its `Water Swell` |
| A robot from the Outer Lock | Drop in `LittleBrother`, `Dustman` or `Governess` and call `Wake` from a `TriggerZone`, or `Release` or `ComeOut` for Little Brother. The room needs a baked `NavMeshSurface` for `Creature`, or `Giant` for the Dustman. Little Brother also needs `VentHole` prefabs: list a point in front of each under `Vents`, with its blue arrow pointing into the room. The Dustman needs `PlayerGrip` on the player |
| A ledge that takes a boost | Add `BoostSpot` to an empty object at the foot of the wall, with its blue arrow pointing away from the wall. Put an empty object on the edge above, arrow pointing away from the drop, under `Edge`. The ledge must be more than 10.5 units high, or the player gets up alone |
| A gap where the companion catches the player | Add `CatchSpot` at the far edge, with its blue arrow pointing back across the gap, and assign `Takeoff` on the near side. A gap of 21 units is too wide to jump alone |
| A hole only the companion fits through | Add `CrawlSpot`, list the points of the way through and choose what she does there under `On Worked` |
| Work for two | Use the `TeamPump` prefab and choose what it opens under `On Done`. Tick `Is Locked` to call `Unlock` from a puzzle first |
| A clue the companion points at | Add `PointOfInterest` to an empty object in front of it |
| The companion in a new level | Drop in the `Wren` prefab next to the player. Leave `Waits To Be Found` unticked |
| A door that opens with floor plates | Add `PlateDoor` to a `Shutter` and list its `PressurePlate` prefabs. Tick `Needs All` if every plate has to be down. The player and robots press plates; thrown objects are too light |
| Something to hold on to | Use the `GrabRail` prefab |
| A face that fills the screen when an enemy catches the player | Add `JumpscareFace` to the enemy. The level needs a `JumpscareCamera` |
| A scripted scare | Add `FallingBody`, `LungingScare` or `BlackoutScare`, and start it from a `TriggerZone` |
| A checkpoint | Add `Checkpoint` to a trigger collider and give it a higher `Order` than the one before. Every level needs one at its start, or **Retry** goes back to the level before |
| A switch that does anything | Use the `WallSwitch` prefab and choose what it runs under `On Pulled` |
| A puzzle | Write a class that inherits `Puzzle` and call `Solve`, or use the `BalanceScale` or `WaterTanks` prefab, or `PictureLock` with `PictureDrum` prefabs and a `TryHandle`. Choose what it opens under `On Solved`. Give it a `LockLamp` and a light over a second clue |
| A handle that can be pulled again and again | Add `PullHandle` to a trigger collider and listen to `Pulled` |
| A heavy door on a hinge | Put `SwingingDoor` on an object at the hinge and give it a collider that blocks the way. `Daylight` keeps the light behind it out until it opens |
| A door or shutter | Use `LiftDoor`, `Shutter` or `ShutterWide`, and call `Open`, `Close` or `CloseToGap` from a switch or trigger |
| Something only the Warden can smash | Add `Breakable`, or use `Barricade`, `LowGate`, `CrateRow` or `WeakWall` |
| A sound that hunters hear | Call `Noise.Make(position, radius)` |
| Vines that grab the player | Drop in the `VineTrap` prefab on a flat floor, where the player can see it and has room to jump or walk around. Number of wiggles, noise and regrowing are on `VineTrap`. Use `VineCreeper` for vines on a wall that only decorate |
| Blood | Drop in the `BloodDecal` prefab, point its blue arrow into the surface, choose a pattern and press **Stick To Surface**. Press it again after moving the stain or the surface |
| A corpse or a lamp | Use the `CoveredBody`, `HangingBody`, `HangingLamp`, `HangingLampRed`, `EmergencyLight` or `ExitLight` prefab |
| A broken robot | Use the `DeadGuard` or `HangingGuard` prefab |
| A camera that watches the player | Use the `SecurityCamera` prefab. It only looks; it does not alert anyone |
| A dirty surface | Use a material with the `Raidou/Grimy Surface` shader. Tick `Object moves` if the object can move |
| A door switch | Add `DoorSwitch` to a collider and assign the door |

The signs, furniture and other things that tell the story are under `Story` in each level, grouped by room. The placed blood, corpses and lamps are under `Dressing`, under `Lower Bunker` for the second half of Level 1, under `Shaft` in the lift shaft, and under `Outer Lock` in Level 3. Fog and ambient light are in each level under **Window > Rendering > Lighting**, and the camera effects are in `Settings/PostProcessing/GameplayPostProcessing`.

Speeds, jump height and timing are on the `Player` object in each level. Keep all four levels the same.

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
| How much floats in the air | `Max Particles` on `Specks In The Air` and `Haze` in the `Dust` prefab. The prefab sits under the camera in every level |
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
| `Scenes` | Game scenes. `Level1/` and `Level3/` hold the baked NavMeshes |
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
