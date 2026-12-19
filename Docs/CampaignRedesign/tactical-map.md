# Shared tactical map

Tap the existing top-left minimap during gameplay, or press **M**, to open a translucent, north-up map. Tap a room label to read its existing wall/floor sign details. **Close**, **M**, or **Escape** returns to gameplay. Opening the map pauses the mission; cinematics and the existing pause menu cannot open it.

The floor plan comes from each mission's baked NavMesh. Cyan marks the player and heading; red marks living enemies; amber marks active objectives; green shows the available extraction route. The green LineRenderer uses a dedicated TacticalMap layer and is excluded from gameplay and cinematic cameras. All three rendering quality profiles include that layer for minimap rendering.

The shared MinimapFollow hook installs the overlay in all 30 existing mission scenes. Paper Trail additionally has eleven explicit room annotations, including Maintenance, Public, Director's Office, and Extraction. Other missions reuse their existing 3D text signs and objective/extraction locations; levels without room signs do not acquire invented room names. Future room names can be authored with TacticalMapArea.

The map takes a snapshot when opened, while gameplay is suspended. It does not add another scene-rendering camera. Closing restores the previous time scale; failure, retry, and scene changes clean up the overlay.

Validation and native Unity screenshots are in [Evidence/tactical-map](Evidence/tactical-map). Scene coverage checks are distinct from runtime tests; not every mission has been played individually.

Validation: 34 scene/asset checks and 25 targeted map runtime checks passed. The overall runtime fixture reports separate Boardroom StealthAbility/RampageAbility startup errors from missing UI button references; those ability systems were not changed. See the evidence validation summary for exact limits.
