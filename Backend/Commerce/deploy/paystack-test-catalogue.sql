-- Includes catalogue 004 and revised prices 005. Do NOT rerun migrations 001-003.
-- Run this WHOLE file in the staging Supabase SQL Editor after deploying the updated backend.
-- Approved TEST prices: coin packs NGN 2,000/2,000/4,500; Covert NGN 2,015; Operator (Kairo) NGN 2,500.
BEGIN;
DO $$ BEGIN
 IF NOT EXISTS(SELECT 1 FROM economy.games WHERE game_id='cold-state' AND title_id='42891' AND authority='staging') THEN
  RAISE EXCEPTION 'Expected the Cold State staging database mapped to PlayFab title 42891';
 END IF;
END $$;
-- Game shop alignment. Apply AFTER 001, 002 and 003; never rerun the initial migrations.
-- User approved these NGN prices for Paystack TEST MODE ONLY. No wallets are changed.
-- Existing order snapshots, receipts and ownership remain intact.
ALTER TABLE economy.products ADD COLUMN IF NOT EXISTS test_only boolean NOT NULL DEFAULT false;

-- Retire the prototype cash SKUs without deleting products referenced by existing orders.
UPDATE economy.products SET enabled=false, store_visible=false
WHERE game_id='cold-state' AND sku IN
 ('bundle-kairo','bundle-ahmed','character-ahmed','character-kairo','takedown-quick','takedown-counter');

INSERT INTO economy.products
 (game_id,sku,name,category,description,art,price_kobo,preview_price_kobo,coin_grant,item_grants,coin_cost,mapping_approved,store_visible,test_only)
VALUES
 ('cold-state','credits-100','100 Coins','Coins','Cold State in-game currency','coin',50000,50000,100,ARRAY[]::text[],NULL,true,true,true),
 ('cold-state','credits-500','500 Coins','Coins','Cold State in-game currency','coins',200000,200000,500,ARRAY[]::text[],NULL,true,true,true),
 ('cold-state','credits-1200','1,200 Coins','Coins','Cold State in-game currency','stack',450000,450000,1200,ARRAY[]::text[],NULL,true,true,true),
 ('cold-state','character:ahmed','LT. AHMED','Characters','Field Operative · Included with every new account','character',NULL,1,0,ARRAY['character:ahmed']::text[],0,true,true,false),
 ('cold-state','character:dial','DIAL','Characters','Recon Specialist · Playable character unlock','character',NULL,1,0,ARRAY['character:dial']::text[],800,true,true,false),
 ('cold-state','character:lowtide','LOWTIDE','Characters','Field Support · Playable character unlock','character',NULL,1,0,ARRAY['character:lowtide']::text[],1000,true,true,false),
 ('cold-state','character:rook','ROOK','Characters','Assault Operative · Playable character unlock','character',NULL,1,0,ARRAY['character:rook']::text[],1200,true,true,false),
 ('cold-state','character:switch','SWITCH','Characters','Tactical Specialist · Playable character unlock','character',NULL,1,0,ARRAY['character:switch']::text[],1400,true,true,false),
 ('cold-state','character:yaaz','YAAZ','Characters','Support Specialist · Playable character unlock','character',NULL,1,0,ARRAY['character:yaaz']::text[],1600,true,true,false),
 ('cold-state','character:kenji','KENJI','Characters','Infiltration Specialist · Playable character unlock','character',NULL,1,0,ARRAY['character:kenji']::text[],1800,true,true,false),
 ('cold-state','character:papyrus','PAPYRUS','Characters','Recon Operative · Playable character unlock','character',NULL,1,0,ARRAY['character:papyrus']::text[],2000,true,true,false),
 ('cold-state','character:octane','OCTANE','Characters','Mobility Specialist · Playable character unlock','character',NULL,1,0,ARRAY['character:octane']::text[],2200,true,true,false),
 ('cold-state','character:taji','TAJI','Characters','Assault Operative · Playable character unlock','character',NULL,1,0,ARRAY['character:taji']::text[],2400,true,true,false),
 ('cold-state','character:kairo','KAIRO','Characters','Recon Specialist · Playable character unlock','character',NULL,1,0,ARRAY['character:kairo']::text[],2600,true,true,false),
 ('cold-state','takedown:silent_approach','SILENT APPROACH','Takedowns','Head Stomp, Neck Break','strike',NULL,1,0,ARRAY['takedown:silent_approach']::text[],600,true,true,false),
 ('cold-state','takedown:close_quarters','CLOSE QUARTERS','Takedowns','Reverse Ddt, Karate Chop Ko, Sleeper Choke','strike',NULL,1,0,ARRAY['takedown:close_quarters']::text[],NULL,true,true,false),
 ('cold-state','takedown:blade_work','BLADE WORK','Takedowns','Grab Flip Stab, Spin Stab, Clavicle Stab','strike',NULL,1,0,ARRAY['takedown:blade_work']::text[],NULL,true,true,false),
 ('cold-state','bundle:scout_kit','SCOUT KIT','Bundles','LOWTIDE + 100 bonus coins','bundle',NULL,1,100,ARRAY['bundle:scout_kit','character:lowtide']::text[],800,true,true,false),
 ('cold-state','bundle:covert_pack','COVERT PACK','Bundles','SWITCH + PAPYRUS + 500 bonus coins','bundle',10000,10000,500,ARRAY['bundle:covert_pack','character:papyrus','character:switch']::text[],NULL,true,true,true),
 ('cold-state','bundle:operator_pack','OPERATOR PACK','Bundles','KAIRO + ROOK + 1,000 bonus coins','bundle',10000,10000,1000,ARRAY['bundle:operator_pack','character:kairo','character:rook']::text[],NULL,true,true,true)
ON CONFLICT (game_id,sku) DO UPDATE SET
 name=EXCLUDED.name,category=EXCLUDED.category,description=EXCLUDED.description,art=EXCLUDED.art,
 price_kobo=EXCLUDED.price_kobo,preview_price_kobo=EXCLUDED.preview_price_kobo,
 coin_grant=EXCLUDED.coin_grant,item_grants=EXCLUDED.item_grants,coin_cost=EXCLUDED.coin_cost,
 mapping_approved=EXCLUDED.mapping_approved,store_visible=EXCLUDED.store_visible,test_only=EXCLUDED.test_only;

-- Only staging gets enabled test checkouts. Backend also rejects test_only products in live mode.
UPDATE economy.products SET enabled=(price_kobo IS NOT NULL AND
 EXISTS(SELECT 1 FROM economy.games WHERE game_id='cold-state' AND authority='staging'))
WHERE game_id='cold-state' AND store_visible;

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
