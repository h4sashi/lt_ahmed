# Daily rewards

The separate [player XP integration](PlayerXP.md) uses a transactional entity ledger, a private read-only Player Data projection and classic `ExecuteCloudScript`. Its handler must be appended alongside the existing handlers when approved for deployment. It does not change the wallet, signup/daily amounts, or coin endpoints.

The Rewards tile in `Game_Menu` opens the imported panel. The player claims 20, 25, 30, 35, 40, 50 and 100 coins in order, then starts again at day 1. One reward is available per UTC calendar day. Missing days preserves progress. The completed day 7 remains visible until the next UTC reset. A new cloud wallet starts with the panel's 400 signup coins, initialized once per account.

The runtime uses the existing authenticated PlayFab session and its `title_player_account` entity. It does not create a second account or an anonymous identity. Signed-out players can view the panel but cannot claim. It shows loading, connection retry, available, upcoming, claimed, balance and reset countdown states. The badge on the home screen uses the same service. Local device time never authorizes a claim.

## Required PlayFab deployment

The repository changes and scene wiring are installed. The live title still needs the server code and write permissions below; no PlayFab admin connection is available in this workspace, so these have not been deployed or verified against a live account.

1. In the existing title's Game Manager, open **Automation → CloudScript**. Append [daily-rewards.js](../Backend/PlayFab/daily-rewards.js) to the current script without removing existing handlers. Upload it as a new revision and publish that revision as **Live**. The Unity client calls `ExecuteEntityCloudScript`, not `ExecuteFunction` or the classic client `ExecuteCloudScript` endpoint.
2. Restrict direct player writes to entity objects. Merge [player-object-write-deny.example.json](../Backend/PlayFab/player-object-write-deny.example.json) into the existing API access policy; preserve all other statements. Keep title/server access to `Object/GetObjects` and `Object/SetObjects`, and player access to `CloudScript/ExecuteEntityCloudScript`. If other systems require direct player object writes, use a profile policy that restricts the `LtAhmedEconomyV1` object instead. Verify the effective policy with a player token: directly changing or deleting that economy object must fail, while the CloudScript functions must succeed. This is required to protect balances and claim records.
3. Sign in through the existing login flow and open Rewards. Confirm the 400 starting balance, claim day 1, and verify 420 coins and a claimed day 1. Relaunch or use another device with that same account: it must show the same balance and refuse another claim that day. A second account must have its own progress. Test an actual UTC midnight boundary in a development title before release.

CloudScript uses PlayFab's entity object [optimistic concurrency API](https://learn.microsoft.com/en-us/rest/api/playfab/data/object/set-objects?view=playfab-rest). It stores balance and daily claim progress in the same `LtAhmedEconomyV1` object and commits with `ExpectedProfileVersion`; competing claims reload before retrying. This avoids a grant/progress split transaction. Request IDs retain receipts for the ten-minute retry window, including retries across midnight. There are at most 64 receipts in that window; additional mutations ask the player to wait rather than discarding a valid receipt. Daily grants never accept an amount, player ID, claimed day or clock from the client. The write policy uses the documented [API access policy format](https://learn.microsoft.com/en-us/gaming/playfab/live-service-management/gamemanager/api-access-page-doc).

## Wallet integration and scope

Signed-in `CurrencyManager` balances come from the same cloud object. Claims update the wallet through the existing currency-change event, so home, character and weapon screens refresh together. Character and weapon purchases now await `SpendPlayerCoins` confirmation before unlocking. Captured item indexes prevent changing the selection during a request from unlocking the wrong item. The old synchronous `TryPurchase` remains for unsigned/offline play; authenticated callers use `Purchase` instead.

Unsigned/offline play retains the existing local `PlayerPrefs["PlayerCurrency"]` wallet and its 3000 default. The login screen's Continue as Guest button now authenticates with PlayFab `LoginWithCustomID`, so that route uses the account cloud wallet and its 400 starting balance once connected. Local balances are not uploaded into a cloud account. Existing local balances and locally saved character/weapon ownership are not migrated by this change; existing players need an explicit server-side migration if their old balances should be retained. The project previously cleared every PlayerPrefs key in `PlayFabManager.Awake`; that testing reset has been removed.

Existing 25-coin cash pickups use `GrantGameplayCash` and the account wallet. A duplicate `AddCurrency` call in `Collectible` has been removed. Other pickup denominations need a server reward definition before enabling them for accounts. The cash handler accepts no grant amount, but pickup occurrence and shop item prices/ownership still follow the game's existing client-trusted gameplay model; this is not a complete anti-cheat economy or a cross-device inventory migration. For a competitive economy, validate gameplay events and catalog purchases on the server. Pending gameplay operations survive scene changes in the persistent service, but are not a durable queue across app termination. Daily reward claims remain deduplicated by the server calendar state after relaunch.

The retired Gley `Rewarder` component remains as a serialized compatibility shell and no longer grants local timer coins. `MainMenuGameBridge.ClaimReward` retains its existing scene binding and opens the new panel. The presentation-only `RewardSchedule.example.json` never grants coins.

## Unity installation and verification

The prefab is `Assets/LtAhmedDailyRewardsUI/Generated/LtAhmedDailyRewards.prefab`. Rebuild/reinstall with **Tools → Lt. Ahmed → Daily Rewards → Install in Game Menu**, with `Game_Menu` open outside Play mode. The builder uses the supplied layout JSON, sprites and shared Barlow fonts. It wires Main Menu/Back, fits the design inside the existing menu safe frame, and installs the page in the menu's transition/input hierarchy. The generated prefab contains no example balances or mock claim progress.

Backend checks:

```sh
node Tools/Tests/daily-rewards.test.cjs
```

Native Unity fixture (separate preferences, real reward scripts, sprites, fonts and PlayFab SDK, mocked network transport):

```sh
python3 Tools/prepare_daily_rewards_validation.py
/Applications/Unity/Hub/Editor/6000.2.6f2/Unity.app/Contents/MacOS/Unity \
  -batchmode -projectPath /private/tmp/lt-ahmed-rewards-validation \
  -executeMethod DailyRewardsValidation.Run \
  -logFile /private/tmp/lt-ahmed-rewards-unity.log
```

Results: `/private/tmp/lt-ahmed-rewards-result.txt`; rendered panels: `/private/tmp/lt-ahmed-rewards-available.png`, `-wide.png` and `-tablet.png`. The fixture isolates the panel from world and menu dependencies; actual account permissions and live service deployment require the PlayFab checks above.
