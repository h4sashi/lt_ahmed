# Cold State: test the aligned shop

**Superseded prices:** this page records the earlier catalogue. The current 29-product `fair-value-v1` model is in [economy-review.md](economy-review.md). For an existing initialized staging database, apply only [fair-value-catalogue.sql](fair-value-catalogue.sql). Do not rerun the older catalogue/price scripts below after migration 007. All cash offers remain test-only. Already included takedowns cannot be purchased again.


The user approved these prices for Paystack test mode only:

| Product | Test price | Delivery |
| --- | --- | --- |
| 100 Coins | NGN 2,000 | 100 coins |
| 500 Coins | NGN 2,000 | 500 coins |
| 1,200 Coins | NGN 4,500 | 1,200 coins |
| Covert Pack | NGN 2,015 | Switch, Papyrus, Covert Pack ownership, 500 coins |
| Operator Pack (Kairo/Rook) | NGN 2,500 | Kairo, Rook, Operator Pack ownership, 1,000 coins |
| Silent Approach | NGN 2,000 | Silent Approach takedown pack |
| Close Quarters | NGN 2,500 | Close Quarters takedown pack |
| Blade Work | NGN 3,000 | Blade Work takedown pack |

These are not approved live prices. All eight products have `test_only=true`; the backend rejects them when PAYSTACK_MODE is live, even if a live approval flag is set.

The website also shows the actual in-game offers: LT. AHMED is free/included; the other ten characters retain their 800–2,600 coin prices; Silent Approach also retains its existing 600-coin in-game purchase; Scout Kit costs 800 coins and delivers Lowtide plus 100 bonus coins. The character and Scout Kit coin purchases take place inside the game. All three takedown packs now have Paystack test checkout; Close Quarters and Blade Work retain no in-game coin price. The obsolete Ahmed/Kairo bundles, paid Ahmed character and Quick/Counter Strike placeholders are hidden, not deleted.

## 1. Deploy the code

Deploy this Commerce folder to the existing `cold-state-backend` Render service. Keep the existing GoogleAuth service separate. Use Node 24, `npm ci --omit=dev`, and `npm start`.

Leave payments and the worker disabled until the database step below is complete. The product endpoint reads Supabase, so deploying code alone does not replace old catalogue rows.

## 2. Run the single SQL file

In the staging Supabase project, open SQL Editor and run **the entire `deploy/paystack-test-catalogue.sql` file**. It wraps catalogue migration 004 and revised-price migration 005 in a transaction and checks that Cold State is mapped to title `42891` with `authority=staging`. Do not rerun 001, 002, or 003. If the aligned 20-product catalogue is already installed, run only `deploy/paystack-test-prices.sql` instead. Migration 004 remains unchanged; migration 005 updates the five cash prices with a minimum of NGN 2,000. The script alters the product catalogue only; it does not reset wallets, inventory, rewards, or existing order snapshots. A separate SQL migration tool is not needed for this already manually initialized database.

For the takedown cash prices, run **the entire `deploy/takedown-test-prices.sql` file** after the existing catalogue and price steps above. For the currently deployed 20-product catalogue, this is the only new SQL file required. It applies migration 006, validates staging title `42891`, and preserves existing coin costs, grants, wallets, ownership and order snapshots. Pushing or deploying code alone does not update the database catalogue.

After success, check:

```sql
SELECT sku, name, coin_cost, price_kobo, coin_grant, item_grants,
       test_only, enabled
FROM economy.products
WHERE game_id = 'cold-state' AND store_visible
ORDER BY category, sku;
```

Expect 20 visible offers, of which eight are enabled cash offers. `price_kobo` is an integer: 250,000 kobo = NGN 2,500. Coin offers have a `coin_cost` and no chargeable cash price. Existing pending/paid orders keep their original immutable grants and prices.

## 3. Enable the test service

Keep the restricted `economy_app` DATABASE_URL and title 42891 configuration. In Render set:

