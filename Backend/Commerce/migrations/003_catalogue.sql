INSERT INTO economy.games(game_id,title_id,name) VALUES('cold-state','UNCONFIGURED-COLD-STATE','Cold State');
-- Prices and six non-coin grant mappings are provisional. None of these products are purchasable.
INSERT INTO economy.products(game_id,sku,name,category,description,art,preview_price_kobo,coin_grant) VALUES
 ('cold-state','bundle-kairo','Kairo Bundle','Bundles','Kairo + Quick Strike + 500 Coins','bundle',500000,500),
 ('cold-state','bundle-ahmed','Ahmed Bundle','Bundles','Ahmed variant + Counter Strike + 1,200 Coins','bundle2',850000,1200),
 ('cold-state','credits-100','100 Coins','Coins','Cold State in-game currency','coin',50000,100),
 ('cold-state','credits-500','500 Coins','Coins','Cold State in-game currency','coins',200000,500),
 ('cold-state','credits-1200','1,200 Coins','Coins','Cold State in-game currency','stack',450000,1200),
 ('cold-state','character-kairo','Kairo','Characters','Playable character unlock','character',300000,0),
 ('cold-state','character-ahmed','Ahmed','Characters','Playable character unlock','character2',350000,0),
 ('cold-state','takedown-quick','Quick Strike','Takedowns','Takedown animation unlock','strike',150000,0),
 ('cold-state','takedown-counter','Counter Strike','Takedowns','Takedown animation unlock','counter',180000,0);
-- Actual game identifiers, without guessing correspondence to provisional store SKUs.
INSERT INTO economy.items(game_id,item_id,kind) VALUES
 ('cold-state','character:ahmed','character'),('cold-state','character:dial','character'),('cold-state','character:lowtide','character'),
 ('cold-state','character:rook','character'),('cold-state','character:switch','character'),('cold-state','character:yaaz','character'),
 ('cold-state','character:kenji','character'),('cold-state','character:papyrus','character'),('cold-state','character:octane','character'),
 ('cold-state','character:taji','character'),('cold-state','character:kairo','character'),
 ('cold-state','takedown:silent_approach','takedown'),('cold-state','takedown:close_quarters','takedown'),('cold-state','takedown:blade_work','takedown'),
 ('cold-state','bundle:scout_kit','bundle'),('cold-state','bundle:covert_pack','bundle'),('cold-state','bundle:operator_pack','bundle');
CREATE VIEW economy.support_orders WITH (security_invoker=true) AS
 SELECT o.reference,o.game_id,o.player_id,o.payment_state,o.delivery_state,o.created_at,j.kind,j.state AS job_state,j.error_code
 FROM economy.orders o LEFT JOIN economy.jobs j USING(order_id)
 WHERE (o.payment_state='verified' AND o.delivery_state!='delivered') OR o.delivery_state='review' OR j.state='review';
GRANT SELECT ON economy.support_orders TO economy_runtime;

UPDATE economy.games SET default_items=ARRAY['character:ahmed'] WHERE game_id='cold-state';
INSERT INTO economy.products(game_id,sku,name,category,description,art,preview_price_kobo,item_grants,coin_cost,mapping_approved,store_visible) VALUES('cold-state','character:dial','dial','Characters','In-game coin purchase','character',1,ARRAY['character:dial'],800,true,false);
INSERT INTO economy.products(game_id,sku,name,category,description,art,preview_price_kobo,item_grants,coin_cost,mapping_approved,store_visible) VALUES('cold-state','character:lowtide','lowtide','Characters','In-game coin purchase','character',1,ARRAY['character:lowtide'],1000,true,false);
INSERT INTO economy.products(game_id,sku,name,category,description,art,preview_price_kobo,item_grants,coin_cost,mapping_approved,store_visible) VALUES('cold-state','character:rook','rook','Characters','In-game coin purchase','character',1,ARRAY['character:rook'],1200,true,false);
INSERT INTO economy.products(game_id,sku,name,category,description,art,preview_price_kobo,item_grants,coin_cost,mapping_approved,store_visible) VALUES('cold-state','character:switch','switch','Characters','In-game coin purchase','character',1,ARRAY['character:switch'],1400,true,false);
INSERT INTO economy.products(game_id,sku,name,category,description,art,preview_price_kobo,item_grants,coin_cost,mapping_approved,store_visible) VALUES('cold-state','character:yaaz','yaaz','Characters','In-game coin purchase','character',1,ARRAY['character:yaaz'],1600,true,false);
INSERT INTO economy.products(game_id,sku,name,category,description,art,preview_price_kobo,item_grants,coin_cost,mapping_approved,store_visible) VALUES('cold-state','character:kenji','kenji','Characters','In-game coin purchase','character',1,ARRAY['character:kenji'],1800,true,false);
INSERT INTO economy.products(game_id,sku,name,category,description,art,preview_price_kobo,item_grants,coin_cost,mapping_approved,store_visible) VALUES('cold-state','character:papyrus','papyrus','Characters','In-game coin purchase','character',1,ARRAY['character:papyrus'],2000,true,false);
INSERT INTO economy.products(game_id,sku,name,category,description,art,preview_price_kobo,item_grants,coin_cost,mapping_approved,store_visible) VALUES('cold-state','character:octane','octane','Characters','In-game coin purchase','character',1,ARRAY['character:octane'],2200,true,false);
INSERT INTO economy.products(game_id,sku,name,category,description,art,preview_price_kobo,item_grants,coin_cost,mapping_approved,store_visible) VALUES('cold-state','character:taji','taji','Characters','In-game coin purchase','character',1,ARRAY['character:taji'],2400,true,false);
INSERT INTO economy.products(game_id,sku,name,category,description,art,preview_price_kobo,item_grants,coin_cost,mapping_approved,store_visible) VALUES('cold-state','character:kairo','kairo','Characters','In-game coin purchase','character',1,ARRAY['character:kairo'],2600,true,false);
INSERT INTO economy.products(game_id,sku,name,category,description,art,preview_price_kobo,item_grants,coin_cost,mapping_approved,store_visible) VALUES('cold-state','takedown:silent_approach','Silent Approach','Takedowns','In-game coin purchase','strike',1,ARRAY['takedown:silent_approach'],600,true,false);
INSERT INTO economy.products(game_id,sku,name,category,description,art,preview_price_kobo,item_grants,coin_cost,coin_grant,mapping_approved,store_visible) VALUES('cold-state','bundle:scout_kit','Scout Kit','Bundles','Lowtide and 100 bonus coins','bundle',1,ARRAY['bundle:scout_kit','character:lowtide'],800,100,true,false);
