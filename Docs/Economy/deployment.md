# Staging setup: what goes where

**Current update:** [loadout and website handoff](loadout-handoff.md) supersedes earlier takedown, native-billing and migration guidance below. Use only the final `loadout-website-catalogue.sql` on the initialized database.

Current review (14 December 2026): [fair-value-v1 pricing and implementation status](pricing-review.md) supersedes the historical catalogue and deployment values below. The current catalogue has 29 products. Existing initialized staging databases should apply only `Backend/Commerce/deploy/fair-value-catalogue.sql` (migration 007), not rerun the older installers. The storefront is on Vercel; Render serves the API. Native Google Play/App Store billing and real receipt verification are still required for in-app cash purchases. All paid offers remain test-only.


This is a local implementation awaiting staging configuration and real-service tests. It does not approve production migration or live payments. The current Unity login remains Google/email/device PlayFab login; the store has no customer account registration.

## 1. Create isolated staging resources

Create a separate Supabase project and PlayFab development title. Use Paystack test mode. Keep the production project/title and live keys separate. Record the development Title ID; keep its secret key in the backend host's environment settings, not Unity or chat.

Keep non-unique title display names disabled in the PlayFab development title, and verify that the chosen username resolves to one player. The database also enforces one public Player ID per game. Do not import ambiguous usernames.

The user confirmed the existing published CloudScript matches Backend/PlayFab/daily-rewards.js and player-xp.js. Copy those handlers into the development title before baseline testing. Keep their original behavior until the staging migration has passed.

## 2. Apply the Supabase SQL

The database files to upload/run, in this order, are:

1. Backend/Commerce/migrations/001_economy.sql — private schema, tables, constraints, RLS and runtime role.
2. Backend/Commerce/migrations/002_operations.sql — atomic wallet/ownership/reward/order operation.
3. Backend/Commerce/migrations/003_catalogue.sql — disabled provisional store catalogue and known in-game offers.
4. Backend/Commerce/migrations/004_game_shop_catalogue.sql — actual game catalogue and initial test-only cash offers.
5. Backend/Commerce/migrations/005_test_shop_prices.sql — revised test prices, minimum NGN 2,000.

For the existing staging project where 001-003 were already run manually, use only `Backend/Commerce/deploy/paystack-test-catalogue.sql` in SQL Editor. It checks staging/title 42891 and applies catalogue migration 004 and price migration 005 atomically. If the 20-offer catalogue is already installed, run only `Backend/Commerce/deploy/paystack-test-prices.sql` instead. Do not rerun the first three migrations. See [the current Paystack test guide](../../Backend/Commerce/deploy/paystack-testing.md).

Preferred: run the checked migration tool from the repository rather than manually pasting separate files. Use Node 24. In Backend/Commerce, run `npm ci`, copy `.env.example` to a private `.env`, fill MIGRATION_DATABASE_URL using the staging database owner connection, and set DEPLOYMENT_ENVIRONMENT=staging. Then run:

```sh
node --env-file=.env tools/migrate.mjs --apply-staging
```

This records checksums and applies all files in one transaction. A rerun skips the same migrations. If the staging database reports an applied-checksum conflict, add a new migration; do not edit previously deployed SQL. The Supabase SQL Editor can execute the reviewed files instead, but do not subsequently mix that route with the migration tool without recording the matching migration history.

The SQL creates a private `economy` schema; do not expose it through Supabase's browser Data API. RLS is enabled and public mutation permissions are revoked. No Supabase player Auth setup or Google provider is required for this design. See https://supabase.com/docs/guides/database/postgres/row-level-security .

## 3. Create the backend database login

Review Backend/Commerce/deploy/runtime-role.example.sql in Supabase SQL Editor. Privately replace its password placeholder with a generated password, then execute it. This creates `economy_app`, inheriting the restricted `economy_runtime` role.

The web server's DATABASE_URL must use economy_app. MIGRATION_DATABASE_URL uses the owner and is only needed on the operator's machine for migrations/imports. Do not give the deployed web server the owner connection. Do not substitute a Supabase service-role key for the restricted SQL login.

Use Supabase's Connect panel to obtain a compatible direct/session-pooler PostgreSQL endpoint for a persistent Node service. Preserve TLS certificate verification; install the supplied CA through NODE_EXTRA_CA_CERTS if required by the selected connection. See https://supabase.com/docs/guides/database/connecting-to-postgres .

