# Imported bundle shop

`NewMenuManager` loads `Assets/LtAhmedBundlesShowcaseUI/Resources/LtAhmedBundleShop.prefab`. Weapons, Bundles and Takedowns share navigation; Main Menu and Escape return home. The imported layout uses Barlow Condensed and respects the menu safe area.

The background is the actual Takedown outpost, rendered with the included characters through one perspective camera. Multi-character bundles display both operatives together. The rotation button turns them in 45-degree steps. Grounding measures skinned shoe geometry with import-scale compensation and follows the animated foot height. Switching bundles reuses the stage, camera and render target; leaving restores the menu light masks and releases preview resources.

| Bundle | Included characters | Payment | Included bonus coins | Availability |
| --- | --- | --- | --- | --- |
| Scout Kit | Lowtide | 800 game coins | 100 | Existing coin-purchase flow |
| Covert Pack | Switch + Papyrus | Real money | 500 | UNAVAILABLE |
| Operator Pack | Kairo + Rook | Real money | 1,000 | UNAVAILABLE |

Covert and Operator's coins are part of the package received after a real-money purchase. They are not a rebate against a coin price. Neither premium bundle has a coin price or a coin-wallet purchase path. Their main price, carousel price and disabled buy button show `UNAVAILABLE` until actual store purchasing and verified receipt fulfillment are connected. No sample dollar prices are displayed or charged. Both characters and the coin benefit remain visible as package contents.

`Data/BundleOffers.json` defines the offers. Offer version 5 adds Scout’s 100-coin benefit and replaces Kenji with Papyrus in Covert and Octane with Rook in Operator. Rebuilding migrates the saved catalog, its inclusion rows and its preview prefabs. `requiresRealMoney` blocks premium coin purchases even if a coin price is accidentally assigned. A future store flow must verify real payment and fulfill both characters and bonus coins once.

Scout requires the full displayed 800-coin balance. Its purchase settles the price and 100-coin bonus as a single 700-coin wallet debit through `CurrencyManager.Purchase`, including account wallet confirmation and local guest purchases. This avoids a separate coin-credit request and prevents repeat bonus claims through the existing purchase receipt. Invalid negative or price-sized bonuses are rejected. Its receipt remains account/guest scoped in PlayerPrefs, while character entitlements use the existing installation-wide selector keys. This change requires no new PlayFab handler. Existing owned bundles retain their receipts; benefits are not granted retroactively.

Rebuild with **Tools > Lt. Ahmed > Bundle Shop > Build Imported UI** outside Play mode, or create `Library/BundleShopBuild.request`. Portraits and stripped idle preview prefabs are generated from the playable-character catalog. Rebuilds preserve the grounded 3D preview.

Create `Library/BundleShopValidate.request` outside Play mode for native UI checks. These cover navigation, all five characters, shoe clearance through full rotations, stage reuse, lighting restoration, premium benefits and disabled real-money purchases, without buying anything. The harness restores the previous Play mode start scene. Reports and renders are under `Library/BundleShopValidation*`; checked copies are in `Docs/BundleShop-validation.txt`, `Docs/BundleShop-scout-preview.png`, `Docs/BundleShop-preview.png` and `Docs/BundleShop-operator-preview.png`.

Run `python3 Tools/prepare_bundle_shop_validation.py`, then Unity with `-batchmode -nographics -projectPath /private/tmp/lt-ahmed-shop-debug-validation -executeMethod BundleShopPurchaseValidation.Run` for isolated wallet checks. The fixture uses separate preferences and verifies that premium offers cannot debit coins, grant characters, grant bonuses or record purchases. Scout checks cover the full-price balance requirement, the persisted bonus, repeat purchases and invalid bonuses. The report is `/private/tmp/lt-ahmed-bundle-shop-purchases.txt`.
