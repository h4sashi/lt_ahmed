-- Run this WHOLE file once in the staging Supabase SQL Editor. Safe to rerun.
BEGIN;
DO $$ BEGIN
 IF NOT EXISTS(SELECT 1 FROM economy.games WHERE game_id='cold-state' AND title_id='42891' AND authority='staging') THEN
  RAISE EXCEPTION 'Expected the Cold State staging database mapped to PlayFab title 42891';
 END IF;
END $$;
-- Add cash prices to the three existing takedown packs in Paystack TEST MODE ONLY.
-- Keep existing coin costs, grants, wallets, ownership and order snapshots unchanged.
DO $$ BEGIN
 IF (SELECT count(*) FROM economy.products WHERE game_id='cold-state'
     AND store_visible AND mapping_approved AND category='Takedowns'
     AND sku IN ('takedown:silent_approach','takedown:close_quarters','takedown:blade_work')) <> 3 THEN
  RAISE EXCEPTION 'Apply the game shop catalogue (migration 004) before takedown pricing';
 END IF;
END $$;
UPDATE economy.products AS p
SET price_kobo=v.price,preview_price_kobo=v.price,test_only=true,
    enabled=(g.authority='staging')
FROM (VALUES
 ('takedown:silent_approach',200000::bigint),
 ('takedown:close_quarters',250000::bigint),
 ('takedown:blade_work',300000::bigint)
) AS v(sku,price),economy.games AS g
WHERE p.game_id='cold-state' AND g.game_id=p.game_id AND p.sku=v.sku;

SELECT sku,name,price_kobo,coin_cost,item_grants,test_only,enabled
FROM economy.products WHERE game_id='cold-state' AND category='Takedowns' AND store_visible ORDER BY price_kobo;
COMMIT;
