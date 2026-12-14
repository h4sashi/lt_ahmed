# Cold State economy and launch pricing review

Reviewed 14 December 2026. This is a tested starting model, not an empirically proven revenue optimum. The review uses Unity gameplay/UI code, authored scenes and assets, database migrations and transaction code, disposable PostgreSQL tests, and the public deployed catalogue. Live player records, retention cohorts, revenue, refunds and complete device playthroughs were not available. No claim of employment at a game publisher is made.

## Decisions

Three characters are included: Ahmed, Dial and Yaaz. Eight characters have permanent cash unlocks from NGN 100 to NGN 300; Lowtide and Rook also have coin alternatives. Every character shares the current movement, combat and health systems. The earlier dossier ratings were presentation values, not implemented class power; the screen now labels shared BASE stats and explicitly discloses appearance-only unlocks. Sell appearance and personal preference, not implied statistical advantages.

Swiss Army Nomad remains included. The eight other weapon appearances have stable IDs and cash prices; Axe and Kukri also have coin alternatives. The current player weapon selection changes the held model, not damage or range. Do not advertise power upgrades.

The three takedown packs already have all eight paired moves enabled in the Player prefab. Their previous NGN 2,000 / 2,500 / 3,000 targets are retained as PLANNED prices, but new cash/coin purchases are blocked for these existing included animations. Gameplay availability and existing paid entitlements are preserved. Selling another unlock for content already available would create no player value. Distinct additional animations or a separately designed customization benefit are required before activating those products. Do not silently remove currently available animations to make the price meaningful.

## Complete catalogue

| Product | Cash target (NGN) | Optional coin unlock | Contents / availability |
| --- | ---: | ---: | --- |
| 100 Coins | 100 | — | Cold State in-game currency |
| 500 Coins | 400 | — | Cold State in-game currency |
| 1,200 Coins | 900 | — | Cold State in-game currency |
| LT. AHMED | Included | — | Field Operative · Included with every account |
| DIAL | Included | — | Recon Specialist · Included with every account |
| LOWTIDE | 100 | 400 | Field Support · Appearance unlock; shared gameplay stats |
| ROOK | 150 | 600 | Assault Operative · Appearance unlock; shared gameplay stats |
| SWITCH | 150 | — | Tactical Specialist · Appearance unlock; shared gameplay stats |
| YAAZ | Included | — | Support Specialist · Included with every account |
| KENJI | 200 | — | Infiltration Specialist · Appearance unlock; shared gameplay stats |
| PAPYRUS | 150 | — | Recon Operative · Appearance unlock; shared gameplay stats |
| OCTANE | 200 | — | Mobility Specialist · Appearance unlock; shared gameplay stats |
| TAJI | 250 | — | Assault Operative · Appearance unlock; shared gameplay stats |
| KAIRO | 300 | — | Recon Specialist · Appearance unlock; shared gameplay stats |
| SILENT APPROACH | 2000 | — | Already playable; planned price only, no new charge |
| CLOSE QUARTERS | 2500 | — | Already playable; planned price only, no new charge |
| BLADE WORK | 3000 | — | Already playable; planned price only, no new charge |
| SCOUT KIT | 150 | — | LOWTIDE + 100 coins |
| COVERT PACK | 400 | — | SWITCH + PAPYRUS + 200 coins |
| OPERATOR PACK | 600 | — | KAIRO + ROOK + 300 coins |
| Swiss Army Nomad | Included | — | Included starter weapon |
| Stornguard Axe | 100 | 300 | Weapon appearance · No damage or range bonus |
| Razorclaw Kukri | 150 | 450 | Weapon appearance · No damage or range bonus |
| Blazeheart Knife | 150 | — | Weapon appearance · No damage or range bonus |
| Celestial Dagger | 200 | — | Weapon appearance · No damage or range bonus |
| Karambit Emberfang | 200 | — | Weapon appearance · No damage or range bonus |
| Karambit Bloodthorn | 250 | — | Weapon appearance · No damage or range bonus |
| Karambit Stormfang | 250 | — | Weapon appearance · No damage or range bonus |
| Nato's Kunai | 300 | — | Weapon appearance · No damage or range bonus |

## Earn rates and progression

The authoritative account grant remains 400 coins. Daily rewards remain 20, 25, 30, 35, 40, 50, 100: 300 coins per seven successful claims. Missed days preserve the sequence. There is no energy meter, lost streak, purchase timer or payment required to attempt a mission.

An unspent new-account wallet can unlock Lowtide (400) or the Axe (300) immediately. Rook (600) is reachable after six daily claims if the starting balance is retained. Kukri (450) is reachable after three claims. These are alternative choices, not cumulative guarantees: spending the wallet changes the next unlock date. A four-week daily loop supplies 1,200 coins; the initial 400 is granted only once.

Cash pickups currently display a local +25 but the selected server economy refuses client-originated gameplay grants. Mission completion submits XP, not an authenticated coin reward. Do not assume those two sources fund the shop. This change does not create an arbitrary client grant endpoint or silently inflate wallets. A future mission coin grant needs server-verifiable progression and replay protection; only then should earn rates be retuned.

## Bundle value

