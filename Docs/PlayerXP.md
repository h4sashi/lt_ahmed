# Player XP in PlayFab

The approved policy is **50 XP for Mission 1, increasing by 50 for each catalog mission number**, and **15 XP for every later successful replay**. The server decides whether the player has already received that mission's first-win reward. Failure, abandonment, scene entry, previews and editor validation earn no completion XP. Campaign unlocking remains independent of XP. No extra completion coins, detection bonuses or rank thresholds are introduced.

| Stable mission ID | First successful completion |
| --- | ---: |
| LTA_001 | 50 XP |
| LTA_002 | 100 XP |
| LTA_003 | 150 XP |
| LTA_004 | 200 XP |
| LTA_005 | 250 XP |
| LTA_006 | 300 XP |
| LTA_007 | 350 XP |
| LTA_008 | 400 XP |
| LTA_009 | 450 XP |
| LTA_010 | 500 XP |
| LTA_011 | 550 XP, reserved; currently disabled and cannot claim |
| LTA_012 | 600 XP |

The policy is explicitly configured by permanent ID in the first section of `Backend/PlayFab/player-xp.js`. Reordering Build Settings never changes a mission's reward. Re-enabling the disabled mission requires an approved catalog/build/server release change. Replay XP is 15 per successful attempt with no daily cap, cooldown or performance multiplier. The server's normal integer/storage limits still apply; errors retain pending rewards rather than fabricating a payout.

## Account data and authority

The existing signed-in **PlayFab ID** owns XP. The canonical record is the title-player entity object **`LtAhmedXPV1`**, schema 2. It holds total XP, a revision, first-reward mission markers and permanent per-installation sequence watermarks with the most recent receipt. XP, the first-win marker and the receipt commit together using `ExpectedProfileVersion`. A competing device reloads and retries the entire transaction on a version conflict.

For inspection alongside the player's other details, **private User Read Only Data** contains **`PlayerProgressionV1`**:

```json
{"schemaVersion":1,"playerId":"<authenticated PlayFab ID>","xp":50,"revision":2}
```

This is a display projection, not a second reward authority. A projection failure cannot lose a committed reward. Concurrent projection writes may temporarily lag the canonical balance; the next profile refresh repairs them. The game always fetches canonical XP through `GetPlayerXP`, never calculating rewards from the projection. A previous schema-1 read-only balance is imported once when the canonical object is first created, using the same optimistic transaction as awards. Invalid/future/foreign data blocks migration without resetting XP.

All handlers use **classic `Client/ExecuteCloudScript`** and authenticated `currentPlayerId`. The server resolves that player's title entity using `GetUserAccountInfo`; client player/entity IDs are ignored. The handlers are `GetPlayerXP`, compatibility `InitializePlayerXP`, and `ClaimMissionXP`. No client-supplied reward amount, replay flag or XP total is accepted. The client sends only its persisted operation/attempt identity and a stable mission ID; the server validates the release list and determines 50×mission-number versus 15 from its own first-win markers.

## Durable mission delivery

`GameManager` captures the authenticated player at actual mission entry. Guests, validation profiles and sign-in midway through a guest attempt remain ineligible. Only an authenticated result committed through the existing terminal authority gets `xpPolicyVersion=1` and that player ID. No older results are automatically paid retroactively. If a mission was completed locally before this policy, its next successful claim still receives the first-reward amount when the server has no first-win marker for it.

The campaign save transaction assigns `xpStreamId` and a monotonic `xpSequence` to the result **in the same atomic save as completion/unlocks**. The committed result itself is the durable pending reward. A crash after mission save but before sending therefore loses no pending request; a failed mission save sends nothing. Repeated terminal callbacks retain the original identity and create no additional sequence.

`PlayFabPlayerXPService` processes pending results in order for the matching account only. One request is active at a time with captured SDK credentials and a generation guard. It retries an uncertain response using the original stream, sequence, mission and attempt IDs. Server receipts are checked against the committed result and saved locally in `xpReceipts` before delivery is acknowledged. If that save fails or the application closes, retrying returns the same server receipt without another grant. Account changes invalidate callbacks and leave the original account's pending results for its next sign-in.

Server watermarks never expire and do not grow with the number of replays. The latest request returns its exact stored amount; older sequences are acknowledged as already processed without claiming a historical amount the compact ledger no longer retains. The UI marks that amount unavailable, rather than inventing zero or granting again. The local saved receipt normally retains the exact amount indefinitely. Watermark state grows with installations/local campaign profiles, not attempts. A restored campaign save that tries to reuse an already-consumed sequence for a different new attempt is rejected; preserve the data for recovery instead of resetting/reissuing the stream automatically.

