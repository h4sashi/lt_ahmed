# Imported takedown shop

`Game_Menu` loads `Assets/LtAhmedTakedownsUI/Resources/LtAhmedTakedownShop.prefab`
through `NewMenuManager`. Shop opens the imported takedown layout; Weapons opens
the existing weapon selector with the imported navigation bar. Main Menu and Escape
return home. Bundles opens the [imported bundle shop](BundleShop.md).

The original artwork, Barlow Condensed fonts, 1672 × 941 composition, pack cards,
move rows and playback bar come from the imported layout reference. The screen
fits inside the menu's existing safe area. Decorative graphics do not intercept input.

## Catalog and purchases

Edit `Assets/LtAhmedTakedownsUI/Resources/TakedownShopCatalog.asset` to configure
coin prices and pack contents. A negative price means unavailable; it never
initiates a wallet transaction. Silent Approach uses the imported 600-coin price.
Close Quarters and Blade Work have no configured prices; their sample dollar
prices are not used. Rebuilding the UI preserves the catalog's configured data.

Initial move grouping:

| Pack | Existing Animator IDs |
| --- | --- |
| Silent Approach | Head Stomp (2), Neck Break (5) |
| Close Quarters | Reverse DDT (3), Karate Chop KO (6), Sleeper Choke (7) |
| Blade Work | Grab Flip Stab (1), Spin Stab (4), Clavicle Stab (8) |

Purchases call the existing `CurrencyManager.Purchase` flow. Signed-in wallet
spending therefore uses the existing account transaction; guests use the local
wallet. Ownership is saved locally in PlayerPrefs, scoped to the rewards service's
account ID or guest. Like the existing character/weapon purchases, this does not
add a server inventory or cross-device ownership restore.

Ownership is recorded only after a successful wallet response. Repeated requests
for the same pending/owned pack cannot debit twice. The purchase captures its pack
and account scope before waiting, so changing selection or closing the screen does
not grant a different pack. Insufficient coins and unconfigured prices disable Buy.

Purchased packs enable their matching existing PlayerScript entries at mission
startup. Other authored scene settings, the paired-takedown master switch, Animator
state validation, radial choices and combat behavior are retained. Already enabled
moves stay available; this integration does not introduce new locks on existing play.

## Animation previews

The background is a real, editable 3D outpost assembled from the existing
Polygon Battle Royale and Polygon Military assets: containers, cargo, a guard
tower, perimeter fencing, trees and distant hills. There is no Los Santos asset
set in this project. The original background PNG is retained as reference only;
the shop prefab no longer uses it. Imported UI artwork, fonts, thumbnails and
control positions remain over the rendered environment.

`TakedownPreviewOutpost.prefab` contains the set, textured concrete ground and three local
lights. Amber backlighting, a cool fill, soft cast shadows and a camera-specific
sunset sky establish the dusk palette. A separate volume layer provides restrained
color grading, bloom and distance blur without processing the UI. Scene light
masks are restored when leaving the preview; menu lighting and global render
settings are preserved.

Both stripped preview actors play their real paired clips in a single manually
advanced PlayableGraph. The victim clock uses the matching duration ratio. Events,
AI and combat behaviors are disabled. Normal playback evaluates once per frame
using unscaled time; seeking evaluates an explicit shared phase. It does not
re-enter controller states every frame. Actors, environment, camera and render
target are reused across pack/move selections and released when leaving the page.
Play/Pause, Replay and scrubbing control the animation and camera together.
Automatic playback repeats after a short finishing hold; manually pausing or
scrubbing cancels that scheduled repeat.

A 35-degree perspective lens renders the entire set to a 1920-pixel render target.
Each move samples a camera path when selected. Smoothed framing curves look
ahead through the action, keeping standing contact large and pulling back before
a throw, without reacting to individual bones every frame. Head Stomp and Grab Flip
use higher views. Individual side angles reveal the attacker and contact rather
than hiding Ahmed behind the guard. The set and lights turn to retain their
composition for each selected angle. A seven-degree
orbit and subtle dolly create parallax without chasing individual bones. Camera
composition keeps the action to the left of the purchase panel and above the
playback bar. The path is sampled only when selecting a move; normal frames
evaluate cached curves. Standing stature and ground contact use the humanoid
skeleton, avoiding scale-dependent skinned mesh bounds.

Regenerate the UI and stripped Ahmed/guard preview prefabs using
**Tools > Lt. Ahmed > Takedown Shop > Build Imported UI** outside Play mode.
The prefab is loaded automatically; no scene reference assignment is needed.

## Validation

Current editor results and review screenshots are recorded in
`Docs/TakedownShop-validation.txt`, `Docs/TakedownShop-preview.png` and
`Docs/TakedownShop-reverse-ddt.png`. Device FPS has not been benchmarked.

Run `python3 Tools/prepare_takedown_shop_validation.py`, then launch Unity with
`-batchmode -nographics -projectPath /private/tmp/lt-ahmed-shop-debug-validation
-executeMethod TakedownShopPurchaseValidation.Run`.
The fixture uses separate preferences and the real catalog/wallet code. It checks
coin deductions, repeated purchases, ownership persistence and scope, invalid and
unconfigured packs, insufficient balance, and applying owned moves.
The result is `/private/tmp/lt-ahmed-takedown-shop-purchases.txt`.

Outside Play mode, create `Library/TakedownShopValidate.request` to run the native
UI checks. The harness temporarily uses Game_Menu as the Play mode start scene
and restores the previous start scene afterward. These checks
never purchase anything. They cover menu routing, live wallet text, all eight
paired previews, continuous playback, pause/replay/scrubbing, deterministic camera
seeking, stage reuse, pointer input, Weapons/Takedowns navigation,
Bundles navigation and cleanup. Results and screenshots are under
`Library/TakedownShopValidation*`.