| Bundle | Separate exact contents | Bundle | Reduction |
| --- | ---: | ---: | ---: |
| Scout Kit: Lowtide + 100 coins | NGN 200 | NGN 150 | 25% |
| Covert: Switch + Papyrus + 200 coins | NGN 500 | NGN 400 | 20% |
| Operator: Kairo + Rook + 300 coins | NGN 750 | NGN 600 | 20% |

The comparison uses the exact standalone contents and 100-coin packs. No invented reference price or expiring discount is needed. Overlapping owned/reserved items block a full-price duplicate bundle; there is no automatic complete-my-bundle discount in this implementation. Present the reason and standalone choices instead of charging again. Existing orders retain their original immutable price, grants and coin bonuses, including older 500/1,000-coin bundle snapshots.

## Player flow and purchase psychology

Login / choose Player ID → choose among three included appearances → play an operation → complete objectives / extract → see progression and daily wallet → optionally browse shop / preview → deliberately choose a known item → verify the full price → platform purchase sheet → verified server entitlement → refreshed account state. The shop is optional and does not interrupt failure, retry or extraction.

Use freely explorable previews, named permanent items, visible fiat totals, small understandable bundles and a modest bulk-coin discount. The reasons to buy are self-expression, liking the art and wanting a clear bundle. Keep basic combat, movement, progression and replay access free. Do not add covert prompts, fake scarcity, loot boxes, pay-to-retry, countdown pressure, personalized prices, or a misleading best-value badge. Paid dossier ratings must not imply non-existent gameplay benefits.

## Database and implementation findings

The database uses private tables, restricted runtime privileges, atomic player/wallet locks, idempotent operations, immutable order snapshots, durable webhook jobs and verified payment amounts. Those are good foundations. The latest additive migration installs 29 products, 22 cash offers, four included products and three already-playable planned takedowns. Old prototype SKUs remain hidden; ownership, order history, reward timing and wallet balances are preserved.

Default included items are merged into authenticated inventory reads. Existing accounts receive the same included roster without rewriting wallet balances or creating duplicate paid orders. Both cash and coin purchase routes reject products overlapping included entitlements. Stable weapon IDs are serialized in the menu and Player prefab and saved independently of the UI index. Native and legacy PlayerPrefs purchases are not promoted to server ownership.

The Unity shop previously read only serialized coin prices; negative takedown/bundle values became UNAVAILABLE even after website cash prices were updated. All three in-game shop screens now read the versioned pricing manifest. A catalogue version handshake blocks spending against a stale database. GameShop is a routing boundary, not a payment SDK. A local callback or web redirect never writes paid ownership.

## Google Play and App Store activation

The user confirmed both storefronts. In-app digital purchases require an appropriate native billing path; this build does not send players to Paystack. The repository currently has no installed com.unity.purchasing package or working native receipt fulfillment. Native cash buttons remain unavailable until a real adapter and backend verification are connected. Displaying a target price is not a completed payment integration.

The native product mapping is exported in Backend/Commerce/deploy/native-store-products.csv. Create the non-consumable character, weapon and bundle products and consumable coin products in Play Console and App Store Connect. Set Nigerian prices to the listed targets; actual platform metadata must supply the localized charge. The GameShop adapter rejects Nigerian character amounts above NGN 300, rejects character purchases in territories without an approved cap, and never grants ownership locally. Implement provider-specific receipt/token verification, account binding, transaction deduplication, restore and refund handling on the backend before enabling native sales.

Supabase is installed and connected, but its SQL execution tools are not exposed in this thread. The tested staging-only script is Backend/Commerce/deploy/fair-value-catalogue.sql (migration 007). Apply that entire script to title 42891 staging; do not rerun migrations 001-006 or old catalogue installers over the new version. This review does not claim the live database has already been updated. All paid catalogue entries remain test-only and live payments remain gated.

## Measurement before repricing

Track eligible shop visitors, item impressions, preview use, checkout starts, verified/fulfilled purchases, payment failures, cancellations, support cases and refunds. Compare day-1/day-7/day-30 retention for buyers and non-buyers without claiming that correlation proves causation. Separate new-account grants, daily grants, paid coins and sinks in the ledger. Measure time to first earned unlock and total spend as well as revenue per active user.

Start with the fixed public prices above. After enough eligible visitors and purchases, test one change at a time over comparable cohorts: bundle composition, preview clarity, or the price of one appearance. Report uncertainty and never call a small sample an optimum. Do not alter existing purchased rights in an experiment.

## Primary references checked

- [Paystack fees](https://paystack.com/pricing): Nigerian local fee 1.5% + NGN 100, with the fixed component waived below NGN 2,500. These are payment processing costs, not a profit forecast; taxes, platform fees and support costs are separate.
- [Paystack supported currencies](https://paystack.com/docs/v2/api/supported-currencies): NGN amounts are submitted in kobo and the minimum is NGN 50. The earlier NGN 2,000 minimum was a catalogue decision, not a provider requirement.
- [Google Play payments policy](https://support.google.com/googleplay/android-developer/answer/9858738?hl=en): digital goods generally use Play billing, subject to the listed regional/program exceptions.
- [Apple review guidelines](https://developer.apple.com/app-store/review/guidelines/): in-app purchase and regional external-purchase conditions.
- [Apple supported price conventions](https://www.apple.com/newsroom/pdfs/App-Store-Pricing-Update.pdf): Nigeria has NGN price points; confirm the actual chosen price and applicable storefront metadata in App Store Connect.
