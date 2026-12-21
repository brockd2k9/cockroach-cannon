# COCKROACH CANNON — Phase 1 prototype

A physics-based 2D launch-for-distance arcade game in the spirit of early-2000s Flash games.
You aim a cannon, set its power, fire a giant cartoon cockroach across a suburban neighbourhood, and try to
go further than last time. TNT, trampolines, boxing gloves and fans keep the run going; spikes end it.

![Procedural art mock-up (rendered outside Unity)](Docs/art_preview.png)

> **Status:** I wrote this without a Unity Editor available (see [Testing](#testing-results)).
> All C# compiles with **0 errors and 0 warnings** against Unity reference assemblies, but nobody has
> played it in Unity yet. Please read [Known issues](#known-issues--limitations) before your first Play.

---

## 1. Setup

| | |
|---|---|
| Unity version | **2022.3 LTS** (project file says 2022.3.62f1; any 2022.3.x works). Unity 6 should work too; the code has `#if UNITY_6000_0_OR_NEWER` branches for the Rigidbody2D API renames. |
| Render pipeline | Built-in (no URP/HDRP needed) |
| Packages | Only built-in: uGUI, Test Framework, 2D Physics/Audio/UI modules. **No third-party packages.** |
| Assets | None to import. Every sprite and every sound is generated at runtime from code. |

1. Unity Hub → **Add project from disk** → select this folder.
   - If Hub asks about the editor version, pick any 2022.3 LTS (or Unity 6 and accept the upgrade).
   - On first open Unity generates the `Library/` folder and any missing `ProjectSettings/*` files. That is expected.
2. Open **`Assets/Scenes/Main.unity`** (or use the menu **Tools → Cockroach Cannon → Open Main Scene**).
3. Press **Play**.

The scene contains one object, `Game`, with the `GameManager` component. GameManager builds everything else at
runtime: camera, world, cannon, cockroach, UI, audio and FX. If you press Play in *any* scene without a
GameManager, `GameBootstrap` creates one automatically, so the game always boots.

### Controls

| Action | Touch / mouse | Keyboard (editor) |
|---|---|---|
| Angle (5°–85°) | ANGLE slider | ↑ / ↓ or W / S |
| Power (10%–100%) | POWER slider | → / ← or D / A |
| Fire | FIRE! button | Space |
| Pause / resume | II button | Esc or P |
| Restart | RESTART (results or pause screen) | R, or Space on the results screen |

Use the Game view's aspect dropdown to test portrait (e.g. 1080×1920) and landscape (1920×1080). The UI
re-lays itself out when the orientation changes.

### Mobile builds
Switch the platform to Android or iOS in *Build Settings*; `Main.unity` is already in the scene list.
Set orientation (*Player Settings → Resolution and Presentation*) to *Auto Rotation* or *Landscape*.
**No Android or iOS build has been produced or tested yet.**

---

## 2. How it plays

Main Menu → **PLAY** → Aiming → **FIRE!** → Flying → (stopped / spiked) → Results → **RESTART** (straight back
to the cannon) or **MAIN MENU**.

* The cannon gives the cockroach's `Rigidbody2D` an initial velocity: `direction(angle) × maxLaunchSpeed × power`.
  Everything after that is real 2D physics: gravity, bouncy physics materials, continuous collision
  detection, and impulses/forces from objects. Nothing about the flight is scripted.
* The run ends when the cockroach hits spikes or stays below `stopSpeed` (0.4 m/s) while touching something for
  `stopTime` (0.8 s). Safety nets also end it if it falls out of the world or exceeds 180 s.
* Distance = furthest x reached minus the launch x, in meters (1 world unit = 1 m).
* Coins: 1 coin per 10 m (configurable), plus bonuses: TNT +3, glove +2, trampoline +1, fan +1.
  Best distance, total coins, run count and volume settings are saved with `PlayerPrefs`.

### Interactive objects
| Object | Behaviour (all values editable on the component) |
|---|---|
| **TNT crate** | Trigger. Removes most downward velocity, adds a 21 m/s blast up and forward (`AddForce`, Impulse), random spin, sooty "charred" cockroach, cartoon explosion, screen shake, sound. Also pushes nearby crates. |
| **Trampoline** | Trigger on the mat. Sets an upward speed of at least 19 m/s (or 90% of the fall speed, capped at 30) and keeps or boosts forward speed (×1.08, at least 7 m/s). Mat wobble animation, spring sound. Can be re-used. |
| **Spikes** | Trigger. Ends the run immediately and pins the cockroach (kinematic, zero velocity). Goo splat, X-eyes, results screen. |
| **Boxing glove** | Trigger zone in front of the post. Punches at 25 m/s, 28° up, with a spring-arm punch animation. |
| **Industrial fan** | Rotated trigger volume (9 m × 2.6 m, default 72°). Applies a continuous force along the airflow every physics step, fading to 35% at the end of the stream. Spinning blades and wind streaks. |
| **Brick wall / wooden crates** | Ordinary colliders with physics materials. Walls are static and bouncy; crates are dynamic and stack 1–3 high, sometimes with TNT on top. They never end the run. |

To add a new object: subclass `ObjectInteraction`, implement `Interact()` plus a static `Create()`, add an
`ObjectKind`, and register it in `ObjectFactory`'s constructor (and a weight in `WorldGenerator.PickKind`).
Detection, cooldowns, single-use logic, stats, coins and popups are handled by the base class and GameManager.

---

## 3. Project structure

```
Assets/
  Scenes/Main.unity              playable scene (one GameObject: Game + GameManager)
  Scripts/                       runtime assembly "CockroachCannon"
    Core/        GameManager, GameStateManager, GameConfig, GameBootstrap, DistanceTracker,
                 ComponentPool, Services, Compat (Unity 2022/6 API shims)
    Data/        SaveManager, RunStats + ScoreCalculator
    Art/         Painter (SDF rasteriser), ProceduralArt (all sprites), Palette
    Player/      CockroachController, CockroachAnimationController, CockroachFactory
    Cannon/      CannonController (aim, power, recoil, angle arc, trajectory guide)
    Physics/     PhysicsSetup (gravity, timestep, iterations, physics materials)
    Environment/ WorldGenerator (ground, chunk streaming), ParallaxLayer, ObjectFactory (pools)
    Objects/     ObjectInteraction (base), TNTExplosion, Trampoline, SpikeHazard, BoxingGlove,
                 IndustrialFan, SolidObstacle (walls & crates), ObjectVisuals
    Camera/      CameraFollow
    Effects/     EffectsManager (pooled particles + popups), WorldText
    UI/          UIManager (all screens), UIFactory (styled widgets)
    Audio/       AudioManager (pooled voices, volumes), SfxSynth (procedural SFX)
  Editor/        Tools menu (open scene, play, reset save)
  Tests/
    EditMode/    state machine, scoring, distance, save/reload
    PlayMode/    the 14 gameplay scenarios from the brief
```

**Deviations from the suggested layout, and why:**
* There are no `Art/`, `Audio/`, `Animations/` or `Prefabs/` asset folders, because there are no imported
  assets yet. Sprites are painted at runtime (`ProceduralArt`), sounds are synthesised (`SfxSynth`), and
  animation is code-driven (`CockroachAnimationController`). Each `*Factory`/`Create()` method plays the role
  of a prefab. Swapping in real art later only means assigning sprites/clips (`AudioManager.SetClip`); the
  gameplay code doesn't care where they came from.
* An `ObjectVisuals` helper, an `ObjectFactory`, `ParallaxLayer` and a small `Services` locator were added.
  The locator lets objects play sounds/FX/shake without knowing about GameManager.

### Tuning
Select `Game` in the scene. **GameManager → Config** exposes physics (gravity −20, fixed timestep 1/60,
iterations), cannon limits and defaults (5–85°, default 40°; 10–100%, default 85%; max speed 36 m/s),
cockroach physics (mass, bounciness, friction, drag, stop rules), scoring, world generation (chunk length,
safe zone, object counts, spawn weights, difficulty ramp, fixed seed) and the time scale.
Per-object values (blast speed, bounce speed, punch angle, fan force…) are public fields on each object
component. You can inspect and tweak them on live objects in Play mode.

### Performance notes
* Interactive objects, FX particles and popups are pooled. World chunks are recycled, and scenery is a fixed set
  of recycled sprites, so memory doesn't grow with distance.
* The ground is one wide static collider that hops forward with the camera, so there are no seams for the
  cockroach to snag on.
* The HUD only rebuilds strings when the displayed value changes. There's no `Find*`, LINQ or per-frame
  allocation in gameplay code.
* The cockroach uses `Continuous` collision detection and interpolation, so it shouldn't tunnel at 40+ m/s.

---

## 4. Implemented features
* Full loop: menu → aim → fire → fly → results → instant restart / main menu.
* Cannon with angle and power sliders (touch and mouse), a barrel that rotates to the angle, an on-screen angle
  arc and value, a power %, a short ballistic aiming guide, recoil, muzzle blast and screen shake.
* Cartoon cockroach (brown shell, 6 jointed legs, 2 springy antennae, oversized eyes, 4 mouths) with
  Rigidbody2D + CapsuleCollider2D + physics material. Physics drives its rotation.
* Animation states: IdleInCannon, Flying, Spinning, Bouncing, Exploded (charred), HitGround, Smashed
  (flattened, X eyes), Dead (legs-up twitch). Legs flail, antennae react to spin, eyes follow the flight
  direction and blink, and there's squash & stretch.
* Suburban world: sky, sun, clouds, houses, trees, fences, bushes, grass and dirt, with 4 parallax layers and
  endless chunk streaming.
* Camera: smooth horizontal follow with look-ahead, vertical follow only when the cockroach climbs, mild
  speed zoom, shake. It never scrolls back to the cannon (it may drift back at most a few meters after a
  rebound, so the cockroach stays visible).
* TNT, trampoline, spikes, boxing glove, industrial fan, brick walls and wooden crates, all using real
  collisions, triggers, impulses and forces.
* Distance, speed, best, hits and boosts in the HUD. The results screen shows final distance, best, NEW RECORD,
  coins earned (with breakdown), hits, boosts, max height and top speed.
* Persistent best distance, coins, runs and volume settings.
* State machine (MainMenu / Aiming / Flying / Paused / GameOver) with a transition table. You can't fire
  twice, a run can't end twice, pause freezes time and audio, and restart/menu fully reset physics and objects.
* Settings screen (master and SFX volume, reset progress with a confirm tap). Upgrades placeholder screen.
* Placeholder SFX: cannon, explosion, boing, punch, thud, splat, click, "wheee" scream, whoosh, results jingle,
  new-record fanfare.
* Portrait and landscape UI layouts.

## 5. Incomplete / placeholder features
* **Upgrades** is a placeholder screen. Coins are earned and saved but can't be spent yet.
* **No music.** SFX only.
* Art and audio are procedural placeholders. They're consistent and readable, but not final hand-drawn assets.
* No Animator controllers or animation clips. Animation is code-driven, which is fine for this rig, but artists
  would need clips set up later.
* No haptics, localisation, analytics, ads or IAP.
* Only one environment (suburbs).

## Testing results

**What I could and couldn't verify.** No Unity Editor (and no way to download one) was available, so
**nothing was run inside Unity.** Specifically:

| Check | Result |
|---|---|
| Runtime scripts compile (Unity 2021.3 module reference assemblies + uGUI built from Unity's source) | ✅ 0 errors, 0 warnings |
| Editor scripts + EditMode + PlayMode test code compile (plus NUnit, UnityEditor 2021.1 reference) | ✅ 0 errors |
| Procedural sprites rendered to PNG outside Unity and checked visually | ✅ all 50+ sprites and an assembled scene mock-up look correct; one clipping bug (cloud tops) found and fixed |
| Unity 6 `#if UNITY_6000_0_OR_NEWER` branches (`linearVelocity`, `linearDamping`) | ⚠️ not compiled here |
| Hand-written `Main.unity` loads | ⚠️ not verified. If it fails, press Play in any empty scene: `GameBootstrap` creates the game anyway |
| EditMode tests (state machine, scoring, distance tracker, save & reload best) | ⚠️ written, **not executed** |
| PlayMode tests for all 14 scenarios in the brief (see below) | ⚠️ written, **not executed** |
| Feel / tuning (launch speeds, bounce, stop timing) | ⚠️ chosen from ballistic maths only, **not play-tested** |
| Android / iOS build | ❌ not attempted |

The PlayMode suite (`Assets/Tests/PlayMode/GameplayTests.cs`) covers, in order: min angle + max power, max
angle + max power, default settings (and no double fire), TNT, trampoline, spikes, wall rebound without ending
the run, boxing glove, fan airflow, restart after game over, pause and resume, return to main menu, save
personal best, and 3 consecutive runs with random objects. Run them from **Window → General → Test Runner**.
They speed time up 3× and use a separate PlayerPrefs prefix, so your real save isn't touched.

## Known issues / limitations
* **Not play-tested** (see above). Expect tuning work: launch speed, gravity, bounciness, object forces and the
  stop timer are all in the inspector.
* The Main scene YAML was written by hand. Unity should accept it and re-save it in its own format. If it
  shows a missing-script warning, re-add `GameManager` to the `Game` object, or delete the object and just
  press Play (auto-bootstrap).
* `ProjectSettings/` only contains the version file and build scene list. Unity generates defaults for the rest
  (company/product name, orientation, icons, input handling). If your Unity version defaults to the **new
  Input System only**, the UI still works (the event system picks the right input module by reflection), but
  the keyboard shortcuts are disabled. Set *Active Input Handling* to *Both* to get them back.
* The test asmdefs assume Test Framework 1.1.x conventions. On Unity 6 the package auto-upgrades and should
  keep working.
* The ground is perfectly flat, with no slopes or ramps yet.
* The camera allows up to ~5 m of backtracking after a big rebound so the cockroach stays on screen, which is a
  compromise between "never go back" and "always visible".
