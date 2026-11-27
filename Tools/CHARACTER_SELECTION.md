Character selection is authored in `Assets/Scenes/Game_Menu.unity` under
`Canvas/CharacterSelection`. Enter Play mode and use the Character action or a
portrait shortcut on the home menu.

The screen uses native uGUI objects and the supplied character atlas and outpost
background. Its reference frame is 1672 × 941, scaled to the device safe area.
The roster supports pointer/touch scrolling, a draggable scrollbar, role filters,
keyboard arrows, preview, purchase, and persistent selection. Shop and Settings
use the existing destinations. Skills reveal informational fieldcraft notes.

For testing, select **Menu Manager** in `Game_Menu`, find its `CharacterSelector`
component, and enable **Shop Debugging > Free Characters For Testing** in the
Inspector. Every character can then be equipped without credits or saved purchase
unlocks. The toggle works before Play and live during Play, including the dossier
screen. Turning it off restores normal ownership and prices; existing purchases
are preserved. It applies only in the Editor and Development Builds and defaults
to off. Equipped selections still save normally so you can test them in missions.

The selectable roster is **LT. AHMED**, **DIAL**, **LOWTIDE**, **ROOK**, **SWITCH**, **YAAZ**, **KENJI**, **PAPYRUS**, **OCTANE**, **TAJI**, and **KAIRO**, sourced from
`Assets/Model/Ahmed New Models`. Both the legacy CharacterSelect controls and the
Character Selection dossier use the same eleven entries. Home shortcuts, roster
portraits, labels, filters, and live model previews use these actual characters.
Ahmed is free; Dial and Lowtide retain the former second/third slot prices of
800 and 1000 credits. Rook is an Assault Operative and costs 1200 credits.
Switch is a Tactical Specialist and costs 1400 credits. Its dossier appears under
SPECIALIST. Yaaz is a Support Specialist and costs 1600 credits; its dossier appears
under SUPPORT. Kenji is an Infiltration Specialist and costs 1800 credits; his
dossier appears under SPECIALIST. Papyrus is a Recon Operative and costs
2000 credits; the dossier appears under OPERATIVE. Octane is a Mobility Specialist
and costs 2200 credits; the dossier appears under SPECIALIST. Taji is an Assault
Operative at 2400 credits under OPERATIVE. Kairo is a Recon Specialist at
2600 credits under SPECIALIST. The roster scrolls to the selected row when using a home shortcut,
keyboard navigation, or reopening the equipped character's dossier.
Existing ownership for the original three slots is migrated to stable
character IDs; Rook, Switch, Yaaz, Kenji, Papyrus, Octane, Taji, and Kairo do not inherit old numeric-slot purchases.
Selection saves both `SelectedCharacterId` and the legacy numeric
`SelectedCharacterIndex`; obsolete indices fall back to Ahmed.

`Assets/Resources/PlayableCharacters.asset` is the shared catalog. It references
normalized humanoid prefabs in `Assets/Prefabs/PlayableCharacters`, textured URP
materials, and rendered portraits in `Assets/Sprites/PlayableCharacters`.
`Tools > Lt Ahmed > Use Ahmed New Models Roster` creates missing roster assets and rewires
the menu while preserving existing materials, portraits, prices, models, dossier values,
preview settings, and authored layout. It grows dossier rows and home portrait shortcuts
to match the catalog. The eleven home shortcuts use a six-column, two-row grid with
44 × 44 portraits separated by one pixel, with fitted equipped outlines. Home labels
and the navigation chevron fit beside the expanded grid.
Source folder names are matched without regard to case. If a character
folder has no matching `<name>.fbx`, setup accepts its sole FBX without renaming it.
Normal textures ending in `Normal_Bake` are supported alongside `normal`.
Roster setup also adds missing paired takedown contact calibration for new humanoid
avatars, preserving existing calibration data. Replacing a source FBX is detected
when a generated prefab has a missing avatar or no longer depends on the current
source. Setup rebuilds its prefab, portrait, menu preview, and contact calibration
while preserving the character ID, price, dossier, and generated asset GUIDs.
Kenji now uses `Kenji/kenji.fbx`; existing Kenji unlocks and saved selections carry over.
Dial, Lowtide, Rook, Switch, Yaaz, Kenji, Papyrus, Octane, Taji, and Kairo use explicit
humanoid mappings for their original skeletons; source meshes and skins stay intact.

On gameplay players, CharacterActivator loads this catalog before PlayerScript
initializes. PlayerScript also adds a missing activator during Awake on tagged
players in older mission scenes, before caching the selected Animator.
It swaps only the visible character model, uses the existing player
animation controller, fits the model to the existing collider, and attaches the
selected dagger to the new right hand. Health, audio, minimap, navigation, camera
and ability support objects stay on the existing player root. PlayerScript,
PlayerHealth, and hostage interactions use the selected model's Animator. Legacy
activators on non-gameplay objects keep their original behavior.