For Render, select **Session pooler** in Supabase's Connect panel (port 5432). The direct `db.PROJECT_REF.supabase.co` endpoint normally requires IPv6, which is unavailable on Render unless the database has the IPv4 add-on. Copy the exact session-pooler host; do not guess it from the region. Replace the pooler username with `economy_app.PROJECT_REF` and use the password created for `economy_app`, URL-encoded. For example, using placeholders only:

```text
postgresql://economy_app.PROJECT_REF:URL_ENCODED_PASSWORD@SESSION_POOLER_HOST:5432/postgres?sslmode=verify-full
```

The `.PROJECT_REF` suffix routes the pooler connection; the underlying PostgreSQL login remains `economy_app`. Do not change it to an owner login to bypass a startup error. See https://render.com/articles/how-to-connect-a-render-service-to-supabase-postgres .

Startup logs classify known failures without logging credentials: `database_network_unreachable` means check the endpoint/IP family; `database_authentication_failed` means check that role's password and pooler username; `database_certificate_untrusted` means supply the Supabase CA as a Render secret file and set `NODE_EXTRA_CA_CERTS` to its absolute path; `database_migrations_missing` means check the target database and migrations; `database_role_rejected` means the connected account fails the runtime privilege check. Keep certificate verification enabled. If a password has been exposed, rotate the `economy_app` role password privately in SQL Editor and update Render; resetting the project's owner password does not rotate this separate role.

## 4. Set the staging game mapping

Review Backend/Commerce/deploy/staging-config.example.sql. Replace its development Title ID and execute it on staging. It changes only the previously unconfigured Cold State mapping to staging authority.

For brand-new test players, set `new_accounts_after` to the actual agreed UTC provisioning boundary before creating those players. Only verified PlayFab accounts created after that boundary may receive a new 400-coin wallet. Older accounts require an explicit snapshot/import. A missing wallet never silently means a fresh 400 coins.

Migration 004 retires the prototype store SKUs and aligns 20 visible offers with the game. The user approved test-only coin packs (100/500/1,200 coins at NGN 2,000/2,000/4,500), Covert Pack at NGN 2,015 and Operator Pack (Kairo/Rook) at NGN 2,500. All five cash offers have `test_only=true` and can only check out in Paystack test mode. Character and bundle grants use the actual game IDs; free Ahmed is included, coin offers retain their real game prices, and unpriced takedown packs remain unavailable. Stable weapon IDs, trusted pickups and approved production prices remain release gates.

## 5. Deploy the Node service

Use Backend/Commerce as the backend service's root directory. The supplied public/ index, stylesheet, logo and SVG illustration code are retained. Do not deploy the older spsstore React/Solana implementation for this flow.

Use Node 24, build with `npm ci --omit=dev`, and start with `npm start`. The persistent process serves the storefront/API and, when selected, its database-backed worker. It does not require Redis or a separate worker service.

Enter these values in the backend host's environment settings:

| Variable | Staging value |
| --- | --- |
| DATABASE_URL | Restricted economy_app connection to staging |
| PLAYFAB_TITLE_ID | Development title ID, matching economy.games.title_id |
| PLAYFAB_SECRET_KEY | Secret for that development title only |
| STORE_PUBLIC_URL | Actual HTTPS origin serving this staging storefront |
| PAYSTACK_MODE | test |
| PAYSTACK_SECRET_KEY | Test-mode API key with transaction initialization/verification access |
| PAYSTACK_WEBHOOK_SECRET | Test-mode whsec_ signing secret |
| PAYSTACK_LEGACY_WEBHOOK | false; use true only for a reviewed legacy-header compatibility test |
| ECONOMY_ENABLED | false initially; true after database/title/provisioning checks |
| PAYMENTS_ENABLED | false initially; true only after approved test SKU and webhook setup |
| WORKER_ENABLED | false initially; true with test checkout |
| LIVE_CUTOVER_APPROVED | false |

PORT is assigned by the host or defaults to 3000. Do not deploy MIGRATION_DATABASE_URL, raw snapshots, test PostgreSQL binaries, or the .env file. `/health` reports configuration flags without credentials. Confirm the displayed 20 game offers and unavailable cash purchase buttons before enabling payments.

## 6. Configure Paystack test notifications

In Paystack test mode, create a webhook signing secret and save this exact route using the real staging origin:

`https://YOUR-STAGING-HOST/api/webhook/paystack`

