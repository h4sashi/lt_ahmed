-- Apply AFTER migration 004. Revised prices approved for Paystack TEST MODE ONLY.
-- Minimum visible cash price is NGN 2,000. Existing order snapshots and wallets are preserved.
DO $$ BEGIN
 IF (SELECT count(*) FROM economy.products WHERE game_id='cold-state' AND store_visible
     AND mapping_approved AND test_only AND sku IN
     ('credits-100','credits-500','credits-1200','bundle:covert_pack','bundle:operator_pack')) <> 5 THEN
  RAISE EXCEPTION 'Apply the game shop catalogue (migration 004) before the price update';
 END IF;
END $$;
UPDATE economy.products AS p
SET price_kobo=v.price,preview_price_kobo=v.price
FROM (VALUES
 ('credits-100',200000::bigint),
 ('credits-500',200000::bigint),
 ('credits-1200',450000::bigint),
 ('bundle:covert_pack',201500::bigint),
 ('bundle:operator_pack',250000::bigint)
) AS v(sku,price)
WHERE p.game_id='cold-state' AND p.sku=v.sku;
