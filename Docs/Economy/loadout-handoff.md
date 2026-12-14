# Cold State loadout and website checkout handoff

Use this update instead of running the earlier price script separately. The final catalogue is `pack-pricing-v4`.

## Player-facing result

- Three pre-mission slots; Default Stab is always equipped, Sleeper Choke is free and initially equipped. Tap an equipped slot to choose the starting move.
- Silent Approach: Head Stomp and Neck Break, NGN 1,500 or 3,000 earned coins.
- Close Quarters: Reverse DDT and Karate Chop KO, NGN 2,000. Choke is not sold.
- Blade Work: Grab Flip Stab, Spin Stab and Clavicle Stab, NGN 2,500.
- Scout Kit: Lowtide + Silent Approach + 100 coins, NGN 1,500.
- Covert Pack: Switch + Papyrus + Close Quarters + 200 coins, NGN 2,000.
- Operator Pack: Kairo + Rook + Blade Work + 300 coins, NGN 2,500.
- Individual character prices remain NGN 100–300; Ahmed, Dial and Yaaz remain free.
- Newly added pack contents apply to new bundle orders. Earlier orders keep their original paid price and grants. No retroactive pack is granted.
- Paid moves require authenticated ownership. Local preferences save selection only. Existing purchased pack IDs stay valid.
- Continue, mission selection, Next and Retry use preparation before loading. There is no new in-mission inventory; the existing attack control is limited to the equipped moves.
- Preparation tips explain included moves, the slot limit and optional packs. There is no timer, purchase requirement, fake scarcity or forced loading delay.
- Fiat purchases use the website/Paystack, with verified delivery and account refresh on resume. Native billing adapters are not installed.

## One database file

Run the **whole** `Backend/Commerce/deploy/pack-pricing-catalogue.sql` once against the existing Cold State Supabase database. In the standalone backend repository it is `Commerce/deploy/pack-pricing-catalogue.sql`. It is one transaction and can be rerun safely. It expects the initialized schema, game `cold-state`, PlayFab title `42891`, and authority `staging`. It works after 006, 007, 008 or 009. Do not rerun 001–009 separately afterward.

It installs all 29 final offers and six default inventory IDs, enables 25 test-only cash offers in staging, and leaves wallets, reward claims, existing paid inventory and order snapshots intact. Free defaults are merged into inventory reads, so existing accounts do not need a wallet grant. The version change unlocks purchase routing; opening a browser never changes ownership. The compatibility file `fair-value-catalogue.sql` now points to the same final content, preventing an old saved link from resetting prices. Numbered migrations 001–009 remain unchanged; 010 updates the coin price and catalogue version. The final installer includes the full upsert with this correction. Both earlier installer filenames are compatibility aliases to this final script.

This conversation cannot execute Supabase SQL even though the connector is installed. No claim is made that these prices are already active in the remote database. Keep all payments in test mode for this handoff.

## Paste into ChatGPT with Supabase access

> Apply the attached `pack-pricing-catalogue.sql` to my existing Cold State Supabase project. First confirm the target project, that `economy.games` has game_id `cold-state`, title_id `42891`, authority `staging`, and that the initialized economy schema exists. If those do not match, stop and report the mismatch. Record wallet balances/versions, existing inventory and order snapshots before the update. Run the entire file as one transaction; do not run older price installers. Verify catalogue_version is `pack-pricing-v4`, there are 29 visible products and 25 enabled test-only cash offers, and the three takedown price_kobo values are 150000, 200000 and 250000. The Scout, Covert and Operator bundle price_kobo values must be 150000, 200000 and 250000, respectively. Verify their item_grants include takedown:silent_approach, takedown:close_quarters and takedown:blade_work, respectively; character grants and 100/200/300 coin bonuses remain intact. Verify individual paid character prices are still at most 30000 kobo. Silent Approach coin_cost must be 3000; the other two are NULL. Verify free defaults include Ahmed, Dial, Yaaz, Swiss Army Nomad, Default Stab and Sleeper Choke, and confirm recorded wallets, claims, existing inventory and old order snapshots are unchanged. Do not enable live Paystack payments or change economy authority. Then check the public catalogue at https://store.sleepysailor.xyz/api/products/cold-state and report its version and prices.

Attach the SQL file to that conversation. SQL belongs in the database tool/SQL editor, not in the Unity C# file or browser console.

## Mobile publication and links

The requested website-only checkout is implemented. This does not automatically qualify a game for worldwide Google Play/App Store distribution. Google permits consumption-only games, with restrictions on purchase links; Apple's general multiplatform-games rule additionally requires IAP, subject to regional alternatives. Spotify's reader-app arrangement is not a blanket game exception.

`Assets/Resources/WebsitePurchaseSettings.json` leaves `approvedMobileExternalLinks` false. Links work in Editor/desktop; mobile builds show locked status and synchronize owned items. This build-wide switch is not storefront detection or program enrollment. Only enable it for a distribution build whose entire supported audience is eligible and after implementing any required external-purchase disclosures/reporting. Apple publication remains unresolved for territories requiring IAP, because this implementation honors the request to omit native billing. See the official [Apple guidelines](https://developer.apple.com/app-store/review/guidelines/) and [Google payments guidance](https://support.google.com/googleplay/android-developer/answer/10281818?hl=en).

## Verification and device acceptance

Automated verification covers the disposable PostgreSQL migration and transaction suite, browser tests for exact product links and checkout, production C# loadout policy with in-memory platform bindings, catalogue/pack parity, and Unity runtime/editor compilation. These checks do not replace a device playthrough.

Run `dotnet run --project Tools/Economy/LoadoutValidation/LoadoutValidation.csproj` and `node Tools/Economy/validate-catalogue.mjs` from the Unity root. Commerce uses Node 24: `npm run test:postgres`. The store uses `npm test` and `npm run test:browser` with Chrome installed. Unity menu: Tools / Lt. Ahmed / Economy / Validate Pricing.

In Unity/device: launch a mission, verify two free moves and locked paid choices, set choke as the starting move, deploy and execute it, then choose Default Stab with the existing attack control. Check back/cancel, Continue, Next and Retry. After the database update, use Paystack test checkout for a paid pack, return to the game, equip one owned move, and confirm no more than three appear in combat. Switch accounts and confirm selection and paid ownership do not leak. Check wide and portrait safe areas, offline/free play and interrupted checkout. Actual device play and remote SQL application remain to be performed.
