-- Apply only to a new staging project after replacing the development title ID.
UPDATE economy.games
SET title_id='REPLACE_DEVELOPMENT_TITLE_ID', authority='staging'
WHERE game_id='cold-state' AND title_id='UNCONFIGURED-COLD-STATE';
-- Set new_accounts_after to the actual reviewed staging provisioning boundary BEFORE creating test players.
-- Existing accounts before this boundary must use snapshot/import; they never receive a replacement starting wallet.
-- UPDATE economy.games SET new_accounts_after='REPLACE_ACTUAL_UTC_TIMESTAMP' WHERE game_id='cold-state';
-- All nine cash-price products remain disabled. Use a reviewed product migration to enable an approved SKU.
s