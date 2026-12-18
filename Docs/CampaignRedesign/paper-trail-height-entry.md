# Paper Trail Protocol 1 — sneaking approach and wall-height quick fix

Local and uncommitted on `codex/cold-state-campaign-redesign`.

- Restored the established `H2H_Stealth_WalkForward_rm.fbx` for the opening approach and traversal through the doorway. The short doorway slot uses the existing `Open Door Outwards.fbx`, fitted to its 1.25-second slot, with existing overlap blending and quick physical hinge timing retained.
- Raised 167 structural wall modules and their colliders by 60%, from 4.8 to 7.68 world units, keeping their bases on the floor. Added 19 upper door headers while retaining original doorway height and width.
- Raised the roof, ceilings and upper facade joins by 2.88 units and extended the lower facade pilasters. Existing furniture, layout and ground navigation footprints are preserved.
- Fresh Timeline graph calibration and 300 off-key skin samples passed: maximum boot-floor error 0.0061, maximum head height 2.8882. All 142 native scene checks passed, including route access, opening boot grounding, HUD setup and roof coverage. The preview validator now activates the cinematic actor before sampling and the roof-coverage check uses the actual roof elevation.

[Native before/after comparisons and opening poses](Evidence/paper-trail-production-revamp/artistic-acceptance/height-entry/review.html).

These checks and images use the Unity Editor. Actual animated takedown playback and its skybox framing still require in-game review. The earlier reception body-pickup limitation was not retested or changed in this quick fix. No shared camera, AI, carry or objective systems were modified. No commit, push or merge was performed.
