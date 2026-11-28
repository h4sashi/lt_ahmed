#!/usr/bin/env python3
"""Prepare bundle wallet checks with isolated product preferences."""
from pathlib import Path
import runpy
import shutil
ROOT = Path(__file__).resolve().parent.parent
runpy.run_path(str(ROOT / 'Tools/prepare_takedown_shop_validation.py'))
PROJECT = Path('/private/tmp/lt-ahmed-shop-debug-validation')
for source in (ROOT / 'Assets/LtAhmedBundlesShowcaseUI/Runtime/BundleShopCatalog.cs', ROOT / 'Assets/Scripts/WeaponSelector.cs'):
    for suffix in ('', '.meta'):
        shutil.copy2(str(source) + suffix, str(PROJECT / 'Assets/Scripts' / source.name) + suffix)
for name in ('BundleShopPurchaseValidation',):
    shutil.copy2(ROOT / ('Tools/' + name + '.cs'), PROJECT / ('Assets/Editor/' + name + '.cs'))
(PROJECT / 'Assets/Editor/BundleShopAccountValidation.cs').unlink(missing_ok=True)
print('Prepared bundle purchase checks with isolated preferences.')
