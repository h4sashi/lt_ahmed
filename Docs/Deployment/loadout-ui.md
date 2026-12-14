# Mission deployment presentation

All campaign mission entry points use the same pre-mission presentation. The reference palette, Barlow Condensed typography, cut-corner cards, yellow selection borders, buttons and outpost environment come from the existing Shop UI. `Assets/Resources/DeploymentCatalog.asset` binds the shared art, character catalogue and nine gameplay weapon objects so Continue, Next and Retry work without a menu-scene dependency. Another game's presentation can supply the same data contract with its own catalogue and art; this change does not merge inventories or currencies between games.

The Operative and Weapon tabs show included and authenticated-owned items only. The Takedowns tab keeps the included stab/choke and locked pack discovery from the existing flow. A 3D preview displays the selected operative or weapon; slot selection controls the starting move. Portrait and landscape use the same visual language and safe-area bounds, with a scrollable collection and fixed Deploy/Back controls.

Selections are drafts until Deploy. Back restores the previous scene/time scale and does not commit draft equipment. Deployment rechecks the current account, mission access and equipment ownership. Normal Shop selectors, mission preparation and gameplay all use `EquipmentLoadout` stable IDs. Preferences are scoped to the same profile hash as the takedown loadout. Legacy shared selections migrate for at most one authenticated profile; a startup guest cannot claim them. Saved preferences cannot create ownership, and unavailable inventory falls back to the included operative/weapon without erasing a stored paid choice during a temporary sync gap. Existing paid prices and database records are unchanged; this UI task needs no SQL migration.

The existing held attack control renders only equipped moves. Adjacent tiles have a 16-unit gap; two moves use a shorter radius and hide the unused quarter-circle guides. One, two and three options retain the same order and upper-left placement, with safe-area scaling and existing drag/release selection.

Validation:

- `dotnet run --project Tools/Economy/LoadoutValidation/LoadoutValidation.csproj`: production equipment/takedown policy, account isolation, tampered/unowned IDs, atomic save, revoked/unsynced inventory and one/two/three-move geometry.
- `node Tools/Deployment/validate-presentation.mjs`: shared Shop GUIDs, stable weapon IDs and gameplay model object references.
- Unity: Tools / Lt. Ahmed / Deployment / Validate Presentation Assets.
- Unity: Tools / Lt. Ahmed / Deployment / Capture and Validate Screens. The capture runs only when no user Play session is active, returns to Edit mode, and restores the Game view resolution/remote device setting. It checks real tabs, model textures and cancelling draft choices, and writes screenshots/results to `Library/DeploymentValidation`.

For device acceptance, equip an owned paid character/weapon, deploy and verify the gameplay models match; repeat via Continue, Next and Retry. Check app-resume/account switching, offline included choices, landscape/portrait safe areas, and hold/drag/release with two moves. Database/ownership grants are not altered by this screen.