```env
STORE_PUBLIC_URL=https://store.sleepysailor.xyz
ECONOMY_ENABLED=true
PAYSTACK_MODE=test
PAYSTACK_SECRET_KEY=YOUR_PRIVATE_SK_TEST_KEY
PAYSTACK_WEBHOOK_SECRET=YOUR_PRIVATE_TEST_WHSEC_SECRET
PAYSTACK_LEGACY_WEBHOOK=false
PAYMENTS_ENABLED=true
WORKER_ENABLED=true
LIVE_CUTOVER_APPROVED=false
```

The sk_test_ API key and whsec_ webhook signing secret are separate credentials. Enter real values only in Render's private environment settings. The worker runs in the same Node process; no second worker service is needed.

In Paystack's **test** API configuration, register:

```text
https://cold-state-backend.onrender.com/api/webhook/paystack
```

Generate the test-mode webhook signing secret there. See [Paystack's signing instructions](https://paystack.com/docs/v2/developer-tools/integration/webhooks).

Save and redeploy. At `/health`, expect `configured=true`, `economyEnabled=true`, `paymentsEnabled=true`, `workerEnabled=true`, `paymentMode="test"`, and `catalogueVersion="game-shop-v2"`. At `/api/products/cold-state`, expect 20 offers and eight enabled `purchaseType="cash"` offers. If the site still shows nine old products, check that the SQL was applied to the same Supabase project used by Render's DATABASE_URL.

## 4. Make a test purchase

1. Sign in to the staging game and choose a username so the player mapping is synced. Note the current balance. Keep the PlayFab guard set to `supabase` in the development title.
2. Open https://store.sleepysailor.xyz in one browser tab. Select 100 Coins, enter the player's username/Player ID and your receipt email, and confirm the displayed recipient.
3. Continue to Paystack and use an official [Paystack test card](https://paystack.com/docs/payments/test-payments/). For the no-validation test card, use `4084084084084081`, CVV `408`, and any future expiry date. Do not use a real card for this test.
4. Wait for the receipt to say **Purchase delivered**. The reference/redirect alone is not evidence of a verified payment.
5. Return to the game; opening the profile or resuming the app refreshes the wallet. Expect exactly +100 coins, without an app update or manual wallet edit.
6. Try Covert Pack on a player who owns neither Switch nor Papyrus. Expect both characters and +500 coins, with the bundle shown as owned in the game. Try Operator Pack on an eligible player and expect Kairo, Rook and +1,000 coins. Permanent bundles are quantity one; overlapping owned or reserved items block a second checkout.

7. Test each takedown pack on a player who does not already own it. Verify the ₦2,000 / ₦2,500 / ₦3,000 amount, quantity one, the corresponding unlocked pack and an unchanged coin balance. Retrying delivery must not grant twice; a second purchase of the same owned pack must be rejected.

## 5. Inspect delivery in Supabase

```sql
SELECT o.reference, p.public_id AS player_id, o.sku, o.payment_mode,
       o.amount_kobo, o.coin_grant, o.item_grants,
       o.payment_state, o.delivery_state, o.delivered_at
FROM economy.orders o
JOIN economy.players p USING (game_id, player_id)
WHERE o.game_id = 'cold-state'
ORDER BY o.created_at DESC
LIMIT 30;
```

For a completed test expect `payment_mode=test`, `payment_state=verified`, and `delivery_state=delivered`.

```sql
SELECT p.public_id, w.balance, t.operation_id, t.source, t.delta,
       t.balance_after, t.created_at
FROM economy.wallet_transactions t
JOIN economy.players p USING (game_id, player_id)
JOIN economy.wallets w USING (game_id, player_id)
WHERE t.game_id = 'cold-state' AND t.source = 'store'
ORDER BY t.created_at DESC
LIMIT 30;
```

Resending the same webhook and refreshing the same receipt must not add a second ledger credit. A new intentional coin purchase has a new order and can credit again. Also test a declined/cancelled payment, delayed delivery after a service restart, and reconnecting the game. Receipt-email sending is not yet configured; the email is retained for provider/support purposes.

Support: query `economy.support_orders` and inspect Render logs if an order stays pending or needs review. Never mark an order paid or edit a wallet cell to bypass failed verification. Keep live payments disabled until actual provider/device testing and the production release checks are completed.
