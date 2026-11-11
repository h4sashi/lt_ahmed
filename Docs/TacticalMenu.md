# Redesigned tactical menu

`Assets/Scenes/Game_Menu.unity` follows the supplied 1678 × 937 Outpost reference: white/yellow logo, wider main actions, compact profile/rank row, currency capsule, thin footer cards and the Outpost background. The existing UI objects, button identities and 3D submenu cameras are retained; their presentation uses the original grunge atlas as independent graphics. `NewMenuManager` now lives on its Canvas and adapts the new controls to `MenuSelect`'s existing events. Those event lists are preserved. The old home swipe carousel stays disabled while the redesigned home is active.

| Control | Behavior |
| --- | --- |
| New Game | Fade out, then call the existing Play handler to load the first enabled campaign mission. Equipment and unlocked missions are retained. |
| Continue | Fade out and restart the last entered available campaign mission. With no usable save, use the first enabled mission. |
| Featured mission | Deploy to the serialized Featured Mission Scene, currently PAPER TRAIL PROTOCOL, matching its artwork. |
| Missions | Open the existing mission selector, including completed missions and the first campaign mission for a fresh profile. |
| Character / squad shortcut / character card | Open the existing character selection, purchase and equip flow. |
| Three portrait buttons | Open the corresponding character preview. Locked characters remain locked until purchased through the existing shop flow. |
| Shop / shop card / bag shortcut | Open the existing weapon selector, purchases and equip controls. |
| Settings / gear shortcut | Open the existing volume and graphics controls. Save and Back use the existing settings exit/save event. |
| Challenges | Show a field-record brief using the existing completion flags. There is no separate challenge gameplay system in this project. |
| Operations / Escape | Return to the redesigned home; Escape on home presents an exit confirmation. |

Continue stores a scene name in `Campaign.ResumeScene` on campaign scene entry, independent of build-index changes. It resumes the mission from its beginning; it does not create an in-mission checkpoint system. Campaign resolution uses enabled scenes directly in `Assets/Scenes` whose names are uppercase, plus Voicebox Vale. The existing `Level_<buildIndex>` completion flags still drive mission replay. Game_Menu is enabled at the end of Build Settings so return-to-menu calls work in a build without shifting existing campaign indices or changing the current startup scene. Other scene enablement is unchanged.

The runtime layout fits landscape phones, 4:3 tablets and wider displays. Portrait uses a vertical ScrollRect below a fixed header rather than shrinking the entire screen into unreadable controls. Safe-area padding is applied to the menu. The Outpost background is a real RawImage in the scene, outside the safe frame, cropped to fill rather than stretched. Character and shop pages reveal their existing 3D previews; settings and credits keep the Outpost backdrop. Runtime wrappers preserve references to the original UI objects; they disappear when Play mode ends. The Canvas scales against a 2560 × 1440 landscape reference with height matching.

Menu entries fade and settle in a short stagger, pages crossfade, focus and presses have restrained scale/color feedback, and deployment fades to black. Transitions use unscaled time and reject competing navigation while a page change or load is in progress. Set **Canvas → New Menu Manager → Reduced Motion** to remove scale feedback and transition timing; **Transition Duration** adjusts page fades. Only the visible character, weapon or mission selector handles swipe input; swipes beginning over UI controls do not change the selection.

Run `python3 Tools/wire_tactical_menu.py --check` to validate the saved bindings, or `--apply` to repair them with a backup. Run `python3 Tools/align_menu_reference.py --check` to verify the reference styling, or `--apply` to restore it with a backup. Styling uses separate atlas graphics and live text, so buttons remain individually interactive and animated. Mission titles, equipped character, username and currency remain real data; the reference's Rank 1 / Recruit row is a starting presentation, since no rank progression system is connected. `Tools/build_grunge_menu.py` is an older independent layout generator and is not used by this integration.

## Validation

Prepare the shared isolated Unity fixture with `python3 Tools/prepare_player_controls_validation.py` if it does not already exist, then run `python3 Tools/prepare_menu_validation.py`. Launch Unity 6000.2.6f2 with `-batchmode -screen-width 1280 -screen-height 720 -projectPath /private/tmp/lt-ahmed-takedown-validation -executeMethod TacticalMenuValidation.Run -logFile /private/tmp/lt-ahmed-menu-validation.log`.

The menu fixture imports the actual scene's UI, serialized button callbacks, legacy UnityEvents, camera objects, selector data, scripts, fonts and sliced sprites. Character model and accessory references use empty geometry placeholders; world meshes, legacy Animator clips and external login/network services are excluded. Layout screenshots render the actual scene backdrop and atlas graphics. Dummy loadable campaign scenes exercise real scene-loading calls without importing entire levels. Tests restore the preferences they modify and do not change the open game's editor settings or Build Settings.

Checks cover resolved persistent bindings, pointer raycasts through decorative graphics, submenu visibility and returns, exclusive selector input, locked portrait previews, mission availability, empty-list arrow handling, settings persistence, modal input blocking, repeated clicks, unscaled transitions, reduced motion, actual campaign loading, and native layouts at 1678×937, 1280×720, 1920×1080, 2340×1080, 1024×768 and 900×1600. At the reference size, the logo, primary action, featured card and character card bounds are checked against the supplied image coordinates; every RawImage must deserialize with a texture and nonempty UV crop. Results are written to `/private/tmp/lt-ahmed-menu-result.txt`; screenshots use `/private/tmp/lt-ahmed-menu-*.png`. Actual device cutouts, touch feel, world-camera composition and external account services still need a device/full-scene playtest.
