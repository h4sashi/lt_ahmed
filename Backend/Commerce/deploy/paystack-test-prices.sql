-- Price update only (005): use if the aligned 20-product catalogue is already installed.
-- Run this WHOLE file in the staging Supabase SQL Editor after deploying the updated backend.
-- Approved TEST prices: coin packs NGN 2,000/2,000/4,500; Covert NGN 2,015; Operator (Kairo) NGN 2,500.
BEGIN;
DO $$ BEGIN
 IF NOT EXISTS(SELECT 1 FROM economy.games WHERE game_id='cold-state' AND title_id='42891' AND authority='staging') THEN
  RAISE EXCEPTION 'Expected the Cold State staging database mapped to PlayFab title 42891';
 END IF;
END $$;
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

SELECT sku,name,category,coin_cost,price_kobo,coin_grant,item_grants,test_only,enabled
FROM economy.products WHERE game_id='cold-state' AND store_visible ORDER BY category,sku;
COMMIT;
