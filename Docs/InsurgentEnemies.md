# Enemy visual replacement

## Current four-model runtime roster

The four models in `Assets/Model/Ahmed New Models/Enemies` now replace combat
enemy visuals when a scene loads: **Asawana**, **Taliban**, **FaceOff**, and
**Bigman**. `Assets/Resources/EnemyModels.asset` references the generated visual
prefabs, normalized meshes, humanoid Avatars, materials, and rifle grips.

Each scene has its own shuffled four-entry deck. Every four assignments use
all four models before another shuffle; scenes with fewer enemies use a subset.
Inactive waves choose their model when activated. Reloading a scene creates a
fresh shuffle. The shared Terrorist prefab also carries the replacement
component, so enemies instantiated from it receive a model before AI starts.
The scene-load hook covers unpacked NPCs, including GHOSTS & GEARS.

The rollout audit finds 628 shared prefab instances across 32 scene files,
including recovery/demo scenes. Campfire actors in Game_Menu retain their
original low-poly soldier bodies, costumes, seated/cooking controllers, and
bone-parented interaction canvases. Camp actors have no runtime model
replacement components. The standing hostage and character-selection display
also retain their authored visuals.

Replacement preserves the original root, Animator component/controller, AI,
navigation, colliders, patrols, weapons, muzzle effects, minimap layers, view
cone, and interaction objects. The imported skeletons are converted into unit
scale rigs with their original bind geometry. Each generated Avatar has eight
victim contact calibrations; existing player and Insurgent calibrations remain.
Materials use URP Lit with the supplied base-color and normal textures.

Combat body renderers use the Enemy layer so the existing red through-wall
silhouette covers the head, torso, arms, and legs on all four models. Camp
companions retain their authored body layers. The silhouette material has no
texture mask, giving uniform red transparency across different model UVs.
Both enemy passes are enabled in every quality renderer.

These source models have one detail tier (4,901–9,301 triangles). The existing
distant cull remains and includes the rifle; the retired Insurgent's three
reduced-detail tiers are not used by the new bodies. Check crowded-scene phone
performance separately. Anti-aliasing and minimap settings are unchanged.

[Combat preview](EnemyRoster.png) ·
[Full-body silhouette preview](EnemySilhouettes.png) ·
[Saved validation results](EnemyRoster-validation.txt)

Use **Tools > Lt Ahmed > Build Enemy Model Roster** to rebuild the generated
assets and victim contacts. Generated asset GUIDs stay stable on rebuild.

Native checks use the actual shared enemy, unpacked enemy, controllers,
meshes, weapons, and clips in an isolated project:

```sh
python3 Tools/prepare_enemy_roster_validation.py
/Applications/Unity/Hub/Editor/6000.2.6f2/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics -projectPath /private/tmp/lt-ahmed-takedown-validation \
  -executeMethod EnemyRosterValidation.Validate \
  -logFile /private/tmp/lt-ahmed-enemy-assets.log
/Applications/Unity/Hub/Editor/6000.2.6f2/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics -projectPath /private/tmp/lt-ahmed-takedown-validation \
  -executeMethod EnemyRosterValidation.RunGameplay \
  -logFile /private/tmp/lt-ahmed-enemy-gameplay.log
```

Checks cover distribution, retained support objects, native animation skinning,
all 32 model/takedown combinations, weapon drops, corpse pickup/put-down, and
active/inactive scene initialization. `RunLivePreview` (without `-nographics`)
captures the models after normal animation/render frames; an immediate editor
camera snapshot can contain stale skinning data. Results and captures are in
`/private/tmp/lt-ahmed-enemy-roster`. This is not an Android device playtest.

`EnemySilhouetteValidation.Run` (without `-nographics`) renders all four bodies
behind an opaque wall using the project's enemy passes in each quality
renderer, with MSAA off and at 4x. It checks red coverage in four vertical body
bands per model. The fixture omits unrelated outline/blur features from this
focused rendering check.

`EnemyRosterValidation.Build` regenerates the assets before validating them.
`Tools/install_enemy_roster.py --apply` transfers validated assets from the
fixture while merging only the new victim contacts.
`Tools/wire_enemy_roster.py --apply` attaches the shared enemy prefab component
and removes camp model replacements without resaving unrelated scene records. Both commands back up
existing files and support a default audit-only run.

## Previous Insurgent migration

The ArtStore3D **Insurgent (Urban)** character replaces the old PolygonMilitary
terrorist visuals in all 31 scenes that contain those enemies: 622 shared prefab
instances and the independent enemy in `GHOSTS & GEARS`.

