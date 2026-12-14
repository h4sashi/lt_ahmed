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

    for count, price, art in [(100, 50000, 'coin'), (500, 200000, 'coins'), (1200, 450000, 'stack')]:
        add(f'credits-{count}', f'{count:,} Coins', 'Coins', 'Cold State in-game currency',
            [], coins=count, cash_price=price, art=art)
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
            cash_price=10000 if bundle['requiresRealMoney'] else None, art='bundle')
    return dict(version='game-shop-v1', testPricingOnly=True,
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
    rows = []
    for p in products:
        values = ['cold-state', p['sku'], p['name'], p['category'], p['description'], p['art'],
                  p['priceKobo'], p['priceKobo'] or 1, p['coinGrant'], p['itemGrants'], p['coinPrice'], True, True, p['testOnly']]
        rows.append(' (' + ','.join(sql_value(value) for value in values) + ')')
    sql = '''-- Game shop alignment. Apply AFTER 001, 002 and 003; never rerun the initial migrations.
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
''' + ',\n'.join(rows) + '''
ON CONFLICT (game_id,sku) DO UPDATE SET
 name=EXCLUDED.name,category=EXCLUDED.category,description=EXCLUDED.description,art=EXCLUDED.art,
 price_kobo=EXCLUDED.price_kobo,preview_price_kobo=EXCLUDED.preview_price_kobo,
 coin_grant=EXCLUDED.coin_grant,item_grants=EXCLUDED.item_grants,coin_cost=EXCLUDED.coin_cost,
 mapping_approved=EXCLUDED.mapping_approved,store_visible=EXCLUDED.store_visible,test_only=EXCLUDED.test_only;

-- Only staging gets enabled test checkouts. Backend also rejects test_only products in live mode.
UPDATE economy.products SET enabled=(price_kobo IS NOT NULL AND
 EXISTS(SELECT 1 FROM economy.games WHERE game_id='cold-state' AND authority='staging'))
WHERE game_id='cold-state' AND store_visible;
'''
    (COMMERCE / 'migrations/004_game_shop_catalogue.sql').write_text(sql)
    manual = '''-- Run this WHOLE file in the staging Supabase SQL Editor after deploying the updated backend.
-- It includes migration 004 only. Do NOT rerun migrations 001-003.
-- Approved TEST prices only: coin packs NGN 500/2,000/4,500; premium bundles NGN 100 each.
BEGIN;
DO $$ BEGIN
 IF NOT EXISTS(SELECT 1 FROM economy.games WHERE game_id='cold-state' AND title_id='42891' AND authority='staging') THEN
  RAISE EXCEPTION 'Expected the Cold State staging database mapped to PlayFab title 42891';
 END IF;
END $$;
''' + sql + '''
SELECT sku,name,category,coin_cost,price_kobo,coin_grant,item_grants,test_only,enabled
FROM economy.products WHERE game_id='cold-state' AND store_visible ORDER BY category,sku;
COMMIT;
'''
    (COMMERCE / 'deploy/paystack-test-catalogue.sql').write_text(manual)
    print(f'Exported {len(products)} actual game offers; five cash offers use approved TEST prices only.')


if __name__ == '__main__':
    write_export()
