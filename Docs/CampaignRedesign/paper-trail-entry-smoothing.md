# Paper Trail arrival animation smoothing

Local only on `codex/cold-state-campaign-redesign`; no commit, push or merge.

The arrival uses the in-place variant of the existing H2H stealth walk. A deterministic root-height curve smooths rapid support-foot correction changes while limiting displacement from the grounded calibration to 0.11 world units. The optional curve defaults empty in other scenes and does not alter player locomotion.

The existing outward door clip uses source seconds 0.4–3.2 at speed 1.4 rather than 3.28, with 0.35-second overlapping blends. Its authored foot IK remains enabled. The manual arm reach is disabled only for this arrival so it no longer fights the clip. The hinge clears before movement resumes at 8.15 seconds. The original 30-second duration, subtitles and gameplay handoff remain.

Native 60 Hz Editor sampling shows maximum head-height steps reduced from 3.95 to 2.08 cm in the approach and from 12.67 to 6.30 cm around the doorway. The door samples include intentional standing/crouching changes. Maximum boot-floor error across 780 off-key samples is 0.11861 world units. All 142 native scene checks pass. No new full PlayMode regression was run; final smoothness requires an in-game replay.

Current native pose captures refresh skin matrices per render. Earlier PNGs labeled before are retained only as diagnostics; use the bone samples for before/after motion measurements.

Review: [native renders and validation](Evidence/paper-trail-production-revamp/artistic-acceptance/entry-smoothing/review.html).
