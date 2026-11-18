# Body investigation integration

The current implementation and setup are documented in
[GuardCoordination.md](GuardCoordination.md). It preserves fixed hearing targets,
reaction/travel timing, visual discovery, evidence memory, carrying and designated
storage, and adds scene-configurable coordinated confirmed searches.

The sound emitter remains `PlayerScript.CompleteAttack -> TriggerSound ->
Sounds.MakeSound -> IHear.RespondToSound`. Interesting and legacy Danger sounds
remain unconfirmed investigations. `BodyHidingSpot` keeps its authored
storage/removal anchors and completed paired-drop contract.

Keep the original `NPCcontroller.cs` component and MonoScript GUID. Most levels
now automatically use wider confirmed searches. An authored GuardAlertCoordinator
can select local or nearby-only behaviour and configure response budgets, markers,
search duration and post-search patrol policy.

Body-found HUD results and required scene/device playtests are in
[BodyDiscoveryFeedback.md](BodyDiscoveryFeedback.md). The later hearing reliability
fixes and their focused results are in [HearingTroubleshooting.md](HearingTroubleshooting.md). Existing local
regression suites and their historical results remain available separately.
