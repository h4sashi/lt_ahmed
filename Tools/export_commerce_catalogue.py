#!/usr/bin/env python3
"""Export the actual Unity shop into a deterministic, test-only commerce migration.

Run from any directory. Existing migrations are never rewritten. The new migration
is a reviewed catalogue release; add another numbered migration for later releases.
"""
from pathlib import Path
import hashlib
import json
import re

ROOT = Path(__file__).resolve().parent.parent
COMMERCE = ROOT / 'Backend/Commerce'
SOURCES = {
    'characters': 'Assets/Resources/PlayableCharacters.asset',
    'takedowns': 'Assets/LtAhmedTakedownsUI/Resources/TakedownShopCatalog.asset',
    'bundles': 'Assets/LtAhmedBundlesShowcaseUI/Data/BundleOffers.json',
}
TEST_PRICES_KOBO = {
    'credits-100': 200000,
    'credits-500': 200000,
    'credits-1200': 450000,
    'bundle:covert_pack': 201500,
    'bundle:operator_pack': 250000,
}


def entries(path):
    """Read top-level Unity catalogue entries, retaining nested move text."""
    return [dict(id=part.splitlines()[0].strip(), text=part)
            for part in re.split(r'\n  - id: ', path.read_text())[1:]]


def field(text, name):
    match = re.search(r'^    ' + re.escape(name) + r':\s*(.*?)\s*$', text, re.M)
    if not match:
        raise ValueError('Missing catalogue field: ' + name)
    return match.group(1)


def build_catalogue():
    products = []

    def add(sku, name, category, description, grants, coins=0, coin_price=None,
            cash_price=None, art='character'):
        products.append(dict(sku=sku, name=name, category=category,
            description=description, itemGrants=grants, coinGrant=coins,
            coinPrice=coin_price, priceKobo=cash_price, art=art,
            testOnly=cash_price is not None))

    for count, art in [(100, 'coin'), (500, 'coins'), (1200, 'stack')]:
        add(f'credits-{count}', f'{count:,} Coins', 'Coins', 'Cold State in-game currency',
            [], coins=count, cash_price=TEST_PRICES_KOBO[f'credits-{count}'], art=art)
    for character in entries(ROOT / SOURCES['characters']):
        key, text = character['id'], character['text']
        price = int(field(text, 'price'))
        add('character:' + key, field(text, 'displayName'), 'Characters',
            field(text, 'alias') + (' · Included with every new account' if price == 0 else ' · Playable character unlock'),
            ['character:' + key], coin_price=price)
    for pack in entries(ROOT / SOURCES['takedowns']):
        key, text = pack['id'], pack['text']
        moves = re.findall(r'^      title: (.+)$', text, re.M)
        price = int(field(text, 'coinPrice'))
        add('takedown:' + key, field(text, 'title'), 'Takedowns',
            ', '.join(move.title() for move in moves), ['takedown:' + key],
            coin_price=price if price >= 0 else None, art='strike')
    for bundle in json.loads((ROOT / SOURCES['bundles']).read_text())['offers']:
        key = bundle['id']
        price = bundle['coinPrice']
        add('bundle:' + key, bundle['title'], 'Bundles',
            ' + '.join(name.upper() for name in bundle['characters']) + f" + {bundle['bonusCoins']:,} bonus coins",
            ['bundle:' + key] + ['character:' + name for name in bundle['characters']],
            coins=bundle['bonusCoins'], coin_price=price if price >= 0 else None,
            cash_price=TEST_PRICES_KOBO['bundle:' + key] if bundle['requiresRealMoney'] else None, art='bundle')
    return dict(version='game-shop-v2', testPricingOnly=True,
        sources={name: dict(path=path, sha256=hashlib.sha256((ROOT / path).read_bytes()).hexdigest())
                 for name, path in SOURCES.items()}, products=products)


def sql_value(value):
    if value is None:
        return 'NULL'
    if isinstance(value, bool):
        return 'true' if value else 'false'
    if isinstance(value, int):
        return str(value)
    if isinstance(value, list):
        return 'ARRAY[' + ','.join(sql_value(item) for item in sorted(value)) + ']::text[]'
    return "'" + value.replace("'", "''") + "'"


def write_export():
    catalogue = build_catalogue()
    products = catalogue['products']
    (COMMERCE / 'config/game-catalogue.json').write_text(json.dumps(catalogue, indent=2) + '\n')
    preview = []
    for p in products:
        kind = 'cash' if p['priceKobo'] is not None else 'included' if p['coinPrice'] == 0 else 'coins' if p['coinPrice'] is not None else 'unavailable'
        preview.append(dict(id=p['sku'], gameId='cold-state', name=p['name'], cat=p['category'],
            desc=p['description'], art=p['art'], price=p['priceKobo'] / 100 if p['priceKobo'] else None,
            coinPrice=p['coinPrice'], purchaseType=kind, testOnly=p['testOnly'], paymentMode='test',
            images=['/portraits/' + item.split(':')[1] + '.png' for item in p['itemGrants'] if item.startswith('character:')],
            enabled=False))
    (COMMERCE / 'config/catalogue-preview.json').write_text(json.dumps(preview, indent=2) + '\n')
    # Migration 004 has been released. Read it without changing its original checksum.
    original = (COMMERCE / 'migrations/004_game_shop_catalogue.sql').read_text()
    rows = ',\n'.join(' (' + sql_value(sku) + ',' + str(price) + '::bigint)'
                     for sku, price in TEST_PRICES_KOBO.items())
    prices = '''-- Apply AFTER migration 004. Revised prices approved for Paystack TEST MODE ONLY.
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
''' + rows + '''
) AS v(sku,price)
WHERE p.game_id='cold-state' AND p.sku=v.sku;
'''
    migration = COMMERCE / 'migrations/005_test_shop_prices.sql'
    if migration.exists() and migration.read_text() != prices:
        raise ValueError('Migration 005 is already released; add a new numbered migration instead.')
    migration.write_text(prices)
    prefix = '''-- Run this WHOLE file in the staging Supabase SQL Editor after deploying the updated backend.
-- Approved TEST prices: coin packs NGN 2,000/2,000/4,500; Covert NGN 2,015; Operator (Kairo) NGN 2,500.
BEGIN;
DO $$ BEGIN
 IF NOT EXISTS(SELECT 1 FROM economy.games WHERE game_id='cold-state' AND title_id='42891' AND authority='staging') THEN
  RAISE EXCEPTION 'Expected the Cold State staging database mapped to PlayFab title 42891';
 END IF;
END $$;
'''
    suffix = '''
SELECT sku,name,category,coin_cost,price_kobo,coin_grant,item_grants,test_only,enabled
FROM economy.products WHERE game_id='cold-state' AND store_visible ORDER BY category,sku;
COMMIT;
'''
    manual = '-- Includes catalogue 004 and revised prices 005. Do NOT rerun migrations 001-003.\n' + prefix + original + '\n' + prices + suffix
    (COMMERCE / 'deploy/paystack-test-catalogue.sql').write_text(manual)
    (COMMERCE / 'deploy/paystack-test-prices.sql').write_text(
        '-- Price update only (005): use if the aligned 20-product catalogue is already installed.\n'
        + prefix + prices + suffix)
    print(f'Exported {len(products)} actual game offers; five cash offers use approved TEST prices only.')


if __name__ == '__main__':
    write_export()
