-- COMPATIBILITY ALIAS: installs pack-pricing-v4. Prefer pack-pricing-catalogue.sql.
-- FINAL installer for an initialized Cold State database (001-006, 007, 008 or 009).
-- Includes the previous loadout defaults plus the requested pack prices and matching bundle packs.
BEGIN;
DO $$ BEGIN
 IF NOT EXISTS(SELECT 1 FROM economy.games WHERE game_id='cold-state' AND title_id='42891' AND authority='staging') THEN
  RAISE EXCEPTION 'Expected the Cold State staging database mapped to PlayFab title 42891';
 END IF;
END $$;
-- Bundle and takedown prices v3. Full additive catalogue; no wallet, order or ownership rewrites.
ALTER TABLE economy.games ADD COLUMN IF NOT EXISTS catalogue_version text NOT NULL DEFAULT 'game-shop-v2';
INSERT INTO economy.items(game_id,item_id,kind)
SELECT 'cold-state', v.item_id, v.kind FROM (VALUES
 ('bundle:covert_pack','bundle'),
 ('bundle:operator_pack','bundle'),
 ('bundle:scout_kit','bundle'),
 ('character:ahmed','character'),
 ('character:dial','character'),
 ('character:kairo','character'),
 ('character:kenji','character'),
 ('character:lowtide','character'),
 ('character:octane','character'),
 ('character:papyrus','character'),
 ('character:rook','character'),
 ('character:switch','character'),
 ('character:taji','character'),
 ('character:yaaz','character'),
 ('takedown:default_stab','takedown'),
 ('takedown:sleeper_choke','takedown'),
 ('takedown:blade_work','takedown'),
 ('takedown:close_quarters','takedown'),
 ('takedown:silent_approach','takedown'),
 ('weapon:blazeheart_knife','weapon'),
 ('weapon:celestial_dagger','weapon'),
 ('weapon:karambit_bloodthorn','weapon'),
 ('weapon:karambit_emberfang','weapon'),
 ('weapon:karambit_stormfang','weapon'),
 ('weapon:natos_kunai','weapon'),
 ('weapon:razorclaw_kukri','weapon'),
 ('weapon:stornguard_axe','weapon'),
 ('weapon:swiss_army_nomad','weapon')
) AS v(item_id,kind) ON CONFLICT DO NOTHING;
-- Disable the target rows before changing cash/free classification to satisfy the existing constraint.
UPDATE economy.products SET enabled=false,store_visible=false WHERE game_id='cold-state';
INSERT INTO economy.products(game_id,sku,name,category,description,art,price_kobo,preview_price_kobo,coin_grant,item_grants,coin_cost,mapping_approved,store_visible,test_only)
VALUES
 ('cold-state','credits-100','100 Coins','Coins','Cold State in-game currency','coin',10000,10000,100,ARRAY[]::text[],NULL,true,true,true),
 ('cold-state','credits-500','500 Coins','Coins','Cold State in-game currency','coins',40000,40000,500,ARRAY[]::text[],NULL,true,true,true),
 ('cold-state','credits-1200','1,200 Coins','Coins','Cold State in-game currency','stack',90000,90000,1200,ARRAY[]::text[],NULL,true,true,true),
 ('cold-state','character:ahmed','LT. AHMED','Characters','Field Operative · Included with every account','character',NULL,1,0,ARRAY['character:ahmed']::text[],0,true,true,false),
 ('cold-state','character:dial','DIAL','Characters','Recon Specialist · Included with every account','character',NULL,1,0,ARRAY['character:dial']::text[],0,true,true,false),
 ('cold-state','character:lowtide','LOWTIDE','Characters','Field Support · Appearance unlock; shared gameplay stats','character',10000,10000,0,ARRAY['character:lowtide']::text[],400,true,true,true),
 ('cold-state','character:rook','ROOK','Characters','Assault Operative · Appearance unlock; shared gameplay stats','character',15000,15000,0,ARRAY['character:rook']::text[],600,true,true,true),
 ('cold-state','character:switch','SWITCH','Characters','Tactical Specialist · Appearance unlock; shared gameplay stats','character',15000,15000,0,ARRAY['character:switch']::text[],NULL,true,true,true),
 ('cold-state','character:yaaz','YAAZ','Characters','Support Specialist · Included with every account','character',NULL,1,0,ARRAY['character:yaaz']::text[],0,true,true,false),
 ('cold-state','character:kenji','KENJI','Characters','Infiltration Specialist · Appearance unlock; shared gameplay stats','character',20000,20000,0,ARRAY['character:kenji']::text[],NULL,true,true,true),
 ('cold-state','character:papyrus','PAPYRUS','Characters','Recon Operative · Appearance unlock; shared gameplay stats','character',15000,15000,0,ARRAY['character:papyrus']::text[],NULL,true,true,true),
 ('cold-state','character:octane','OCTANE','Characters','Mobility Specialist · Appearance unlock; shared gameplay stats','character',20000,20000,0,ARRAY['character:octane']::text[],NULL,true,true,true),
 ('cold-state','character:taji','TAJI','Characters','Assault Operative · Appearance unlock; shared gameplay stats','character',25000,25000,0,ARRAY['character:taji']::text[],NULL,true,true,true),
 ('cold-state','character:kairo','KAIRO','Characters','Recon Specialist · Appearance unlock; shared gameplay stats','character',30000,30000,0,ARRAY['character:kairo']::text[],NULL,true,true,true),
 ('cold-state','takedown:silent_approach','SILENT APPROACH','Takedowns','Head Stomp, Neck Break','strike',150000,150000,0,ARRAY['takedown:silent_approach']::text[],3000,true,true,true),
 ('cold-state','takedown:close_quarters','CLOSE QUARTERS','Takedowns','Reverse DDT, Karate Chop KO; Sleeper Choke is free for everyone','strike',200000,200000,0,ARRAY['takedown:close_quarters']::text[],NULL,true,true,true),
 ('cold-state','takedown:blade_work','BLADE WORK','Takedowns','Grab Flip Stab, Spin Stab, Clavicle Stab','strike',250000,250000,0,ARRAY['takedown:blade_work']::text[],NULL,true,true,true),
 ('cold-state','bundle:scout_kit','SCOUT KIT','Bundles','LOWTIDE + SILENT APPROACH + 100 coins','bundle',150000,150000,100,ARRAY['bundle:scout_kit','character:lowtide','takedown:silent_approach']::text[],NULL,true,true,true),
 ('cold-state','bundle:covert_pack','COVERT PACK','Bundles','SWITCH + PAPYRUS + CLOSE QUARTERS + 200 coins','bundle',200000,200000,200,ARRAY['bundle:covert_pack','character:papyrus','character:switch','takedown:close_quarters']::text[],NULL,true,true,true),
 ('cold-state','bundle:operator_pack','OPERATOR PACK','Bundles','KAIRO + ROOK + BLADE WORK + 300 coins','bundle',250000,250000,300,ARRAY['bundle:operator_pack','character:kairo','character:rook','takedown:blade_work']::text[],NULL,true,true,true),
 ('cold-state','weapon:swiss_army_nomad','Swiss Army Nomad','Weapons','Included starter weapon','weapon',NULL,1,0,ARRAY['weapon:swiss_army_nomad']::text[],0,true,true,false),
 ('cold-state','weapon:stornguard_axe','Stornguard Axe','Weapons','Weapon appearance · No damage or range bonus','weapon',10000,10000,0,ARRAY['weapon:stornguard_axe']::text[],300,true,true,true),
 ('cold-state','weapon:razorclaw_kukri','Razorclaw Kukri','Weapons','Weapon appearance · No damage or range bonus','weapon',15000,15000,0,ARRAY['weapon:razorclaw_kukri']::text[],450,true,true,true),
 ('cold-state','weapon:blazeheart_knife','Blazeheart Knife','Weapons','Weapon appearance · No damage or range bonus','weapon',15000,15000,0,ARRAY['weapon:blazeheart_knife']::text[],NULL,true,true,true),
 ('cold-state','weapon:celestial_dagger','Celestial Dagger','Weapons','Weapon appearance · No damage or range bonus','weapon',20000,20000,0,ARRAY['weapon:celestial_dagger']::text[],NULL,true,true,true),
 ('cold-state','weapon:karambit_emberfang','Karambit Emberfang','Weapons','Weapon appearance · No damage or range bonus','weapon',20000,20000,0,ARRAY['weapon:karambit_emberfang']::text[],NULL,true,true,true),
 ('cold-state','weapon:karambit_bloodthorn','Karambit Bloodthorn','Weapons','Weapon appearance · No damage or range bonus','weapon',25000,25000,0,ARRAY['weapon:karambit_bloodthorn']::text[],NULL,true,true,true),
 ('cold-state','weapon:karambit_stormfang','Karambit Stormfang','Weapons','Weapon appearance · No damage or range bonus','weapon',25000,25000,0,ARRAY['weapon:karambit_stormfang']::text[],NULL,true,true,true),
 ('cold-state','weapon:natos_kunai','Nato''s Kunai','Weapons','Weapon appearance · No damage or range bonus','weapon',30000,30000,0,ARRAY['weapon:natos_kunai']::text[],NULL,true,true,true)
ON CONFLICT(game_id,sku) DO UPDATE SET
 name=excluded.name,category=excluded.category,description=excluded.description,art=excluded.art,
 price_kobo=excluded.price_kobo,preview_price_kobo=excluded.preview_price_kobo,
 coin_grant=excluded.coin_grant,item_grants=excluded.item_grants,coin_cost=excluded.coin_cost,
 mapping_approved=true,store_visible=true,test_only=excluded.test_only;
UPDATE economy.games SET default_items=ARRAY['character:ahmed','character:dial','character:yaaz','weapon:swiss_army_nomad','takedown:default_stab','takedown:sleeper_choke']::text[],catalogue_version='pack-pricing-v4' WHERE game_id='cold-state';
UPDATE economy.products p SET enabled=(g.authority='staging' AND p.price_kobo IS NOT NULL)
FROM economy.games g WHERE p.game_id=g.game_id AND p.game_id='cold-state' AND p.store_visible AND p.mapping_approved;

SELECT catalogue_version,default_items FROM economy.games WHERE game_id='cold-state';
SELECT sku,price_kobo,coin_cost,coin_grant,item_grants,enabled,test_only FROM economy.products WHERE game_id='cold-state' AND store_visible ORDER BY category,sku;
COMMIT;
