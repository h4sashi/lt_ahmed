# Cold State economy and launch pricing review

Reviewed 14 December 2026. This is a tested starting model, not an empirically proven revenue optimum. The review uses Unity gameplay/UI code, authored scenes and assets, database migrations and transaction code, disposable PostgreSQL tests, and the public deployed catalogue. Live player records, retention cohorts, revenue, refunds and complete device playthroughs were not available. No claim of employment at a game publisher is made.

## Decisions

Three characters are included: Ahmed, Dial and Yaaz. Eight characters have permanent cash unlocks from NGN 100 to NGN 300; Lowtide and Rook also have coin alternatives. Every character shares the current movement, combat and health systems. The earlier dossier ratings were presentation values, not implemented class power; the screen now labels shared BASE stats and explicitly discloses appearance-only unlocks. Sell appearance and personal preference, not implied statistical advantages.

Swiss Army Nomad remains included. The eight other weapon appearances have stable IDs and cash prices; Axe and Kukri also have coin alternatives. The current player weapon selection changes the held model, not damage or range. Do not advertise power upgrades.

The current design includes Default Stab and Sleeper Choke for everyone. The other seven animations are optional permanent pack unlocks, priced at NGN 1,500 / 2,000 / 2,500. This deliberately replaces the earlier eight-free-moves prototype at the user's request. Existing purchased pack entitlements remain valid. Silent Approach also has a 3,000-coin route. From the initial 400 coins, the remaining 2,600 take 62 daily claims if no coins are spent elsewhere (the current daily sequence totals 300 per seven claims). No mission requires a paid takedown.

Every campaign launch opens a minimalist loadout before loading the mission, including Continue, mission selection, Next and Retry. There are at most three equipped moves, with Default Stab permanently occupying one slot. Choke is selected in slot two initially; the optional slots can be changed or left empty. Tap a slot to choose the starting move. The existing attack button offers only the equipped moves during combat. No inventory screen or shop is added inside the mission.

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
| SILENT APPROACH | 1500 | 3000 | Head Stomp + Neck Break |
| CLOSE QUARTERS | 2000 | — | Reverse DDT + Karate Chop KO; choke is already free |
| BLADE WORK | 2500 | — | Grab Flip Stab + Spin Stab + Clavicle Stab |
| SCOUT KIT | 1500 | — | LOWTIDE + SILENT APPROACH + 100 coins |
| COVERT PACK | 2000 | — | SWITCH + PAPYRUS + CLOSE QUARTERS + 200 coins |
| OPERATOR PACK | 2500 | — | KAIRO + ROOK + BLADE WORK + 300 coins |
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
| Scout: Lowtide + Silent Approach + 100 coins | NGN 1,700 | NGN 1,500 | 11.8% |
| Covert: Switch + Papyrus + Close Quarters + 200 coins | NGN 2,500 | NGN 2,000 | 20% |
| Operator: Kairo + Rook + Blade Work + 300 coins | NGN 3,250 | NGN 2,500 | 23.1% |

The comparison uses exact standalone cash prices and 100-coin packs (the cheapest exact way to buy these 100/200/300 coin bonuses). Silent Approach and selected characters also have earned-coin alternatives, so this is a cash comparison, not a claim that spending is necessary. The bundle prices were explicitly raised by the user to NGN 1,500–2,500; matching takedown packs were added with their approval to make those contents worth more than the bundle price without exceeding the NGN 300 individual-character cap. No invented reference price or expiring discount is needed. Overlapping owned/reserved items block a full-price duplicate bundle; there is no automatic complete-my-bundle discount in this implementation. Present the reason and standalone choices instead of charging again. Existing orders retain their original immutable price, grants and coin bonuses. Matching takedown packs apply to new orders only; older bundles do not gain a retroactive pack entitlement. The game shows an original-contents note where an earlier bundle purchase lacks the newly added pack. A pack already owned through a new bundle cannot be purchased again.

## Player flow and purchase psychology

Login / choose Player ID → choose among three included appearances → choose pre-mission loadout → play an operation → complete objectives / extract → see progression and daily wallet → optionally browse shop / preview → deliberately choose a known item → verify the full price → website recipient review / Paystack checkout → verified server entitlement → refreshed account state. The shop is optional and does not interrupt failure, retry or extraction.

Use freely explorable previews, named permanent items, visible fiat totals, small understandable bundles and a modest bulk-coin discount. The reasons to buy are self-expression, liking the art and wanting a clear bundle. Keep basic combat, movement, progression and replay access free. Do not add covert prompts, fake scarcity, loot boxes, pay-to-retry, countdown pressure, personalized prices, or a misleading best-value badge. Paid dossier ratings must not imply non-existent gameplay benefits.

## Database and implementation findings

The database uses private tables, restricted runtime privileges, atomic player/wallet locks, idempotent operations, immutable order snapshots, durable webhook jobs and verified payment amounts. Those are good foundations. The latest additive migration installs 29 products, 25 test cash offers, four included store products and two additional free takedown defaults. Old prototype SKUs remain hidden; ownership, order history, reward timing and wallet balances are preserved.