`Assets/Prefabs/Terrorist.prefab` keeps its original path, GUID and gameplay
component IDs so existing scene and spawn references continue to resolve. Its
hierarchy name is now `Insurgent`. The new Body, Hat and Mask use the pack's URP
material and humanoid avatar. All visual children use enemy layer 6. The existing
rifle, muzzle flash and firing origin are retained; the rifle is attached to the
new right hand with its grip calibrated in a common humanoid pose.

Root transforms, controllers, agents, colliders, patrol routes, combat settings,
detection, minimap icons and takedown integration retain their authored values.
Old visual overrides were removed from scene instances. Vendor demo characters
and ZDomain zombies are outside this replacement.

## Validation

Unity 6000.2.6f2 loaded both the shared prefab and the independent enemy and
retargeted all 13 controller clips on each (26 checks). Checks include animated
bone movement, baked skin validity, materials/mesh bindings, enemy layers, rifle
parenting, firing origin, colliders and navigation agents. The migration also
checks that it introduces no missing local references and that a second run
reports zero pending changes. Combat scripts are not executed in this isolated
asset fixture; full level playtesting is separate.

Prepare and run the asset checks while the isolated project is closed:

```sh
python3 Tools/prepare_insurgent_validation.py
/Applications/Unity/Hub/Editor/6000.2.6f2/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics -projectPath /private/tmp/lt-ahmed-insurgent \
  -executeMethod InsurgentVisualValidation.Validate \
  -logFile /private/tmp/lt-ahmed-insurgent-validation.log
```

The result is `/private/tmp/lt-ahmed-insurgent/validation-result.txt`.
`InsurgentVisualValidation.Preview` renders a grip/appearance preview when run
without `-nographics`; the isolated preview uses a built-in shader with the real
textures. The game continues to use the supplied URP material.

For rig regeneration, run `InsurgentVisualValidation.BuildSource`, then
`python3 Tools/replace_enemy_visuals.py` to audit, or add `--apply` to migrate.
The migration backs up every changed file outside the project before writing.
`Tools/Fixtures/InsurgentMigration.json` records scene coverage and removed visual
IDs so subsequent audits can identify obsolete overrides.

## Optimized insurgent LODs

The updated FBX supplies Body, Hat and Mask at three detail levels. The shared
combat prefab and the independent GHOSTS & GEARS enemy now use one LODGroup each.
All 623 placed enemies inherit this setup without changing their gameplay root
or prefab references.

| Tier | Character triangles | Screen-relative transition |
| --- | ---: | ---: |
| LOD0 | 6,160 | 0.16 |
| LOD1 | 3,079 | 0.055 |
| LOD2 | 1,816 | 0.003 |

These triangle counts exclude the retained rifle. It participates in every tier
and culls with the body. The far character tier uses about 70.5% fewer triangles
than LOD0. UI, minimap icons, detection and combat components are outside the
LODGroup. Transitions use no crossfade to avoid drawing two skinned tiers at
once. The existing quality-setting LOD bias of 0.4 is preserved.

The optimized export added a `Group` skeleton wrapper and changed rest rotations.
Its stale humanoid description was rebuilt, the gameplay skeleton retained its
component IDs while adopting the new rest transforms, and all nine skins were
bound to it. Extra unweighted export leaf bones are omitted. The rifle grip and
paired-takedown contact data were recalibrated. Root scale and placement remain
unchanged.

Validation in Unity 6000.2.6f2:

- Both combat enemy variants loaded with valid humanoid avatars and nine bound
  skins. All 13 controller clips were checked on both, baking every skin.
- Rendered LOD0, LOD1 and LOD2. Automatic orthographic-camera selection matched
  forced tiers at LOD bias 0.4; extreme-distance culling left no floating rifle.
- All 48 player/takedown combinations passed **654 runtime checks**, cycling
  through the three enemy tiers, including contact placement, phase recovery,
  pause/resume, cancellation, and scoring.
- Gameplay/animation/collision/UI records and prefab-instance overrides were
  compared with the pre-LOD files; migration auditing reports no pending changes.

`Tools/setup_insurgent_lods.py` audits the rollout and accepts `--apply` to write
backed-up changes. Its source is the isolated fixture's
`Assets/OptimizedInsurgentVisual.prefab`; `InsurgentLodValidation.Export` rebuilds
that source and writes a neutral-pose rifle attachment. An optional
`Assets/PreviousInsurgent.prefab` with the previous valid avatar can provide the
grip baseline during a future rig migration; otherwise the current combat
prefab is used. After applying a rig update, rebuild the takedown contact asset
with **Tools > Combat > Calibrate Takedowns For Character Roster**.

The existing asset checks use `python3 Tools/prepare_insurgent_validation.py`,
then `InsurgentVisualValidation.Validate` or `.Preview` in the isolated project.
The latter now writes `insurgent-lod0.png` through `insurgent-lod2.png` and
`lod-camera-result.txt` under `/private/tmp/lt-ahmed-insurgent`.
