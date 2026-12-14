-- Apply after 009. The earned-coin alternative is 3,000; cash and bundle grants remain unchanged.
UPDATE economy.products SET coin_cost=3000
WHERE game_id='cold-state' AND sku='takedown:silent_approach';
UPDATE economy.games SET catalogue_version='pack-pricing-v4' WHERE game_id='cold-state';