Default included items are merged into authenticated inventory reads. Existing accounts receive the same included roster without rewriting wallet balances or creating duplicate paid orders. Both cash and coin purchase routes reject products overlapping included entitlements. Stable weapon IDs are serialized in the menu and Player prefab and saved independently of the UI index. Legacy PlayerPrefs purchases are not promoted to server ownership.

The Unity shop previously read only serialized coin prices; negative takedown/bundle values became UNAVAILABLE even after website cash prices were updated. All three in-game shop screens now read the versioned pricing manifest. A catalogue version handshake blocks spending against a stale database. GameShop is a routing boundary, not a payment SDK. A local callback or web redirect never writes paid ownership.

## Website-only checkout and mobile distribution

All fiat checkout uses https://store.sleepysailor.xyz and the existing Render/Paystack server. No Unity IAP, StoreKit or Google Play Billing adapter is added. The unused native billing interface and native console CSV from the earlier proposal are removed. Coin alternatives still spend through the authenticated economy. Browsing or returning from a website never grants ownership; the game refreshes the account on resume and equipment checks authoritative inventory.

A product link looks like `https://store.sleepysailor.xyz/?sku=takedown%3Ablade_work`. The site selects that exact pack and, when checkout is enabled, opens its recipient form. It does not start a charge automatically. URLs contain neither session tickets nor receipt bearer tokens nor player IDs. Existing pending receipts take priority over product links. Invalid/unknown products cannot create a checkout.

**Distribution limit:** Spotify's reader-app arrangements do not automatically apply to this game. Google Play permits consumption-only games, while purchase links require an applicable exception/program and territory. Apple's general multiplatform-games rule 3.1.3(b) also requires IAP availability; merely hiding links does not establish worldwide App Store compliance. Apple has separate regional external-purchase conditions. Website-only monetization therefore needs a qualifying distribution/storefront arrangement, or a different distribution channel. No worldwide App Store acceptance is claimed.

`Assets/Resources/WebsitePurchaseSettings.json` defaults `approvedMobileExternalLinks` to false. Editor/desktop links work; Android/iOS links and purchase prompts in the loadout stay disabled until the actual distribution and eligible territories are configured. This is a build-wide switch, **not** a country detector or enrollment implementation. Enable only for a build distributed entirely under conditions that permit the links, with any required external-purchase disclosures/APIs/reporting implemented. Hiding links alone does not solve Apple's underlying IAP requirements. Do not enable globally based on a device locale or the fact that checkout is hosted elsewhere.

Supabase is connected, but SQL execution tools are not exposed in this conversation. For the existing initialized database, use only `Backend/Commerce/deploy/pack-pricing-catalogue.sql`. It is one transaction with the full final 29-product upsert and free defaults, and works on the initialized schema after 006, 007, 008 or 009. Do not run the older fair-value installer afterward. The new numbered migration is 010; applied migrations 001–009 are unchanged. All paid entries remain test-only and this work does not enable live payments.

The backend refuses new cash/coin orders for Cold State while the database's catalogue version differs from `pack-pricing-v4`. Existing checkout/operation retries and immutable paid orders remain valid. The SQL preserves wallet balances, claims, ownership and existing order prices/grants. See `Docs/Economy/loadout-handoff.md` for the handoff prompt and validation steps.

## Measurement before repricing

Track eligible shop visitors, item impressions, preview use, checkout starts, verified/fulfilled purchases, payment failures, cancellations, support cases and refunds. Compare day-1/day-7/day-30 retention for buyers and non-buyers without claiming that correlation proves causation. Separate new-account grants, daily grants, paid coins and sinks in the ledger. Measure time to first earned unlock and total spend as well as revenue per active user.

Start with the fixed public prices above. After enough eligible visitors and purchases, test one change at a time over comparable cohorts: bundle composition, preview clarity, or the price of one appearance. Report uncertainty and never call a small sample an optimum. Do not alter existing purchased rights in an experiment.

## Primary references checked

- [Paystack fees](https://paystack.com/pricing): Nigerian local fee 1.5% + NGN 100, with the fixed component waived below NGN 2,500. These are payment processing costs, not a profit forecast; taxes, platform fees and support costs are separate.
- [Paystack supported currencies](https://paystack.com/docs/v2/api/supported-currencies): NGN amounts are submitted in kobo and the minimum is NGN 50. The earlier NGN 2,000 minimum was a catalogue decision, not a provider requirement.
- [Google Play payments policy](https://support.google.com/googleplay/android-developer/answer/9858738?hl=en): digital goods generally use Play billing, subject to the listed regional/program exceptions.
- [Apple review guidelines](https://developer.apple.com/app-store/review/guidelines/): in-app purchase and regional external-purchase conditions.
- [Google Play consumption-only and earned-currency guidance](https://support.google.com/googleplay/android-developer/answer/10281818?hl=en): any category may be consumption-only; external links and alternative-payment messaging have separate requirements.