The live preview follows humanoid head/neck bones across the source skeleton naming schemes.
The modern home CanvasGroup remains non-interactive while a section page is open,
so invisible home controls cannot intercept roster clicks after page transitions.
The focused native pointer regression is `AhmedMenuRegressionValidation.Run`,
prepared with the same character-selection fixture below. It uses the actual
modern home prefab and authored roster, clicks and equips all eleven entries,
then verifies that returning home restores its input. It can run with `-nographics`.
Layer 30 is reserved for previews and is included in the Performant, Balanced and
High Fidelity URP renderer masks. Leaving the screen restores renderer layers and
Animator culling settings. Dossier ratings describe the UI and do not alter gameplay.

Select `Canvas/CharacterSelection` in Game_Menu, then expand **3D Character
Preview > Preview Settings** on `CharacterSelectionScreen` in the Inspector.
Settings apply live while the character screen is open. Make persistent changes
outside Play mode and save the scene; Unity reverts Play mode edits on exit.

| Control | Default | Adjustment |
| --- | --- | --- |
| Zoom | 1 | 1.25 closer; 0.8 wider. Orthographic camera distance does not control zoom. |
| Portrait Offset | (0, 0) | Positive X moves the character right; positive Y moves it up. Try steps of 0.02. |
| Camera Yaw / Pitch | 0 / 0 degrees | Try yaw 15 for another side angle, pitch 5 for a view from above. |
| Headroom | 0.22 | Space above the head; selected headgear is always included. |
| Shoulder Depth | 0.16 | Increase to include more upper torso. |
| Light Enabled | On | Toggles the preview's directional key light. |
| Light Intensity | 1.6 | Try 0.8 softer, 2.2 brighter. Scene lights can also illuminate the character. |
| Light Color | RGB (1, 0.8, 0.58) | Warm gold; use (1, 1, 1) for neutral white. |
| Light Angles | (25, -30, 0) degrees | Relative to the camera; X changes elevation, Y changes side. |
| Light Shadows / Shadow Strength | None / 1 | Choose Hard or Soft for self-shadowing; strength is 0–1. |

The dynamically created `Character Dossier Preview Camera` and `Character
Dossier Key Light` are driven by these settings each frame. Edit the screen's
Preview Settings to retain control of their values.

Use `Tools > Lt Ahmed > Setup Character Selection` in Unity to rebuild the
editable hierarchy from the atlas. This replaces the generated screen, including
any layout edits and dossier values on it; Unity Undo restores the previous one.

Native validation uses the existing isolated project with the actual character
meshes, shared animator, materials and cached URP packages. It checks all eleven
models, transparent preview rendering, navigation, ownership and preview cleanup, plus stable saved IDs, gameplay model swaps, retained support
objects, dagger attachment, the existing animation/takedown states, and Rook's unlock,
saved selection, fourth home shortcut, and equipped portrait. It also checks Switch's
unlock, persistence, fifth shortcut, roster scrolling, home portrait layout, and gameplay rig.
Yaaz checks cover the sixth shortcut, support filter, unlock and save persistence,
roster scrolling, grid layout and outlines, gameplay rig, and existing animations.
Kenji checks cover the seventh shortcut, specialist filter, unlock and saved ID,
preview rendering, gameplay rig, hand attachment, and existing animations.
Papyrus checks cover the eighth shortcut, operative filter, unlock and saved ID,
preview rendering, gameplay rig, hand attachment, and all eight takedown calibrations.
Octane checks cover the ninth shortcut, specialist filter, unlock and saved ID,
preview rendering, gameplay rig, hand attachment, and all eight takedowns.
Taji and Kairo checks cover role filters, unlock prices, saved IDs, home shortcuts
and equipped portraits, roster scrolling, transparent previews, gameplay rigs,
dagger attachment, and all eight takedowns:

    # Bootstrap the isolated project if it does not exist yet.
    python3 Tools/prepare_player_controls_validation.py
    python3 Tools/prepare_character_selection_validation.py
    /Applications/Unity/Hub/Editor/6000.2.6f2/Unity.app/Contents/MacOS/Unity \
      -batchmode -projectPath /private/tmp/lt-ahmed-takedown-validation \
      -executeMethod CharacterSelectionValidation.Run \
      -logFile /private/tmp/lt-ahmed-character-validation.log

Results: `/private/tmp/lt-ahmed-character-result.txt`. Preview captures:
`/private/tmp/lt-ahmed-character-<width>x<height>.png`.

`Tools/install_character_selection.py` can transfer the Unity-authored hierarchy
from the isolated fixture into Game_Menu while retaining unrelated scene data.
