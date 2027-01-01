# CRYPTIC AIRFLOW (mission 18)

Built from the CRYPTIC AIRFLOW design document and its pictures. Scene: `Assets/Scenes/CRYPTIC AIRFLOW.unity`. The scene as it was before is kept unchanged as `CRYPTIC AIRFLOW (Original).unity`, outside the build list.

## How it plays

A container yard by the lagoon on a hazy harmattan morning, then the streets behind it.

The opening is a canoe ride with Taji. She gives the player a cord with six knots, one for each prisoner. During the level she speaks on the radio four times.

1. Read the yard register (28 seconds).
2. Take the seal cutters.
3. Switch off three seal alarm boxes (3 × 16 seconds).
4. Find the real seal among five. A copy snaps and calls a guard.
5. Open the container and search the cache (34 seconds). The game saves.
6. Lower the jetty chain with the winch (36 seconds).
7. Light the signal lamp at the end of the jetty (24 seconds).
8. Leave by the small gate. Taji shuts it behind the player, and the guards beat her to death on the other side of the bars. Her last words are for Rook.
9. Walk through the street to the bus.

The message in the yard is optional. There are 12 guards.

The register, the cutters, the alarm boxes, the winch and the lamp are not in the document. They were added to make the mission longer, as asked for VEIN VOYAGE.

## Measured on 1 January 2027, in the Unity editor

| What | Result |
|---|---|
| One clean pass by a script that knows the way | 7:03, plus about 1:41 of cutscenes |
| Time asked for in the document | 17 minutes, plus cutscenes |
| First clear by a person | not timed, needs a playtest |
| Story, retry and every step | 84 checks pass |
| Patrols, safe gaps, walls | 12 checks pass |
| Cutscenes as Ahmed, Kenji and Taji | 24 checks pass for each |
| The old scene is unchanged | yes |

## Different from the document

- The fog is a pale sand haze, as the document and its pictures ask, and not the grey `#4B4E55` used in the other levels.
- What guards see is drawn on the minimap and the large map, not on the ground.
- Taji in the opening, her radio calls, the cord and her death on screen were asked for on 1 January 2027. In the document her death is only heard on the radio.
- Played as Taji, Yaaz's model takes her place, with the name SOURCE.
- No civilians are placed. The document allows up to six.
- The mission is in the catalog but not released, and the scene is not switched on in the build list.

## Not tested

- A phone: frame rate, touch and readability.
- Missions other than this one.
