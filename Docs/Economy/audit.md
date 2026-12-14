# Economy audit — 13 December 2026

**Current update:** [loadout and website handoff](loadout-handoff.md) supersedes earlier takedown, native-billing and migration guidance below. Use only the final `loadout-website-catalogue.sql` on the initialized database.

Current review (14 December 2026): [fair-value-v1 pricing and implementation status](pricing-review.md) supersedes the historical catalogue and deployment values below. The current catalogue has 29 products. Existing initialized staging databases should apply only `Backend/Commerce/deploy/fair-value-catalogue.sql` (migration 007), not rerun the older installers. The storefront is on Vercel; Render serves the API. Native Google Play/App Store billing and real receipt verification are still required for in-app cash purchases. All paid offers remain test-only.


Update: the user deployed staging and confirmed fresh-player registration. The enabled Unity resource uses title 42891 and https://cold-state-backend.onrender.com. The later game-shop alignment supersedes the provisional-product table below: migration 004 contains the actual 20 offers. Covert Pack grants Switch/Papyrus/500 coins; Operator Pack grants Kairo/Rook/1,000 coins. The user approved test prices only (coin packs NGN 2,000/2,000/4,500; Covert NGN 2,015; Operator NGN 2,500). The six prototype item/bundle SKUs are hidden, and server-side test-only checks prevent live checkout. The SQL is supplied for the user to run; remote database application must be confirmed separately. See ../../Backend/Commerce/deploy/paystack-testing.md.

Branch: `codex/supabase-economy-integration`. User confirmed the deployed PlayFab CloudScript matches the repository's daily-rewards.js and player-xp.js. Live API policies, actual player records, database schema, staff permissions and production balances have not been inspected. No deployment has been performed.

The implementation reference is the supplied Sleepy_Sailor_Supabase_Economy_Integration.docx. Its architecture is applied locally; its production approval gates remain in effect. The recent direct Google login and optional Settings binding are preserved.

## Actual writers and readers

| Path | Current behavior | Migration action |
| --- | --- | --- |
| Assets/LoginManager.cs; Assets/Scripts/PlayFab/PlayFabManager.cs | Google/email/device PlayFab authentication; verified public username equals Player ID; immutable PlayFab ID is Store ID | Preserve authentication; verify the session server-side for economy calls |
| Assets/LtAhmedDailyRewardsUI/Runtime/DailyRewardsService.cs | ExecuteEntityCloudScript GetDailyRewards, ClaimDailyReward, SpendPlayerCoins, GrantGameplayCash; AccountId is title entity ID | Optional API adapter uses PlayFab ID and session ticket; keep legacy mode until cutover |
| Backend/PlayFab/daily-rewards.js | LtAhmedEconomyV1 entity object: schema=1, balance, totalClaims, lastClaimUtc (UTC date), operations | Export exact state; opening ledger import; block legacy writes at cutover |
| Assets/Scripts/CurrencyManager.cs | Signed-in wallet above; signed-out PlayerCurrency PlayerPrefs with default 3000 | No automatic local-wallet upload; authoritative API when enabled |
| Assets/Scripts/Collectible.cs | AddCurrency; existing account cash handler always grants 25 | New authority needs trusted pickup evidence; do not expose arbitrary grant API |
| Assets/Scripts/CharacterSelector.cs | Cloud coin debit followed by device-only CharacterPurchased_<id> or legacy indexed key | Server catalogue debit + ownership in one transaction; existing device purchases need reviewed recovery |
| Assets/Scripts/WeaponSelector.cs | Cloud coin debit followed by WeaponPurchased_<index> PlayerPrefs | Stable weapon mapping required; indexes are not yet an approved commerce ID |
| Assets/LtAhmedTakedownsUI/Runtime/TakedownShopCatalog.cs | TakedownPackPurchased_<entityId>_<pack> PlayerPrefs after debit | Server ownership and atomic purchase |
| Assets/LtAhmedBundlesShowcaseUI/Runtime/BundleShopCatalog.cs | Net coin debit, then local character/weapon/bundle keys | Atomic gross-price eligibility, net cost and all grants |
| Assets/Scripts/PlayFab/PlayFabManager.cs SavePurchasedItems/GetPurchasedItems | Client-writable PurchasedItems JSON | Never import as authoritative ownership without review |
| Backend/PlayFab/player-xp.js; Assets/Scripts/PlayerProgression/PlayFabPlayerXPService.cs | Classic ExecuteCloudScript; LtAhmedXPV1 and private read-only PlayerProgressionV1 | Keep progression/XP unchanged in this migration |
| spsstore/src/services/supabase.service.ts | Older React/Solana store directly writes pending_payments/user_tokens and increment_user_balance | Legacy implementation; not the supplied Node/Paystack store; retire its write permissions at cutover |
| spsstore/supabase/functions/spend-user-tokens/index.ts | Shared GAME_API_SECRET, username lookup, separate read/update | Not suitable as the new transactional authority; do not deploy as integration |

Actual reward policy: 400 coins on new cloud account; daily sequence 20,25,30,35,40,50,100; one claim per UTC calendar date; missed days preserve sequence. Do not replace with a rolling 24-hour cooldown or reset the sequence after a missed day. Preserve existing zero balances. Unsigned/offline 3000-coin defaults are not authoritative account balances.

PlayFabId and title_player_account entity ID are distinct identifiers. The new database keys players by (game_id, PlayFabId), stores entity ID separately and resolves public usernames only through verified/imported mappings corroborated with the title's Server/GetUserAccountInfo.

## Store source and product mapping

Supplied Node source: Downloads/Sleepy Sailor/sleepy-sailor-store-cold-state-loogo. Preserved public index/style/art and nine provisional product descriptions in Backend/Commerce; original server, package and README retained under upstream/. No .env, node_modules or repository metadata copied. Downloads source is not modified.

| Provisional store SKU | Evidence / unresolved decision |
| --- | --- |
| credits-100 / credits-500 / credits-1200 | Coin amounts explicit; all real-money prices still provisional |
| character-kairo | Real playable ID kairo exists, 2600 in-game coins; store mapping/pricing still requires approval |
| character-ahmed | Base ahmed is free; the advertised paid variant has no verified distinct ID |
| takedown-quick / takedown-counter | No corresponding packs named Quick Strike or Counter Strike; real packs are silent_approach, close_quarters, blade_work |
| bundle-kairo / bundle-ahmed | Store descriptions do not match current game bundles scout_kit/covert_pack/operator_pack; do not guess contents |

All nine real-money SKUs start disabled and mapping_approved=false. Their provisional display prices are preserved separately from chargeable prices. Actual game identifiers are recorded; unresolved products cannot be purchased.

## Acceptance and remaining gates

Baseline Node tests for existing daily rewards and XP passed before changes. Existing live CloudScript is confirmed by the user, but live data exports/policies and real device playthrough are pending. No local ownership record is silently promoted to a paid entitlement. Full cutover is blocked until ownership recovery, product mapping/prices, trusted gameplay pickup validation, exported data reconciliation, backup restore and staging-device checks are signed off.

Official references checked during implementation: https://node-postgres.com/features/transactions ; https://supabase.com/docs/guides/database/postgres/row-level-security ; https://learn.microsoft.com/en-us/rest/api/playfab/server/authentication/authenticate-session-ticket ; https://paystack.com/docs/v2/developer-tools/integration/webhooks ; https://paystack.com/docs/payments/verify-payments/ . The Paystack webhook signing-secret header supports timestamped HMAC-SHA512; legacy signatures are an explicit compatibility setting.
