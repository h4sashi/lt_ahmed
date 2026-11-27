#!/usr/bin/env python3
"""Build the existing isolated shop fixture and add takedown purchase checks."""
from pathlib import Path
import runpy
import shutil
ROOT = Path(__file__).resolve().parent.parent
runpy.run_path(str(ROOT / 'Tools/prepare_shop_debug_validation.py'))
PROJECT = Path('/private/tmp/lt-ahmed-shop-debug-validation')
for source in (ROOT / 'Assets/LtAhmedTakedownsUI/Runtime/TakedownShopCatalog.cs', ROOT / 'Assets/Scripts/PairedTakedown.cs'):
    for suffix in ('', '.meta'):
        shutil.copy2(str(source) + suffix, str(PROJECT / 'Assets/Scripts' / source.name) + suffix)
shutil.copy2(ROOT / 'Tools/TakedownShopPurchaseValidation.cs', PROJECT / 'Assets/Editor/TakedownShopPurchaseValidation.cs')
print('Prepared native takedown purchase checks with isolated preferences.')
