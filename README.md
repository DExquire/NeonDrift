# Neon Drift

An arcade drift-survival game seen from an isometric angle, set in a synthwave city at night. Lose the
police in a slide, build a drift combo multiplier, wreck street props, and clear the objectives of
12 districts.

The city, the cars, the UI, the audio and the music are all generated in code at startup.

<!-- Add a gameplay GIF and a "Play in browser" link here once the WebGL build is published. -->

---

## What this project demonstrates

- **An arcade car model written on top of `Rigidbody`**, not a wheel-collider setup — velocity is split
  into longitudinal and lateral components and the handbrake kills lateral grip.
- **Steering AI with group coordination:** pursuit with lead prediction, assigned roles to box the
  player in, road-graph navigation when line of sight is lost, raycast feelers for avoidance, and
  recovery from being stuck.
- **Procedural city generation from a seed**, baked down into a handful of combined meshes — a whole
  district in a few draw calls.
- **Built-in pipeline shader work:** toon lighting with tinted shadows, fog, `ForwardAdd` for the
  helicopter spotlight, fake reflections driven by global arrays, and screen-space dither.
- A complete PC shell: menu, level select, pause, display and audio settings, progress, unlocks, key
  hints, and a tutorial district.

---

## The driving model

`Vehicle/CarController` decomposes velocity into longitudinal and lateral parts. Throttle and brake
act on the longitudinal component; grip damps the lateral one, and in a drift that damping is many
times weaker. Steering sets angular velocity directly. Collisions still resolve through normal
physics, so the car behaves sensibly when it hits something.

**Drift combo:** points accrue per metre of slide, scaled by slip angle. The multiplier climbs with
angle and duration up to ×10. A short pause between slides does not break the chain — points bank
instead. A collision burns the chain. Drifting fills the nitro meter, and the multiplier also applies
to destruction and takedown points.

**Heat 1–5** rises over time and with chaos. Higher heat means more and faster patrols; from level 3
roadblocks spawn ahead of the player, from level 4 a helicopter sweeps a spotlight, and being caught in
the beam raises heat further.

**Police bots** pursue with lead prediction and take roles — ram, flank left, flank right, intercept
ahead — to trap the player. Without line of sight they navigate the road grid. Three raycast feelers
handle walls and other cars, and they reverse out when stuck.

You lose when the car is wrecked (HP from impact force) or **BUSTED** — three seconds stationary beside
the police.

---

## The look

Four hand-written CG shaders in `Assets/Resources/Shaders`:

- **`NeonDrift/Toon`** — two-tone half-lambert with tinted shadows, rim, toon specular, an emission map
  for lit windows, fog, shadow receiving, `ForwardAdd` for the helicopter spotlight, and **x-ray
  dither**: walls between the camera and the player dissolve around the car.
- **`NeonDrift/WetAsphalt`** — reflections without a reflection probe. Each frame `NeonReflections`
  picks the 16 nearest neon sources (signs, streetlights, police lightbars, the escape zone) and uploads
  them as global arrays; the shader draws streaks stretched toward the camera plus light pools, broken
  up by a puddle mask.
- **`NeonDrift/Glow`** — additive/premultiplied halos standing in for bloom: signs, trails, particles.
- **`NeonDrift/Neon`** — emissive strips, road markings, tokens.

The city bakes into a few shared meshes — asphalt, markings, buildings, neon, signs, halos — so a whole
district costs a handful of draw calls. On top: rain and spray, glowing tyre trails in a slide, brake
lights, nitro flame, sparks, debris, smoke, explosions, camera shake, hit-stop, slow motion at the
finish, vignette, scanlines and a red damage flash.

The camera holds a fixed isometric angle, follows with speed-based lead, pulls back at speed and kicks
the FOV on nitro.

---

## Running it

1. **Unity 2022.3 LTS** (tested on 2022.3.30f1) or **Unity 6 (6000.0)**, Built-in render pipeline.
2. Unity Hub → *Add project from disk* → the `NeonDrift` folder.
3. On first import `Assets/Editor/NeonDriftSceneSetup.cs` creates `Assets/Scenes/Main.unity` (an empty
   scene plus a `Bootstrap` object), adds it to Build Settings and applies PC player settings
   (FullScreenWindow, 1920×1080, resizable). Rebuild it with **NeonDrift → Rebuild Main Scene**.
4. Press Play. Build through *File → Build Settings → Windows/macOS*.

Works with any *Active Input Handling* setting.

| Key | Action |
|---|---|
| W / ↑ | throttle |
| S / ↓ | brake / reverse |
| A D / ← → | steer |
| Space (while steering) | handbrake → drift |
| Shift | nitro (filled by drifting) |
| Esc / P | pause / back |
| R | restart |
| 1–9, 0 | jump to a district |

---

## Layout

```
Assets/Scripts
  Core/       Bootstrap, GameInput, SaveSystem, DisplaySettings, TimeControl
              (pause, hit-stop, slow motion), Tweener, Palette, Layers, PhysicsMaterials
  Rendering/  MatLib, TexGen, MeshBuilder, CameraRig, NeonLights + NeonReflections,
              GlowFactory, Billboard, FxPool, RainFx
  Audio/      ProcAudio (SFX, loops and synthwave music synthesis), AudioManager
  Vehicle/    CarController, CarStats/CarControls, CarHealth, DriftScorer,
              PlayerDriver, CarVisuals, SirenLights, CarFactory
  AI/         HeatSystem, PoliceBot, PoliceDispatcher, Helicopter
  World/      CityLayout (road grid, navigation), CityBuilder, PropFactory,
              Destructible, WaterSpray, Token, EscapeZone
  Gameplay/   LevelDef, LevelCatalog, GameSession, LevelResult, PaintCatalog
  UI/         UIManager, UIScreen + screens, UIFactory, SpriteGen, UIButton, NeonSlider
```

Flow: `Bootstrap` → systems → `UIManager.Init` → an attract-mode city behind the main menu →
`GameSession.StartLevel(i)` builds the district and the car → countdown → play → `EndLevel` (exactly
once) → save → result screen.

Progress saves to `PlayerPrefs` + `JsonUtility`: unlocked districts, stars, records, car colour and
every setting.

---

## Adding a district

Districts are rows in `Gameplay/LevelCatalog.cs`:

```csharp
L("Neon Docks", 1201, 4, GoalType.DriftDistance, 400f, 120f, 0f, 0.004f, 6000, 12000,
  Palette.Cyan, Palette.Magenta)
//  name        seed  blocks  goal type          target  limit  heat0  heat+   2★    3★    neon colours
```

`Seed` decides the whole layout — blocks, plazas, building heights, signs, props. `Blocks` is the grid
size in 40 m city blocks. `Target` is points, seconds, metres or tokens depending on goal type, and a
`TimeLimit` of 0 means no limit. `CopDelay`, `PlazaChance`, `MinHeight` and `MaxHeight` are optional.

Add a row and level select, saves and stars adjust themselves — the select grid is laid out for 12
cards in 4×3.

Goals are: reach a score, survive N seconds, drift N metres, collect tokens, or break through to the
escape zone. One star for clearing the goal, two and three on score thresholds with a bonus for
remaining HP. Stars unlock the next districts and new car colours in the main-menu garage.

---

## Tech

Unity 2022.3 LTS or Unity 6 · Built-in render pipeline · both input backends · no imported assets.

---

Подробный разбор на русском: [README.ru.md](README.ru.md)
