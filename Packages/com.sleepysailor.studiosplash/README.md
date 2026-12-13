# Sleepy Sailor Interactive — Studio Splash v1.0.0

A local Unity Package Manager (UPM) package built from the studio's two approved transparent 1280 × 720 motion idents. No VideoPlayer, no movie files or codec required at runtime.

## Quick install (Unity 2022.3 LTS or Unity 6 target)

1. Extract the ZIP somewhere permanent on your computer (outside your project's Assets folder is fine). Do not delete the extracted package while Unity references it.
2. Open the game project, then **Window > Package Manager** (Unity 6 may show **Window > Package Management > Package Manager**).
3. Press **+ > Add package from disk** / **Install package from disk** and choose `com.sleepysailor.studiosplash/package.json`. Alternatively, install the included standalone `.tgz` via **Add package from tarball** if your Unity version supports it.
4. Wait for scripts to compile. Make sure Unity UI (uGUI) is installed. The package declares it as a dependency.
5. Open **Tools > Sleepy Sailor > Install Studio Splash**.
6. Leave **Editable motion (approx.)** unchecked for the approved motion. Choose the edition, optionally select your next scene asset, then click **Generate Prefabs & Animation Clips** or **Generate & Install Startup Scene**.
7. Open the generated splash scene or drag the appropriate prefab into your own startup scene. Play it. Run **Tools > Sleepy Sailor > Validate Generated Assets** to check bindings and lengths.

Native `.anim`, `.controller`, and `.prefab` files are generated inside Unity, not pre-serialized in the ZIP. The installer uses editor APIs rather than hand-writing Unity YAML. The source package is reusable in any project. Unity itself was not available to run here; perform the validation and playback tests below before shipping.

## Generated assets

```
Assets/SleepySailor/StudioSplash/Generated/
  Animations/
    StudioIntro_Dark_Faithful.anim / .controller
    StudioIntro_Light_Faithful.anim / .controller
    StudioIntro_Dark_Editable.anim / .controller
    StudioIntro_Light_Editable.anim / .controller
  Artwork/                    # imported alpha sprites and editable pieces
  Prefabs/
    StudioSplash_Dark_Faithful.prefab
    StudioSplash_Light_Faithful.prefab
    StudioSplash_TransparentDark_Faithful.prefab
    StudioSplash_TransparentLight_Faithful.prefab
    StudioSplash_Dark_Editable.prefab
    StudioSplash_Light_Editable.prefab
    StudioSplash_TransparentDark_Editable.prefab
    StudioSplash_TransparentLight_Editable.prefab
  Scenes/                     # optional installed startup scene
```

### Which edition?

- **Dark:** cream/white artwork on a black full-screen UI background.
- **Light:** black artwork on a white full-screen UI background.
- **TransparentDark:** cream/white artwork with no UI background; for dark content behind it.
- **TransparentLight:** black artwork with no UI background; for white or light content behind it.

All variants retain the red flag, red banner and white INTERACTIVE type. To composite inside a game, drag a transparent prefab into the scene and leave `nextScene` empty. Its overlay Canvas sorts above normal content (sorting order 1000); adjust as needed. Transparency means no background graphic, not an alpha-enabled OS window. A standalone splash scene includes a camera with black or white clear color appropriate for the edition.

### Two animation modes

**Faithful (default):** decoded 135 frames per theme from the original ProRes 4444 MOVs in the two ZIP archives. Transparent margins are cropped, identical sprites deduplicated, and sprite references plus stepped RectTransform position/size curves reproduce original placement and timing. All visible RGBA bytes were checked against decoded source frames before import. 30 FPS, 4.5 seconds including final hold. Image decoding is not required at runtime. Texture import/color-space sampling and display resolution may introduce minor rendering differences.

**Editable:** separately extracted final-pose mascot, flag, 3 sleep symbols, 12 individual letters, and INTERACTIVE banner, with a separate red reveal disc. Native transform/opacity/scale curves approximate the original animation. The final artwork uses the original final frame; moving layers separately is an artistic reconstruction and not identical to the source reveal. Use this edition if you want to adjust choreography; use Faithful when visual integrity is the priority.

## Inspector & lifecycle

- `Background Mode`: Black, White, Transparent or Custom. Select the matching prefab for artwork contrast; this field changes only the backdrop, not artwork colors.
- `Logo Scale`: defaults to 0.5 for half-size artwork centered on screen; 1 restores the source size. Decrease to shrink; reference stage stays 1280×720 with CanvasScaler Expand and centered layout, preserving aspect ratio on other displays.
- `Play On Awake`: automatically calls `Play()` on Start. Disable for manual playback. A fresh prefab begins hidden/blank.
- `Allow Skip`: permits calling `Skip()` while playing; no automatic input hooks are added. Wire a button or your own input action to it. Skip settles on the final pose.
- `Next Scene`: full Assets scene path or unique scene name in the active scene list. Empty means animation-only. Invalid/missing/current scene warns and plays without transition.
- `Preload Next Scene`: begin async loading while the intro plays, then activate on completion. Disable for a simple transition after animation. Unity cannot cancel a queued scene load; disabling the prefab during a preload releases its activation gate.
- `On Completed`: UnityEvent raised after final pose and scene activation request (not a scene-loaded callback). Connect to your own startup/bootstrap logic if desired.

The Animator runs using unscaled time and does not loop. A 6.5-second runtime watchdog prevents a broken animation binding from holding a scene transition forever. `Play()` can be called again in animation-only mode after completion. Runtime scene loading uses LoadSceneMode.Single; games with custom boot pipelines should leave Next Scene blank and use the completion event instead.

## Startup scene integration

If installing a startup scene, select your destination scene and leave Add startup to scene list enabled. The installer puts the new scene first in EditorBuildSettings.scenes and enables the selected destination if necessary. Existing user scenes are retained in their order, except earlier generated startup scene entries are removed (their files remain). In Unity 6 verify **File > Build Profiles > Scene List**, especially profiles overriding the global list. In Unity 2022.3 verify **File > Build Settings > Scenes In Build**. For a native Unity splash setting, configure Player > Splash Image according to your Unity version/license. This ident plays once Unity loads the startup scene, not during engine initialization.

## Edit the animation

Open a generated prefab, select `Stage/Motion` (Animator), then open **Window > Animation > Animation**. The Faithful clip uses a single UI Image plus sprite and stepped rect keys. The Editable clip has separate children for every letter/graphic and uses position/alpha/scale curves. Don't rename animated children unless updating bindings. Duplicate the generated clip/controller/prefab before major edits. Generation reuses existing files without overwriting; to rebuild from source, back up and remove the generated output folder first. Keep package and generated assets with their .meta files in version control.

## Performance

Cropped faithful sprites use about 21 MiB uncompressed RGBA pixel storage for Dark and 20.7 MiB for Light, before Unity texture/driver overhead. Only assets referenced by your chosen prefab/scene should be included in a normal build (do not place all variants in Resources or reference all at once). The editable version uses much less texture memory; if appropriate on mobile, profile and apply platform-specific compression with alpha, then compare edges against the reference. Default import uses uncompressed RGBA, no mipmaps and bilinear filtering to prioritize logo fidelity. No runtime allocations from a frame decoder; Animator and UI still have normal runtime costs.

## Smoke test before release

1. Generate assets; confirm Console has no errors and run Validate Generated Assets.
2. Play each faithful theme at 1280×720. Compare against the corresponding original MOV; check first/last frame, timing and red banner.
3. Test transparent variants over contrasting UI or footage; check no visible rectangle and correct lettering contrast.
4. Resize game view (16:9, ultrawide, portrait); confirm centered uniform scaling and full background coverage. Portrait has a smaller landscape-safe logo by design.
5. Set Time.timeScale=0 in animation-only test and verify playback still completes.
6. Test next-scene valid, missing, and manual/skip cases; verify no stuck splash. Verify active Build Profile and actual player build.
7. Profile memory on your lowest target Android/iOS device and validate UI render pipeline and color space in the actual game.

Target compatibility: Unity 2022.3 LTS and Unity 6, uGUI, Built-in/URP/HDRP via Screen Space Overlay. No editor compilation or player build was run in the creation environment; the smoke test is required. No GitHub repository was created or changed. You may commit this package directory to a private repo for reuse via a UPM Git URL.
