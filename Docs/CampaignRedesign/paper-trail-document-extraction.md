# Paper Trail document recovery and manual extraction

Changes remain local on `codex/cold-state-campaign-redesign`.

The GENESIS interaction now runs the existing reading presentation at the archive. A defined palm contact and folder edge grip keep the recovered document aligned during reach, lift, reading and lowering. The recovery presentation returns controls without moving the actual gameplay player. The original dialogue slots remain; the final commander line directs the player to the loading bay.

The extraction arrow's existing animation scales its root to approximately 100. Its old collider therefore grew to about 601 by 300.5 by 601 world units and could include the archive. The loading bay now has a separate stationary trigger, with the existing animated marker below a visual-only sizing child. The existing disabled legacy ArrowTrigger supplies green route guidance without running old completion events. The beacon and arrow become available after recovery. MissionFlow/GameManager still own completion and persistence; reaching the actual loading bay is required.

The recovery timing and rig are optional configuration in the existing mission components. Other scenes retain their previous default behavior. No floor plan, shared player controls, AI, NavMesh asset, campaign IDs or progression system was rebuilt. Editor authoring now waits for changed mission runtime scripts to compile before applying requests, avoiding stale preview code.

Validation: 142 native EditMode scene checks; 32 focused PlayMode checks using an isolated profile. The player remains in the archive after natural reading and repeated Skip, then traverses 133.3916 units through normal navigation with no Warp after collection. Largest measured frame movement is 0.74869 units. Completion occurs only at the fixed loading-bay trigger and saves one receipt. Interruption cancels recovery without success. Live rendering verifies the palm/grip attachment. Older unrelated corpse-carry regression limitations are outside this focused pass.

[Review native renders and validation](Evidence/paper-trail-production-revamp/artistic-acceptance/document-extraction/review.html).
