# Sleepy Sailor commerce and economy

A Node 24 API and preserved Node storefront, with private PostgreSQL tables suitable for Supabase. PlayFab remains the game's authentication and identity provider. Guest shoppers enter Player ID and receipt email; no website account or Supabase Auth is required.

Run `npm ci`, then `npm start` to view the original nine-product design in safe preview mode. Without environment configuration the storefront is visible, all purchase buttons are unavailable, and economy/payment endpoints fail closed. The original supplied server/package/README are retained in `upstream/`. The earlier React/Solana `spsstore/` implementation is separate and is not used by this service.

Use Node 24. `.env.example` lists exact environment names and disabled defaults. `npm start` expects environment values from the host; local Node 24 can use `node --env-file=.env server.mjs`. Keep `.env` and raw snapshots outside version control. The web service uses a restricted PostgreSQL login inheriting `economy_runtime`, not owner or Supabase service-role credentials.

Database owner migration: `DEPLOYMENT_ENVIRONMENT=staging node --env-file=.env tools/migrate.mjs --apply-staging`. Migration files run in filename order under an advisory lock, retain checksums and fail on changes to previously applied SQL. Never edit an applied migration: add a new numbered migration. The CLI currently allows staging only; production deployment requires the reviewed cutover procedure.

Tests: `npm test` runs offline protocol tests and skips database cases without a disposable database. `npm run test:postgres` starts a private local PostgreSQL 17 instance, applies migrations and runs actual concurrent database and HTTP tests. Its random test credentials never leave the process; data is removed afterward. No Supabase, PlayFab or Paystack account is contacted. Do not set ECONOMY_TEST_DATABASE_URL to a cloud connection.

Authoritative economy operations use one database transaction and one per-player lock. Wallet, unique ownership, daily claim, ledger and order delivery commit together. Operation IDs and digests detect conflicting retries. API balances remain within the existing Unity/PlayFab 32-bit maximum; PostgreSQL stores integers as bigint and Node converts only validated safe values. A pending action is persisted by Unity without any credentials and retried using the same operation ID after relaunch.

Catalogue: all nine provisional real-money SKUs are disabled. Their original prices are display-only until separately approved. Actual in-game character offers, Silent Approach and Scout Kit have separate hidden coin-only offers derived from existing assets. Quick/Counter Strike, the paid Ahmed variant, store bundles and stable weapon mappings remain unresolved. See ../../Docs/Economy/audit.md.

There is deliberately no public arbitrary-grant endpoint or shared secret in Unity. Daily rewards and catalogue purchases are validated on the API. Existing cash pickups cannot safely move to this authority until trusted gameplay event validation is defined. XP remains in PlayFab. The optional Unity settings asset is not enabled by this change.

API routes: GET /api/games; GET /api/products/cold-state; POST /api/player/validate; POST /api/checkout; GET /api/orders/:reference with a receipt bearer token; POST /api/webhook/paystack with verified raw-body signature; GET /api/economy/state with a PlayFab session bearer token; POST /api/economy/reward (daily only); POST /api/economy/spend (sku and operationId, never a client price).

Checkout stores immutable server prices and grants, reserves permanent items and queues initialization. The database worker uses leased jobs scoped to one game, verifies exact payment reference/status/amount/currency/environment with Paystack, then fulfills once. Webhooks are durably saved before acknowledgment. Callbacks are status-only. Uncertain initialization, overlapping entitlements, refunds/disputes and exhausted retries remain visible for support; reservations never expire silently while a payment might still arrive. Receipt emails are stored for order support; sending receipt email is not configured in this stage.

See ../../Docs/Economy/deployment.md for dashboard steps, environment values, uploads and production gates; ../../Docs/Economy/cutover.md for migration/recovery; ../../Docs/Economy/validation.txt for executed checks.
