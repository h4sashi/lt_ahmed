# Keyboard Kamikaze — Signals campus

Open `Assets/Scenes/KEYBOARD KAMIKAZE 1.unity` and press Play. The mission uses
the existing joystick, right-side camera gestures, and takedown skill wheel.
Eliminate the seven operatives and return to the marked helipad extraction point.
Extraction is gated by the guards, player proximity, pause state, and player health.

[Campus overview](KeyboardCampus-overview.png) · [Player camera](KeyboardCampus-player.png)

Validation passed: [67 native checks](KeyboardCampus-validation.txt) and
[44 complete navigation paths](KeyboardCampus-routes.txt). The saved scene was
reopened before the gameplay checks.

The level was curated after inspecting and rendering GENESIS OF BREATH, PAPER
TRAIL PROTOCOL, WINDPIPE SURREAL, MEMO MELTDOWN, BOARDROOM BREACH, and the current
KEYBOARD KAMIKAZE 1. Genesis supplied the reference for tropical cover and military
landmarks. Paper Trail supplied the reference for furnished office interiors.
Memo Meltdown and Boardroom Breach showed the existing office/vehicle vocabulary.
The new layout connects those ideas within one bounded campus.

The [native survey](KeyboardCampus-survey.txt) records scene actors, hierarchy,
objectives, and candidate asset dimensions. The [asset comparison](KeyboardCampus-comparison.json)
records referenced prefab counts, including inactive reference objects.

| Asset pack | Role in this level |
| --- | --- |
| LowPolyOfficeInterior | Operations HQ, reception, analysis workstations, briefing room, records, glass partitions, windows, and furnishings |
| PolygonMilitary | Checkpoint, motor pool, helicopter landing area, transport vehicles, tent, and tactical props |
| PolygonBattleRoyale | Cargo yard, containers, pallets, supply crates, generator, communications tower, fencing, and concrete foundations |
| Lowpoly Style | Tropical terrain, palms, garden landscaping, rocks, and the outer landscape |

The central checkpoint/courtyard is the exposed approach. The west garden offers
cover and a side entrance into analysis. The east cargo yard provides solid
cover and access to communications and the HQ's east entrance. The seven guards
have local patrols rather than sharing distant waypoints. The HQ has cutaway
walls and an elevated fascia so the gameplay camera can see the player inside.

Visible props have fitted collision. The cargo and vehicle placement uses visible
LOD0 geometry, avoiding displaced lower-detail meshes in imported variants.
Palms inside the campus have trunk colliders rather than canopy-sized boxes.
The tent keeps its original mesh collider. The ground is continuous; fencing
and physical perimeter boundaries prevent walking onto the background terrain.

The current player, animations, HUD, health, pause, pickups, score, and mission
completion screen are retained. The level starts directly without relying on
the former intro timeline. Extraction uses `OfficeMissionFlow`; completion is
recorded only after the player returns. The existing campaign build slot points
to this working scene, including its current scene GUID.

Generated navigation and materials are in `Assets/Scenes/KeyboardCampus`.
The editor menu **Tools > Lt Ahmed > Campus > Rebuild Keyboard Kamikaze 1**
recreates the authored layout and patrols. Save custom work separately before
using that command. After manually changing colliders, rebake the environment's
NavMeshSurface and recheck paths.

`CampusLevelBuilder.BatchBuild` rebuilds, saves, reopens, and playtests the scene
in an isolated project. `CampusLevelBuilder.BatchValidate` tests a saved scene.
The native checks cover saved patrol assignments, all four asset packs, bounded
navigation, movement through the real joystick, takedown-wheel hold/cancel/tap,
guard patrol movement, wall occlusion, open doorways, damage/healing, pause/resume,
seven real paired takedowns, kill counting, and the final extraction screen.

`Tools/CampusSurvey.cs` is the read-only survey harness used in the isolated
project. Existing levels are inspected and rendered without saving changes.
