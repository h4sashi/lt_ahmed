# Offline Editor shop testing

Characters, takedowns and bundles are automatically available in Unity Editor Play Mode, including while signed out or offline. Select a character normally; equip takedowns in the mission loadout (the existing three-slot limit remains). Bundles display as owned and their characters/takedowns are available immediately.

`GameShop.EditorOfflineTesting` is guarded by `UNITY_EDITOR`. Normal and Development player builds use the existing prices and ownership rules. This access does not write purchase receipts, grant bonus coins, debit a wallet or require an account sync. Weapon and coin-pack offers retain their existing rules.

Run **Tools → Lt. Ahmed → Economy → Validate Offline Editor Access** outside Play Mode. Results are written to `Library/EditorOfflineShopValidation.txt`; equipment preferences are restored after validation.

Validation on 2026-12-21, Unity 6000.2.6f2: 73 native Editor checks passed across 11 characters, 3 takedown packs / 9 moves, and 3 bundles. Checks cover selection, spawning through `CharacterActivator`, saved equipment, gameplay takedown activation, offline purchase callbacks, bundle contents, invalid entries, unchanged balances/purchases and the existing pricing validator.

The current runtime scripts also compiled with the existing Android player references/defines, both with and without `DEVELOPMENT_BUILD`. Inspection of both compiled assemblies confirmed that the testing getter returns constant `false`. These are script-compilation checks, not packaged Android builds or device tests.
