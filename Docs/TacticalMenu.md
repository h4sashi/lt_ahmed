# Revamped main menu

`Assets/Scenes/Game_Menu.unity` uses the imported `LtAhmedMainMenuUI` presentation over the existing animated 3D scene. Its optional static background stays disabled. The original cameras, scenery, characters and Animator controllers are retained. `NewMenuManager` owns navigation, fades and modal input; the imported `MainMenuView` sends actions into that controller. Existing character selection, shop, missions and shared pause settings remain in place.

The generated prefab is `Assets/LtAhmedMainMenuUI/Generated/LtAhmedMainMenu.prefab`. **Tools → Lt. Ahmed → Main Menu UI → Install Revamped Home** installs and binds it once in the open Game_Menu scene. The builder updates a stable prefab path instead of creating numbered duplicates. `MainMenuGameBridge` mirrors the existing account display and wallet and uses the existing Gley reward timer and Rewarder. Unavailable account names fall back to LT. AHMED. The template rank remains Rank 1 / Recruit; sample XP is cleared. Only one feature has authored artwork, so unused carousel controls are hidden. Friends opens an availability notice because no friends system exists.

| Control | Behavior |
| --- | --- |
| New Game | Fade out, then call the existing Play handler to load the first enabled campaign mission. Equipment and unlocked missions are retained. |
| Continue | Fade out and restart the last entered available campaign mission. With no usable save, use the first enabled mission. |
| Featured mission | Deploy to the serialized Featured Mission Scene, currently PAPER TRAIL PROTOCOL, matching its artwork. |
| Missions | Open the existing mission selector, including completed missions and the first campaign mission for a fresh profile. |
| Character | Open the existing character selection, purchase and equip flow. |
| Shop / bag shortcut | Open the existing weapon selector, purchases and equip controls. |
| Settings / gear shortcut | Open the pause menu's Audio, Controls and Graphics panels. Changes save automatically; Main Menu or Escape returns Home. |
| Daily Reward | Claim through the existing timer and Rewarder; show the cooldown and update the wallet and notification badge. |
| Friends | Show an availability notice. |
| Challenges | Show a field-record brief using the existing completion flags. There is no separate challenge gameplay system in this project. |
| Operations / Escape | Return to the redesigned home; Escape on home presents an exit confirmation. |

Continue stores a scene name in `Campaign.ResumeScene` on campaign scene entry, independent of build-index changes. It resumes the mission from its beginning; it does not create an in-mission checkpoint system. Campaign resolution uses enabled scenes directly in `Assets/Scenes` whose names are uppercase, plus Voicebox Vale. The existing `Level_<buildIndex>` completion flags still drive mission replay. Game_Menu is enabled at the end of Build Settings so return-to-menu calls work in a build without shifting existing campaign indices or changing the current startup scene. Other scene enablement is unchanged.

The imported landscape composition scales proportionally inside the device safe area, preserving its spacing on phones, tablets and wider displays. Safe-area padding is applied once by the parent menu frame. Its graphics use the scene’s existing Canvas and GraphicRaycaster so input, dialogs and deployment fades share the established draw order. The retired home controls stay disabled. Character and shop pages continue to use their existing 3D previews. Returning Home restores the imported UI and the original animated background.

Menu entries fade and settle in a short stagger, pages crossfade, focus and presses have restrained scale/color feedback, and deployment fades to black. Transitions use unscaled time and reject competing navigation while a page change or load is in progress. Set **Canvas → New Menu Manager → Reduced Motion** to remove scale feedback and transition timing; **Transition Duration** adjusts page fades. Only the visible character, weapon or mission selector handles swipe input; swipes beginning over UI controls do not change the selection.

`Tools/wire_tactical_menu.py` and `Tools/align_menu_reference.py` describe the earlier Outpost layout. Do not use their `--apply` styling workflow to rebuild the imported home. The old objects remain as inactive compatibility references for the existing navigation controller.

## Validation

For the revamped menu in the open Game_Menu scene, create `Library/MainMenuRevamp/Validate.request` outside Play mode. The editor runner checks imported button bindings, wallet/profile data, static-background disablement, canvas ordering, safe-area ownership, each submenu and return, and modal pointer blocking. It saves `Home.png` and `Validation.txt` under `Library/MainMenuRevamp/`, then exits Play mode. It does not deploy to a mission or claim a reward from the real profile.

The fixture instructions below cover the earlier compatibility layout and shared settings.

The main menu settings are copied from `LtAhmedPauseMenu.prefab` by `Assets/Editor/MainMenuSettingsSetup.cs`, using the same sprites, fonts, mixer and preference keys as gameplay. The copied Back event targets `NewMenuManager.BackToOperations`. The retired sound and graphics components are disabled, and the legacy settings exit event is bypassed so its slider cannot overwrite the shared quality selection. `SettingsPreferences` and `ControlsPreferences` live on the active menu Canvas and apply saved values even before Settings opens. The settings layout fits inside the menu's existing safe frame.

For native checks in the open `Game_Menu` scene, create `Library/MainMenuSettings/Validate.request`. Results and Audio, Controls and Graphics screenshots are written to `Library/MainMenuSettings/`. The checks restore all preferences they change and exit Play mode when finished. The editor setup command is **Tools → Lt. Ahmed → Main Menu → Use Pause Settings**.

Prepare the shared isolated Unity fixture with `python3 Tools/prepare_player_controls_validation.py` if it does not already exist, then run `python3 Tools/prepare_menu_validation.py`. Launch Unity 6000.2.6f2 with `-batchmode -screen-width 1280 -screen-height 720 -projectPath /private/tmp/lt-ahmed-takedown-validation -executeMethod TacticalMenuValidation.Run -logFile /private/tmp/lt-ahmed-menu-validation.log`.

The menu fixture imports the actual scene's UI, serialized button callbacks, legacy UnityEvents, camera objects, selector data, scripts, fonts and sliced sprites. Character model and accessory references use empty geometry placeholders; world meshes, legacy Animator clips and external login/network services are excluded. Layout screenshots render the actual scene backdrop and atlas graphics. Dummy loadable campaign scenes exercise real scene-loading calls without importing entire levels. Tests restore the preferences they modify and do not change the open game's editor settings or Build Settings.

Checks cover resolved persistent bindings, pointer raycasts through decorative graphics, submenu visibility and returns, exclusive selector input, locked portrait previews, mission availability, empty-list arrow handling, settings persistence, modal input blocking, repeated clicks, unscaled transitions, reduced motion, actual campaign loading, and native layouts at 1678×937, 1280×720, 1920×1080, 2340×1080, 1024×768 and 900×1600. At the reference size, the logo, primary action, featured card and character card bounds are checked against the supplied image coordinates; every RawImage must deserialize with a texture and nonempty UV crop. Results are written to `/private/tmp/lt-ahmed-menu-result.txt`; screenshots use `/private/tmp/lt-ahmed-menu-*.png`. Actual device cutouts, touch feel, world-camera composition and external account services still need a device/full-scene playtest.