This prevents duplicate delivery of normal client requests. **Gameplay success is still asserted by the client.** A modified client can forge new attempts/streams; the script is not an anti-cheat verifier. Changing a request's operation identity is not treated as an authenticated proof of another real playthrough. Trusted gameplay/session validation would require a separately designed backend. No cloud campaign save, trusted multiplayer authority or production anti-farming claim is made.

## Runtime presentation

The service starts automatically, survives scenes and loads the current account on login. `PlayFabManager.PlayerXP` is a nullable confirmed balance. Logout/account/session changes clear the displayed balance and protect against stale callbacks. The menu displays confirmed total XP or sign-in/loading/unavailable state. Rank percentage fill remains hidden because no thresholds exist.

Mission Complete shows pending/unavailable while delivery is unresolved, then the actual server-confirmed first-win/replay amount through the existing `UpdateRewards` API. Mission navigation can continue while XP waits; pending requests survive it. Coins stay unknown; this code never changes the wallet or re-awards pickups. Guests have no account XP and guest progress is never uploaded. Local campaign completions/unlocks remain account-separated files and **are not cloud synchronized** by this service.

Profile refresh runs every 60 seconds; transport errors retry after 15 seconds, with immediate focus/login refresh and reward wake-up after a committed success. Editor harness profiles suppress real account requests. Tests do not use production preferences or accounts.

## Deployment and live gates

**No CloudScript or live API policy has been uploaded or published, and no live account/device has been tested.**

1. Review and merge the complete updated `Backend/PlayFab/player-xp.js` into the title's legacy CloudScript, preserving daily rewards and other handlers. Replace the earlier XP initializer with this coordinated version, then publish the combined revision as Live through the approved deployment process. Do not publish this file alone over existing handlers.
2. Verify the title's existing `Object/SetObjects` deny policy prevents direct player writes to XP objects and permits title/server writes. See `Backend/PlayFab/player-object-write-deny.example.json`; do not replace unrelated policies. Verify entity object size/count quotas for the expected installation count, CloudScript/API bindings, API-call budget and load. These live settings have not been altered or validated here.
3. Use test accounts to verify new-profile creation, existing read-only XP migration, a real first win, replay, failure, relaunch, offline/pending delivery, account switching and duplicate/lost responses. Verify canonical and read-only projection values. Race two devices and ensure one first-win reward plus 15 for the other successful attempt. Simulate projection failure and recovery.
4. Exercise the real Mission Complete and menu UI on the supported layouts/devices. Pending XP must not hold up a saved mission's navigation or display an unconfirmed amount. Existing full campaign/gameplay gates remain open as recorded separately.

## Validation commands

```sh
node Tools/Tests/player-xp.test.cjs
node Tools/Tests/daily-rewards.test.cjs
python3 Tools/prepare_player_xp_validation.py
/Applications/Unity/Hub/Editor/6000.2.6f2/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics -projectPath /private/tmp/lt-ahmed-player-xp-validation \
  -executeMethod PlayerXPValidation.RunBatch \
  -logFile /private/tmp/lt-ahmed-xp-policy-unity.log
```

The isolated Unity fixture copies production account/progression/save code, injected transports, and the existing Newtonsoft DLL. It has no PlayFab SDK, credentials or production scenes. The report is `/private/tmp/lt-ahmed-player-xp-validation/player-xp-results.txt`. The same tests are available under **Tools > Lt. Ahmed > Player XP > Run isolated account tests**, writing `Logs/player-xp-validation.txt`. Campaign regression commands remain in `Docs/MissionProgression.md`. Exact executed results and unrun gates are recorded in `Docs/PlayerXP-validation.txt`.

PlayFab references: [authenticated CloudScript identity](https://learn.microsoft.com/en-us/rest/api/playfab/client/server-side-cloud-script/execute-cloud-script?view=playfab-rest), [server account/entity lookup](https://learn.microsoft.com/en-us/rest/api/playfab/server/account-management/get-user-account-info?view=playfab-rest), [optimistic object transactions](https://learn.microsoft.com/en-us/rest/api/playfab/data/object/set-objects?view=playfab-rest), [Player Data access modes](https://learn.microsoft.com/en-us/gaming/playfab/player-progression/player-data).
