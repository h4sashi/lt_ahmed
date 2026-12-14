# Economy snapshot, reconciliation and recovery

No live migration has been performed. Tools currently permit staging only. Back up the exact published CloudScript revision, effective API policies and existing database schema before a real cutover. User confirmation established that the local daily/XP handlers match the live source; live player records and policies still require export/inspection.

## Staging rehearsal

1. Set the private environment file's development title key, MIGRATION_DATABASE_URL, DEPLOYMENT_ENVIRONMENT=staging and PLAYFAB_EXPORT_SEGMENT_ID to a reviewed segment containing all development players. A partial segment is not a complete title backup.
2. Run `node --env-file=.env tools/snapshot-playfab.mjs /PRIVATE/PATH/snapshot.json` from Backend/Commerce. The export reads players in pages, resolves title entity IDs and reads the actual LtAhmedEconomyV1 object. The output is created once with restrictive file permissions. Missing/malformed objects are quarantined, never replaced with defaults. The tool is read-only against PlayFab.
3. Store the raw export in restricted encrypted backup storage. Keep its source timestamp, title ID, schema/mapping version and checksum. Do not commit it. Verify pagination totals against the title's player records, and test recovery of the encrypted backup before migration.
4. Review every quarantined record. For device-only ownership, establish a support/recovery policy and verified evidence. Local CharacterPurchased/WeaponPurchased/TakedownPackPurchased/BundlePurchased keys and client-writable PurchasedItems are not automatically trusted purchase proof. The exporter sets ownershipVerified=false deliberately. Populate exact approved inventory item IDs, set ownershipVerified=true only after review, and give mappingVersion a reviewed immutable identifier. Resolve all quarantine entries before import. Keep the untouched source backup separately.
5. Dry-run `node --env-file=.env tools/import-snapshot.mjs /PRIVATE/PATH/reviewed.json`. This validates identities, title, zero-inclusive balances, reward history, inventory mappings and existing wallets without inserting records.
6. Apply to staging with `node --env-file=.env tools/import-snapshot.mjs /PRIVATE/PATH/reviewed.json --apply-staging`. Each player imports atomically with an opening ledger receipt and audit record. Repeating the same reviewed source is a no-op. A different checksum for an already imported player fails instead of overwriting an active wallet. No existing ready wallet is reset.
7. Run `node --env-file=.env tools/reconcile.mjs /PRIVATE/PATH/reviewed.json`. Require matches=true, no per-player discrepancies, exact record count and matching totals. It compares each balance, ownership set, totalClaims and last claim day; matching aggregate totals alone is insufficient. A nonzero unexplained difference blocks cutover.
8. Run the staging build and provider smoke tests. Preserve the existing UTC calendar reward schedule and missed-day behavior. Verify paid order delivery after reconnect and duplicate/lost responses.

The tools start from a reviewed opening snapshot. If a rehearsal database already has mutations, take a backup and create a separate clean staging project for the next import; do not delete live wallet rows to force an import. Final-delta migration and production credentials require a separate reviewed execution window after the staging rehearsal.

## Production freeze and switch

After the owner approves the reconciled staging result and actual release plan:

1. Pause public checkout and the economy API; stop new payment initialization. Keep a durable record of every payment/order, including already paid but undelivered orders.
2. Set the old PlayFab guard to maintenance and verify reward/spend/pickup writes are rejected. Drain in-flight writes and jobs. Existing external/legacy Supabase token writers must be disabled or isolated too; do not leave two wallet authorities.
3. Take the final restricted snapshot/delta, import it through the reviewed production process, and re-run exact reconciliation. Preserve backups and mapping/checksum records. Record the new-account provisioning boundary so an existing account cannot receive a fresh signup balance.
4. Release the compatible Unity build, enforce the agreed minimum version, point the Node game mapping at the matching production title, and select Supabase authority together. Keep all secrets server-only.
5. Set PlayFab's guard to supabase. Verify old clients cannot change the former object while XP still works. Switch the storefront to the reviewed Node service and retire direct browser/shared-secret legacy wallet writers after checking their actual deployed policies.
6. Run login, identity, daily claim, coin/item purchase, refund/support and duplicate-payment smoke tests. Resume checkout and rewards only after these pass. Monitor review jobs, paid-but-undelivered orders and ledger anomalies.

## Recovery and support

Before any new Supabase mutations, recovery can return to the old authority after verifying the frozen source. After new writes, never simply turn the old writer back on: its balance is stale. Freeze both sides, export committed Supabase operations, reconcile/replay them into the old representation only if the reverse mapping is safe, and verify every player and payment before resuming. Prefer forward repair when reversal would lose entitlements.

The economy.support_orders view lists paid-but-undelivered orders and reviewed jobs. Check the original reference in Paystack before retrying delivery. An uncertain initialization reuses/reconciles its original reference; never create a new paid grant to hide uncertainty. Permanent-item reservations do not automatically expire while a payment may still succeed. Refunds/disputes hold delivery for audited review and never silently subtract assets.

A manual adjustment must use the same transaction service. tools/adjust-support.mjs accepts a reviewed command file containing actor, reason, gameId, playfabId, operationId, signed integer delta and exact item IDs. Dry-run first; --apply-staging is currently limited to staging. Audit/ledger entries are immutable. Do not edit wallet balance cells directly. Production support permissions, retry/release actions, refund policy and staff MFA must be approved before live launch.