Place the whsec_ value in PAYSTACK_WEBHOOK_SECRET. The implementation verifies the raw request bytes and timestamped Paystack-Signature header, saves the event/job, and acknowledges it. The worker independently verifies reference, success, integer amount, NGN currency and test environment with Paystack. Returning from checkout cannot grant anything. Official scheme: https://paystack.com/docs/v2/developer-tools/integration/webhooks .

Enable PAYMENTS_ENABLED and WORKER_ENABLED only for approved staging products, then redeploy. Test duplicate events, a deliberately wrong amount, cancellation, delayed success, server restart and paid-but-undelivered recovery. Keep the guest receipt token in the browser's session storage; order reference alone cannot reveal the receipt. Receipt email sending is not configured yet; the order stores the provided email for support.

## 7. Configure the Unity staging build

The project now includes an enabled staging asset at Assets/Resources/EconomySettings.asset, pointing to https://cold-state-backend.onrender.com and PlayFab title 42891. The user confirmed fresh players register in Supabase. Keep these settings in staging builds; changing the asset requires rebuilding installed clients.

In Unity create an Economy Settings asset through Create > Sleepy Sailor > Economy Settings. Place it at Assets/Resources/EconomySettings.asset. Set apiBaseUrl to the HTTPS staging backend, playFabTitleId to the development title, and useSupabaseEconomy=true only in the coordinated staging build. Make sure PlayFab itself is also configured for that development title. Rebuild the game.

The asset filename must be exactly `EconomySettings.asset`; an asset named `New Economy Settings.asset` is not found by `Resources.Load("EconomySettings")` and leaves the legacy economy selected. Save the asset's Inspector values before rebuilding. A coin balance in a legacy build is not proof that a Supabase wallet was created. Check the `economy.players` and `economy.wallets` tables in the same Supabase project referenced by Render's DATABASE_URL; Supabase Auth's Users list does not show these PlayFab-backed players. The player's database row is created by their first verified economy request, not by PlayFab login alone.

Unity sends the existing PlayFab session ticket to the backend. It contains no Supabase database credential, PlayFab server key, Paystack secret or shared game grant secret. Server/AuthenticateSessionTicket establishes the account: https://learn.microsoft.com/en-us/rest/api/playfab/server/authentication/authenticate-session-ticket .

Verify login -> username -> menu, wallet refresh, daily claim, a known character/pack/bundle purchase, profile refresh, app resume, store return, account switching and relaunch after an interrupted purchase. Local purchase flags cannot authorize ownership in the new mode. A pending action is saved before sending and retries with its original operation ID.

Weapon purchases and 25-coin cash pickups are intentionally blocked in the selected new mode until stable weapon IDs and trusted pickup validation are approved. Current code cannot prove that a pickup happened on a trusted game server. Do not activate this mode for production while those gates remain open. XP stays on the existing PlayFab implementation.

## 8. Prepare PlayFab's cutover guard

Append Backend/PlayFab/disable-legacy-economy.js AFTER daily-rewards.js in a new development CloudScript revision. Preserve player-xp.js and unrelated handlers. The guard uses server-only Title Internal Data `SupabaseEconomyAuthority`:

- Missing or legacy: existing wallet handlers continue unchanged.
- maintenance: old wallet/reward/spend/cash calls are refused during the write freeze.
- supabase: old clients are refused; updated Unity uses the authenticated Node API directly.

Do not put credentials in client-readable Title Data. Preserve the existing Object/SetObjects player-write denial and title/server access needed by XP. Test the effective policies with a player token and a title token. This stage uses the direct authenticated Unity route, not a public arbitrary-grant CloudScript bridge.

## 9. Import and reconcile staging players

Follow cutover.md. Export with a staging title and a reviewed all-players segment, review device ownership recovery and item mappings, dry-run imports, then apply only to staging. Require exact per-player balances, inventory and daily state plus matching totals/counts. No opening balance is guessed, and no client-writable PurchasedItems value is treated as a trusted entitlement.

## 10. Production release gate

Before production, complete product approval, ownership recovery, trusted gameplay rewards, stable weapon mapping, actual provider/browser/device tests, database restore testing, staff access/retention rules, reconciliation and the freeze/recovery rehearsal. Keep the old React/Solana store and shared-secret token writers out of the production authority. Review applicable mobile-store external-purchase rules for the intended release.

The current in-process request limiter uses the direct socket IP. Confirm rate limiting at the deployed trusted proxy/edge before live traffic so a shared proxy address does not throttle unrelated players.

Production import/deployment tooling is deliberately not enabled by the staging commands. Review the concrete reconciliation and cutover result with the owner before any live migration, live payment flag or live balance change.
