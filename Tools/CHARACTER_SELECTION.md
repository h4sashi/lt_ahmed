Character selection is authored in `Assets/Scenes/Game_Menu.unity` under
`Canvas/CharacterSelection`. Enter Play mode and use the Character action or a
portrait shortcut on the home menu.

The screen uses native uGUI objects and the supplied character atlas and outpost
background. Its reference frame is 1672 × 941, scaled to the device safe area.
The roster supports pointer/touch scrolling, a draggable scrollbar, role filters,
keyboard arrows, preview, purchase, and persistent selection. Shop and Settings
use the existing destinations. Skills reveal informational fieldcraft notes.

The existing 12 character names, models, prices, ownership and save indices are
preserved. The atlas supplies the small roster portraits; every central preview,
including Ahmed, renders the actual selected body and its configured `extraItems`
from `PlayerCharacterSelect`, including shared active equipment, using the existing
`CharacterSelector` on Menu Manager.
A transparent render texture puts the live model in front of the outpost image.
The close head-and-shoulders framing follows the animated head and leaves room
for hairstyles and helmets; leaving the screen restores renderer
layers and animator culling settings. Layer 30 is reserved for the preview and is
included in the Performant, Balanced and High Fidelity URP renderer masks. Dossier
roles, levels, ratings and descriptions are editable on CharacterSelectionScreen.
These presentation values do not modify gameplay mechanics.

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
meshes, shared animator, materials and cached URP packages. It checks all twelve
outfits, transparent preview rendering, navigation, ownership and preview cleanup:

    python3 Tools/prepare_character_selection_validation.py
    /Applications/Unity/Hub/Editor/6000.2.6f2/Unity.app/Contents/MacOS/Unity \
      -batchmode -projectPath /private/tmp/lt-ahmed-takedown-validation \
      -executeMethod CharacterSelectionValidation.Run \
      -logFile /private/tmp/lt-ahmed-character-validation.log

Results: `/private/tmp/lt-ahmed-character-result.txt`. Preview captures:
`/private/tmp/lt-ahmed-character-<width>x<height>.png`.

`Tools/install_character_selection.py` can transfer the Unity-authored hierarchy
from the isolated fixture into Game_Menu while retaining unrelated scene data.
