# Mission design baseline audit

Native Unity 6000.2.6f2 | UTC 2026-12-08T18:14:19.5268150Z

Scenes inspected through OpenPreviewScene; no scene save or Play mode. Current release has 11 enabled missions. Keyboard is read-only, disabled benchmark. Historical reports are evidence only for their recorded revisions.

No separate master narrative handoff was located in repository documentation. Scene-authored briefing/dialogue below is the available narrative authority. Duration, tactile route choice, collision traversal, thermal/performance and full playthroughs are NOT RUN. Native captures show authored geometry, not gameplay completion.

## LTA_001 — PAPER TRAIL PROTOCOL 1

Scene: `Assets/Scenes/PAPER TRAIL PROTOCOL 1.unity` · GUID `2568688846f0e47fc9c9e8776e5aad33` · release=True · missing components=0

[Native before capture](MissionDesignCaptures/LTA_001-before.png)

Player entry: Ahmed @ (-24.31, -0.53, -93.90) active=True.

Authored objectives (required/optional status inferred only from bindings; legacy text has no optional metadata):

- `MissionObjective/M (1) @ (0.00, 0.00, 0.00) active=False`: Objective(1/2): Eliminate all enemy operatives. | timer=11 presenter=True
- `MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False`: Objective(2/2): Go back to exfil | timer=11 presenter=True

Guards and authored routes:

- Enemy/Insurgent (20) @ (-1.16, 0.00, -79.61) active=True → Waypoint Manager/Waypoint 5 @ (-7.88, 0.21, -88.84) active=True; Waypoint Manager/Waypoint 6 @ (-6.66, 0.21, -79.30) active=True; Waypoint Manager/Waypoint 7 @ (2.53, 0.21, -78.43) active=True
- Enemy/Insurgent (19) @ (4.80, 0.00, -102.90) active=True → Waypoint Manager/Waypoint 8 @ (5.14, 0.21, -89.01) active=True; Waypoint Manager/Waypoint 9 @ (11.97, 0.21, -89.53) active=True; Waypoint Manager/Waypoint 10 @ (15.28, 0.21, -96.23) active=True; Waypoint Manager/Waypoint 11 @ (6.47, 0.21, -104.11) active=True
- Enemy/Insurgent (18) @ (27.80, 0.00, -89.69) active=True → Waypoint Manager/Waypoint 12 @ (18.42, 0.21, -90.48) active=True; Waypoint Manager/Waypoint 13 @ (18.26, 0.21, -79.21) active=True; Waypoint Manager/Waypoint 14 @ (19.61, 0.21, -74.32) active=True; Waypoint Manager/Waypoint 15 @ (25.81, 0.21, -74.49) active=True
- Enemy/Insurgent (17) @ (34.70, 0.00, -95.17) active=True → Waypoint Manager/Waypoint 16 @ (30.03, 0.21, -89.54) active=True; Waypoint Manager/Waypoint 20 @ (36.71, 0.30, -93.73) active=True; Waypoint Manager/Waypoint 21 @ (42.78, 0.30, -97.83) active=True
- Enemy/Insurgent (22) @ (51.90, 0.00, -84.90) active=True → Waypoint Manager/Waypoint 29 @ (37.39, 0.34, -72.78) active=True; Waypoint Manager/Waypoint 30 @ (65.90, 0.30, -91.98) active=True
- Enemy/Insurgent (23) @ (55.60, 0.00, -114.45) active=True → Waypoint Manager/Waypoint 31 @ (65.84, 0.30, -107.89) active=True; Waypoint Manager/Waypoint 32 @ (52.74, 0.30, -110.88) active=True; Waypoint Manager/Waypoint 33 @ (53.41, 0.21, -132.58) active=True
- Enemy/Insurgent (24) @ (66.36, 0.00, -117.34) active=True → Waypoint Manager/Waypoint 34 @ (66.70, 0.30, -122.65) active=True; Waypoint Manager/Waypoint 35 @ (66.52, 0.21, -140.83) active=True
- Enemy/Insurgent (26) @ (74.10, 0.00, -135.12) active=True → Waypoint Manager/Waypoint 36 @ (57.40, 0.21, -151.86) active=True; Waypoint Manager/Waypoint 37 @ (76.25, 0.21, -144.94) active=True; Waypoint Manager/Waypoint 38 @ (72.87, 0.21, -133.54) active=True

Hiding spots: BodyHide @ (-32.62, 0.48, -95.95) active=True.

Extraction / reach triggers: -- Disabled Objects --/CustomScore/Hostage @ (223.05, 0.25, -63.76) active=False; MissionObjective/3D RightArrow @ (73.60, 2.00, -179.68) active=False.

Dialogue: MANAGERS/DialogueManager/Dialogue - Commander @ (360.00, 640.00, 0.00) active=True | {"name":"COMMANDER","sentences":["The enemy base is heavily guarded with high alert operatives. ","Your mission is to rid the island of all the opposition for our troops to head in and establish command."]}.

HUD: joystick=1, objective presenter=1, orbit=1, score=ScoreSystem @ (671.54, 1112.32, -0.96) active=True target=8.

NavMesh agents=10, colliders=1791. Baked route reachability, collider fit, two viable approaches and duration need dedicated path/play checks; not inferred from counts.

Serialized UnityEvents, including inactive objects:

- Ahmed/PauseCam @ (-19.09, 1.75, -94.37) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2
- Ahmed/PauseCam @ (-19.09, 1.75, -94.37) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MISSING.TriggerDialogue state=2
- Ahmed/missionSecCam @ (-22.46, 0.77, -96.67) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2
- Ahmed/missionSecCam @ (-22.46, 0.77, -96.67) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MISSING.TriggerDialogue state=2
- Ahmed/Health @ (-24.31, -0.53, -93.90) active=True | QuantityBhv._onTypeChanged.m_PersistentCalls.m_Calls -> Ahmed/Bar Canvas (World)/Health Bar (World).UpdateName state=1
- Ahmed/Health @ (-24.31, -0.53, -93.90) active=True | QuantityBhv._onAmountChanged.m_PersistentCalls.m_Calls -> Ahmed/Bar Canvas (World)/Health Bar (World).UpdateBar state=1
- Ahmed/Health @ (-24.31, -0.53, -93.90) active=True | QuantityBhv._onInvalidAmount.m_PersistentCalls.m_Calls -> Ahmed/Bar Canvas (World)/Health Bar (World).FlashBar state=1
- CANVASES/PauseCanvas/PauseMenu/Image/resumeButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Resume state=2
- CANVASES/PauseCanvas/PauseMenu/Image/restartButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Restart state=2
- CANVASES/PauseCanvas/PauseMenu/Image/soundButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Sound state=2
- CANVASES/PauseCanvas/PauseMenu/Image/mainMenuButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.MainMenu state=2
- CANVASES/MissionCompleteCanvas/MissionComplete/Image/BottomSection/restartButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Restart state=2
- CANVASES/MissionCompleteCanvas/MissionComplete/Image/BottomSection/nextButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.NextLevel state=2
- CANVASES/GamOverCanvas/GameOver/Image/BottomSection/restartButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Restart state=2
- CANVASES/GamOverCanvas/GameOver/Image/BottomSection/nextButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.MainMenu state=2
- CANVASES/Canvas/TopContainer/PauseButton @ (11.40, -33.60, -63.09) active=False | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Pause state=2
- CANVASES/Canvas/BottomContainer/switchCameraButton @ (11.40, -33.60, -63.09) active=False | Button.m_OnClick.m_PersistentCalls.m_Calls -> Ahmed.ExecuteZoom state=2
- CANVASES/TutorialCanvas/NextButton @ (11.40, -33.60, -63.09) active=False | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/TutorialManager.Next state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube @ (76.50, 10.92, -121.47) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Island_1.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (1) @ (21.74, 10.92, -98.47) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Island_1.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (2) @ (132.24, 10.92, -61.37) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Island_2.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (2) @ (132.24, 10.92, -61.37) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (3) @ (132.24, 10.92, -78.47) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Island_2.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (3) @ (132.24, 10.92, -78.47) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (4) @ (132.24, 10.92, -17.87) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Island_3.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (4) @ (132.24, 10.92, -17.87) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2
- CAMERA SYSTEM/Cameras/PrologueCam2 @ (-27.48, 7.37, -94.10) active=True | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- CAMERA SYSTEM/Cameras/PrologueCam2 @ (-27.48, 7.37, -94.10) active=True | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager/Dialogue - Commander.TriggerDialogue state=2
- CAMERA SYSTEM/Cameras/PrologueCam1 @ (9.90, 21.17, -77.30) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- CAMERA SYSTEM/Cameras/PrologueCam1 @ (9.90, 21.17, -77.30) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> PrologueCam2.SetActive state=2
- CAMERA SYSTEM/Cameras/PrologueCam1 @ (9.90, 21.17, -77.30) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager/Dialogue - Commander.TriggerDialogue state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> PrologueCam2.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Ahmed.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Ahmed.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> CustomScore.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> M (1).SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> DialogueManager.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> BottomContainer.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> MISSING.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> MISSING.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> ScoreSystem.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> switchCameraButton.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> TutorialManager.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> TutorialCanvas.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2
- MANAGERS/DialogueManager/DialogueCanvas/ContinueButton @ (360.00, 640.00, 0.00) active=False | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager.DisplayNextSentence state=2
- -- Disabled Objects --/CustomScore @ (259.71, 2.55, -85.28) active=False | CustomScore.finalTrigger.m_PersistentCalls.m_Calls -> M (2).SetActive state=2
- -- Disabled Objects --/CustomScore/Valebox (2) @ (259.71, 2.10, -85.28) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> MISSING.AddScore state=2
- -- Disabled Objects --/CustomScore/Valebox (2) @ (259.71, 2.10, -85.28) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Valebox (2).SetActive state=2
- -- Disabled Objects --/CustomScore/Valebox (2) @ (259.71, 2.10, -85.28) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> -- Disabled Objects --/CustomScore.AddScore state=2
- -- Disabled Objects --/CustomScore/Valebox (2) @ (259.71, 2.10, -85.28) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Valebox (2).SetActive state=2
- -- Disabled Objects --/CustomScore/Valebox @ (95.26, 2.10, -87.44) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> MISSING.AddScore state=2
- -- Disabled Objects --/CustomScore/Valebox @ (95.26, 2.10, -87.44) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Valebox.SetActive state=2
- -- Disabled Objects --/CustomScore/Valebox @ (95.26, 2.10, -87.44) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> -- Disabled Objects --/CustomScore.AddScore state=2
- -- Disabled Objects --/CustomScore/Valebox @ (95.26, 2.10, -87.44) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Valebox.SetActive state=2
- -- Disabled Objects --/CustomScore/Hostage @ (223.05, 0.25, -63.76) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2
- -- Disabled Objects --/CustomScore/Hostage @ (223.05, 0.25, -63.76) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> -- Disabled Objects --/CustomScore/Hostage.set_enabled state=2
- -- Disabled Objects --/CustomScore/Hostage @ (223.05, 0.25, -63.76) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2
- -- Disabled Objects --/CustomScore/Valebox (1) @ (180.67, 2.10, -86.12) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> MISSING.AddScore state=2
- -- Disabled Objects --/CustomScore/Valebox (1) @ (180.67, 2.10, -86.12) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Valebox (1).SetActive state=2
- -- Disabled Objects --/CustomScore/Valebox (1) @ (180.67, 2.10, -86.12) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> -- Disabled Objects --/CustomScore.AddScore state=2
- -- Disabled Objects --/CustomScore/Valebox (1) @ (180.67, 2.10, -86.12) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Valebox (1).SetActive state=2
- MissionObjective/M (1) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onComplete.m_PersistentCalls.m_Calls -> ScoreSystem.OnComplete state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> 3D RightArrow.SetActive state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> M (1).SetActive state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> Sounds (1).SetActive state=2
- MissionObjective/3D RightArrow @ (73.60, 2.00, -179.68) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Ahmed.set_enabled state=2
- MissionObjective/3D RightArrow @ (73.60, 2.00, -179.68) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Ahmed.set_enabled state=2
- MissionObjective/3D RightArrow @ (73.60, 2.00, -179.68) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2
- MissionObjective/3D RightArrow @ (73.60, 2.00, -179.68) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.MissionComplete state=2
- MissionObjective/3D RightArrow @ (73.60, 2.00, -179.68) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- MissionObjective/3D RightArrow @ (73.60, 2.00, -179.68) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Ahmed.set_enabled state=2
- MissionObjective/3D RightArrow @ (73.60, 2.00, -179.68) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MissionObjective/3D RightArrow.set_enabled state=2
- MissionObjective/3D RightArrow @ (73.60, 2.00, -179.68) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MissionObjective/3D RightArrow.set_enabled state=2
- MissionObjective/3D RightArrow @ (73.60, 2.00, -179.68) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- MissionObjective/3D RightArrow @ (73.60, 2.00, -179.68) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Canvas.SetActive state=2
- MissionObjective/3D RightArrow @ (73.60, 2.00, -179.68) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- MissionObjective/3D RightArrow @ (73.60, 2.00, -179.68) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> PlayerCamera2.SetActive state=2
- ScoreSystem @ (671.54, 1112.32, -0.96) active=True | ScoreSystem.eventTaskHandler.m_PersistentCalls.m_Calls -> M (2).SetActive state=2
- ScoreSystem @ (671.54, 1112.32, -0.96) active=True | ScoreSystem.eventTaskHandler.m_PersistentCalls.m_Calls -> M (1).SetActive state=2

## LTA_002 — GENESIS OF BREATH

Scene: `Assets/Scenes/GENESIS OF BREATH.unity` · GUID `99c9720ab356a0642a771bea13969a05` · release=True · missing components=0

[Native before capture](MissionDesignCaptures/LTA_002-before.png)

Player entry: Player @ (-2.18, -0.43, 14.07) active=True.

Authored objectives (required/optional status inferred only from bindings; legacy text has no optional metadata):

- `MissionObjective/M (1) @ (0.00, 0.00, 0.00) active=False`: Objective(1/2): Eliminate all enemies  | timer=11 presenter=True
- `MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False`: Objective(2/2): Go back to exfil | timer=11 presenter=True

Guards and authored routes:

- Enemy/Insurgent @ (3.46, 0.29, -47.31) active=True → WPManager/Cube (11) @ (6.17, 0.81, -46.58) active=True; WPManager/Cube (12) @ (14.32, 0.81, -47.01) active=True; WPManager/Cube (13) @ (-9.20, 0.81, -53.59) active=True; WPManager/Cube (14) @ (17.89, 0.81, -53.59) active=True
- Enemy/Insurgent (1) @ (3.46, 0.29, -63.70) active=True → WPManager/Cube (15) @ (17.89, 0.81, -57.05) active=True; WPManager/Cube (16) @ (2.23, 0.81, -57.05) active=True; WPManager/Cube (17) @ (-8.27, 0.81, -57.05) active=True; WPManager/Cube (18) @ (-8.27, 0.81, -64.79) active=True; WPManager/Cube (19) @ (8.13, 0.81, -64.79) active=True; WPManager/Cube (20) @ (22.03, 0.81, -64.79) active=True
- Enemy/Insurgent (2) @ (20.18, 0.29, -63.70) active=True → WPManager/Cube (8) @ (17.11, 0.81, -28.85) active=True; WPManager/Cube (9) @ (12.53, 0.81, -38.94) active=True; WPManager/Cube (10) @ (17.97, 0.81, -45.37) active=True
- Enemy/Insurgent (3) @ (11.48, 0.29, -23.90) active=True → WPManager/Cube @ (5.53, 0.81, -8.49) active=True; WPManager/Cube (1) @ (-3.17, 0.81, -2.39) active=True; WPManager/Cube (2) @ (-5.97, 0.81, -10.99) active=True; WPManager/Cube (3) @ (2.63, 0.81, -19.19) active=True
- Enemy/Insurgent (4) @ (-7.82, 0.29, -55.10) active=True → WPManager/Cube (21) @ (22.03, 0.81, -70.39) active=True; WPManager/Cube (22) @ (7.23, 0.81, -68.49) active=True; WPManager/Cube (23) @ (-8.87, 0.81, -72.69) active=True; WPManager/Cube (24) @ (17.33, 0.81, -75.69) active=True
- Enemy/Insurgent (5) @ (-7.82, 0.29, -32.80) active=True → WPManager/Cube (4) @ (-2.25, 0.81, -28.82) active=True; WPManager/Cube (5) @ (10.63, 0.81, -23.29) active=True; WPManager/Cube (6) @ (10.63, 0.81, -32.98) active=True; WPManager/Cube (7) @ (8.09, 0.81, -40.17) active=True

Hiding spots: .

Extraction / reach triggers: MissionObjective/3D RightArrow @ (-3.58, 1.49, 12.07) active=False.

Dialogue: Manager/DialogueManager/Dialogue - Commander @ (360.00, 640.00, 0.00) active=True | {"name":"COMMANDER","sentences":["Lt. Ahmed, I am Commander Cookey, Chief of Operations. I'll be overseeing your Ops.","Your mission is to eliminate the terrorist target in this location."]}.

HUD: joystick=1, objective presenter=1, orbit=1, score=ScoreSystem @ (671.54, 1112.32, -0.96) active=False target=6.

NavMesh agents=7, colliders=136. Baked route reachability, collider fit, two viable approaches and duration need dedicated path/play checks; not inferred from counts.

Serialized UnityEvents, including inactive objects:

- Player/PauseCam @ (-2.65, 1.85, 8.85) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2
- Player/PauseCam @ (-2.65, 1.85, 8.85) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MISSING.TriggerDialogue state=2
- Player/missionSecCam @ (-4.95, 0.87, 12.22) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2
- Player/missionSecCam @ (-4.95, 0.87, 12.22) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MISSING.TriggerDialogue state=2
- Player/Health @ (-2.18, -0.43, 14.07) active=True | QuantityBhv._onTypeChanged.m_PersistentCalls.m_Calls -> Player/Bar Canvas (World)/Health Bar (World).UpdateName state=1
- Player/Health @ (-2.18, -0.43, 14.07) active=True | QuantityBhv._onAmountChanged.m_PersistentCalls.m_Calls -> Player/Bar Canvas (World)/Health Bar (World).UpdateBar state=1
- Player/Health @ (-2.18, -0.43, 14.07) active=True | QuantityBhv._onInvalidAmount.m_PersistentCalls.m_Calls -> Player/Bar Canvas (World)/Health Bar (World).FlashBar state=1
- CameraTriggerParent/CameraTriggers @ (-7.66, 0.49, -45.37) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CameraTriggerParent/CameraTriggers @ (-7.66, 0.49, -45.37) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> HouseCam1.SetActive state=2
- CameraTriggerParent/CameraTriggers @ (-7.66, 0.49, -45.37) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CameraTriggerParent/CameraTriggers @ (-7.66, 0.49, -45.37) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> HouseCam1.SetActive state=2
- CameraTriggerParent/CameraTriggers @ (26.11, 0.00, -28.02) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CameraTriggerParent/CameraTriggers @ (26.11, 0.00, -28.02) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> HouseCam1 (1).SetActive state=2
- CameraTriggerParent/CameraTriggers @ (26.11, 0.00, -28.02) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> HouseCam1 (1).SetActive state=2
- CameraTriggerParent/CameraTriggers @ (26.11, 0.00, -28.02) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CameraTriggerParent/CameraTriggers @ (3.26, 0.00, -77.28) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CameraTriggerParent/CameraTriggers @ (3.26, 0.00, -77.28) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> UncompleteBuildingCam.SetActive state=2
- CameraTriggerParent/CameraTriggers @ (3.26, 0.00, -77.28) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CameraTriggerParent/CameraTriggers @ (3.26, 0.00, -77.28) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> UncompleteBuildingCam.SetActive state=2
- CameraTriggerParent/CameraTriggers  @ (27.04, 0.00, -45.47) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CameraTriggerParent/CameraTriggers  @ (27.04, 0.00, -45.47) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> BatchaCam.SetActive state=2
- CameraTriggerParent/CameraTriggers  @ (27.04, 0.00, -45.47) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CameraTriggerParent/CameraTriggers  @ (27.04, 0.00, -45.47) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> BatchaCam.SetActive state=2
- CameraTriggerParent/CameraTriggers  (1) @ (28.53, 0.00, -63.03) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CameraTriggerParent/CameraTriggers  (1) @ (28.53, 0.00, -63.03) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> BatchaCam (1).SetActive state=2
- CameraTriggerParent/CameraTriggers  (1) @ (28.53, 0.00, -63.03) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CameraTriggerParent/CameraTriggers  (1) @ (28.53, 0.00, -63.03) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> BatchaCam (1).SetActive state=2
- CameraTriggerParent/CameraTriggers  (2) @ (21.70, 0.00, -83.06) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CameraTriggerParent/CameraTriggers  (2) @ (21.70, 0.00, -83.06) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> BatchaCam (2).SetActive state=2
- CameraTriggerParent/CameraTriggers  (2) @ (21.70, 0.00, -83.06) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CameraTriggerParent/CameraTriggers  (2) @ (21.70, 0.00, -83.06) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> BatchaCam (2).SetActive state=2
- Cameras/PrologueCam1 @ (-2.18, 14.47, 26.47) active=True | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- Cameras/PrologueCam1 @ (-2.18, 14.47, 26.47) active=True | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> PrologueCam2.SetActive state=2
- Cameras/PrologueCam1 @ (-2.18, 14.47, 26.47) active=True | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> Manager/DialogueManager/Dialogue - Commander.TriggerDialogue state=2
- ScoreSystem @ (671.54, 1112.32, -0.96) active=False | ScoreSystem.eventTaskHandler.m_PersistentCalls.m_Calls -> M (2).SetActive state=2
- ScoreSystem @ (671.54, 1112.32, -0.96) active=False | ScoreSystem.eventTaskHandler.m_PersistentCalls.m_Calls -> M (1).SetActive state=2
- Manager/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Enemy.SetActive state=2
- Manager/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- Manager/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> PrologueCam2.SetActive state=2
- Manager/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> PrologueCam1.SetActive state=2
- Manager/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- Manager/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Chopper.set_enabled state=2
- Manager/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- Manager/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> ScoreSystem.SetActive state=2
- Manager/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> DialogueManager.SetActive state=2
- Manager/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> M (1).SetActive state=2
- Manager/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Sounds.SetActive state=2
- Manager/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> switchCameraButton.SetActive state=2
- Manager/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- Manager/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Bar Canvas (World).SetActive state=2
- Manager/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> BottomContainer.SetActive state=2
- Manager/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- Manager/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- Manager/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- Manager/DialogueManager/DialogueCanvas/ContinueButton @ (360.00, 640.00, 0.00) active=False | Button.m_OnClick.m_PersistentCalls.m_Calls -> Manager/DialogueManager.DisplayNextSentence state=2
- MissionObjective/M (1) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onComplete.m_PersistentCalls.m_Calls -> ScoreSystem.OnComplete state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> 3D RightArrow.SetActive state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> WindFX.SetActive state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> Chopper_Exfil.SetActive state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> Sounds.SetActive state=2
- MissionObjective/3D RightArrow @ (-3.58, 1.49, 12.07) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> missionSecCam.SetActive state=2
- MissionObjective/3D RightArrow @ (-3.58, 1.49, 12.07) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> TopContainer.SetActive state=2
- MissionObjective/3D RightArrow @ (-3.58, 1.49, 12.07) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- MissionObjective/3D RightArrow @ (-3.58, 1.49, 12.07) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- MissionObjective/3D RightArrow @ (-3.58, 1.49, 12.07) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Manager/GameManager.MissionComplete state=2
- MissionObjective/3D RightArrow @ (-3.58, 1.49, 12.07) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> 3D RightArrow.SetActive state=2
- MissionObjective/3D RightArrow @ (-3.58, 1.49, 12.07) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow @ (-3.58, 1.49, 12.07) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow @ (-3.58, 1.49, 12.07) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- PauseCanvas/PauseMenu/Image/resumeButton @ (0.00, 0.00, 0.00) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> Manager/GameManager.Resume state=2
- PauseCanvas/PauseMenu/Image/restartButton @ (0.00, 0.00, 0.00) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> Manager/GameManager.Restart state=2
- PauseCanvas/PauseMenu/Image/soundButton @ (0.00, 0.00, 0.00) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> Manager/GameManager.Sound state=2
- PauseCanvas/PauseMenu/Image/mainMenuButton @ (0.00, 0.00, 0.00) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> Manager/GameManager.MainMenu state=2
- GamOverCanvas/GameOver/Image/BottomSection/restartButton @ (0.00, 0.00, 0.00) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> Manager/GameManager.Restart state=2
- GamOverCanvas/GameOver/Image/BottomSection/menuButton @ (0.00, 0.00, 0.00) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> Manager/GameManager.MainMenu state=2
- MissionCompleteCanvas/MissionComplete/Image/BottomSection/restartButton @ (0.00, 0.00, 0.00) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> Manager/GameManager.Restart state=2
- MissionCompleteCanvas/MissionComplete/Image/BottomSection/nextButton @ (0.00, 0.00, 0.00) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> Manager/GameManager.NextLevel state=2
- Canvas/TopContainer/PauseButton @ (0.00, 0.00, 0.00) active=False | Button.m_OnClick.m_PersistentCalls.m_Calls -> Manager/GameManager.Pause state=2
- Canvas/BottomContainer/switchCameraButton @ (0.00, 0.00, 0.00) active=False | Button.m_OnClick.m_PersistentCalls.m_Calls -> Player.ExecuteZoom state=2

## LTA_003 — WINDPIPE SURREAL

Scene: `Assets/Scenes/WINDPIPE SURREAL.unity` · GUID `f9674e921beb143cf868f3fedbda8925` · release=True · missing components=0

[Native before capture](MissionDesignCaptures/LTA_003-before.png)

Player entry: Player @ (9.90, -0.43, -93.40) active=True.

Authored objectives (required/optional status inferred only from bindings; legacy text has no optional metadata):

- `MissionObjective/M (1) @ (0.00, 0.00, 0.00) active=False`: Objective(1/2): Eliminate all enemies  | timer=11 presenter=True
- `MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False`: Objective(2/2): Go back to exfil | timer=11 presenter=True

Guards and authored routes:

- Enemy/Insurgent @ (8.68, 0.29, -10.10) active=False → WaypointContainer/WPM (1)/wp @ (-12.21, 0.00, 0.00) active=True; WaypointContainer/WPM (1)/wp (1) @ (-2.13, 0.00, -5.80) active=True; WaypointContainer/WPM (1)/wp (2) @ (4.40, 0.00, -5.80) active=True
- Enemy/Insurgent (1) @ (-2.82, 0.29, -23.40) active=False → WaypointContainer/WPM (2)/wp @ (-14.11, 0.00, -21.10) active=True; WaypointContainer/WPM (2)/wp (1) @ (-4.03, 0.00, -26.90) active=True
- Enemy/Insurgent (2) @ (13.28, 0.29, -26.20) active=False → WaypointContainer/WPM (2)/wp (2) @ (12.00, 0.00, -26.90) active=True; WaypointContainer/WPM (2)/wp (3) @ (14.60, 0.00, -21.20) active=True
- Enemy/Insurgent (3) @ (11.48, 0.29, -46.80) active=False → WaypointContainer/WPM (3)/wp @ (-14.11, 0.00, -50.90) active=True; WaypointContainer/WPM (3)/wp (1) @ (-4.03, 0.00, -56.70) active=True; WaypointContainer/WPM (3)/wp (3) @ (14.60, 0.00, -44.30) active=True
- Enemy/Insurgent (4) @ (-7.82, 0.29, -55.10) active=False → WaypointContainer/WPM (3)/wp (2) @ (25.70, 0.00, -56.70) active=True; WaypointContainer/WPM (3)/wp (4) @ (33.10, 0.00, -50.10) active=True; WaypointContainer/WPM (3)/wp (5) @ (33.10, 0.00, -50.10) active=True
- Enemy/Insurgent (5) @ (-7.82, 0.29, -67.30) active=False → WaypointContainer/WPM (4)/wp @ (-14.11, 0.00, -77.50) active=True; WaypointContainer/WPM (4)/wp (1) @ (-4.03, 0.00, -83.30) active=True; WaypointContainer/WPM (4)/wp (2) @ (10.00, 0.00, -83.30) active=True; WaypointContainer/WPM (4)/wp (3) @ (14.60, 0.00, -70.90) active=True
- Enemy/Insurgent (6) @ (-7.82, 0.29, -67.30) active=False → WaypointContainer/WPM (4)/wp (4) @ (33.10, 0.00, -76.70) active=True; WaypointContainer/WPM (4)/wp (5) @ (33.10, 0.00, -60.20) active=True; WaypointContainer/WPM (4)/wp (6) @ (9.20, 0.00, -64.20) active=True; WaypointContainer/WPM (4)/wp (7) @ (19.30, 0.00, -83.80) active=True
- Enemy/Insurgent (7) @ (-5.03, 0.29, -80.76) active=False → WaypointContainer/WPM (4)/wp @ (-14.11, 0.00, -77.50) active=True; WaypointContainer/WPM (4)/wp (1) @ (-4.03, 0.00, -83.30) active=True; WaypointContainer/WPM (4)/wp (2) @ (10.00, 0.00, -83.30) active=True; WaypointContainer/WPM (4)/wp (3) @ (14.60, 0.00, -70.90) active=True
- Enemy/Insurgent (8) @ (42.38, 0.29, -56.00) active=False → WaypointContainer/WPM (5)/wp @ (39.09, 0.00, -53.50) active=True; WaypointContainer/WPM (5)/wp (1) @ (39.80, 0.00, -59.30) active=True; WaypointContainer/WPM (5)/wp (2) @ (65.30, 0.00, -59.30) active=True; WaypointContainer/WPM (5)/wp (3) @ (59.70, 0.00, -51.17) active=True
- Enemy/Insurgent (9) @ (64.78, 0.29, -63.50) active=False → WaypointContainer/WPM (6)/wp @ (66.19, 0.00, -53.50) active=True; WaypointContainer/WPM (6)/wp (1) @ (68.60, 0.00, -63.32) active=True; WaypointContainer/WPM (6)/wp (2) @ (77.90, 0.00, -67.40) active=True; WaypointContainer/WPM (6)/wp (3) @ (76.29, 0.00, -45.67) active=True
- Enemy/Insurgent (10) @ (84.88, 0.29, -63.50) active=False → WaypointContainer/WPM (7)/wp @ (78.70, 0.00, -44.18) active=True; WaypointContainer/WPM (7)/wp (1) @ (80.41, 0.00, -67.60) active=True; WaypointContainer/WPM (7)/wp (2) @ (86.61, 0.00, -65.40) active=True
- Enemy/Insurgent (11) @ (84.88, 0.29, -47.30) active=False → WaypointContainer/WPM (7)/wp (3) @ (89.22, 0.00, -54.19) active=True; WaypointContainer/WPM (7)/wp (4) @ (86.41, 0.00, -46.40) active=True
- Enemy/Insurgent (12) @ (95.88, 0.29, -62.50) active=False → WaypointContainer/WPM (8)/wp @ (94.44, 0.00, -42.29) active=True; WaypointContainer/WPM (8)/wp (1) @ (96.15, 0.00, -65.71) active=True; WaypointContainer/WPM (8)/wp (2) @ (102.35, 0.00, -66.21) active=True; WaypointContainer/WPM (8)/wp (3) @ (104.96, 0.00, -52.30) active=True; WaypointContainer/WPM (8)/wp (4) @ (102.15, 0.00, -44.51) active=True
- Enemy/Insurgent (13) @ (95.88, 0.29, -47.30) active=False → WaypointContainer/WPM (8)/wp @ (94.44, 0.00, -42.29) active=True; WaypointContainer/WPM (8)/wp (1) @ (96.15, 0.00, -65.71) active=True; WaypointContainer/WPM (8)/wp (2) @ (102.35, 0.00, -66.21) active=True; WaypointContainer/WPM (8)/wp (3) @ (104.96, 0.00, -52.30) active=True; WaypointContainer/WPM (8)/wp (4) @ (102.15, 0.00, -44.51) active=True
- Enemy/Insurgent (14) @ (119.28, 0.29, -47.30) active=False → WaypointContainer/WPM (9)/wp @ (112.59, 0.00, -40.28) active=True; WaypointContainer/WPM (9)/wp (1) @ (114.30, 0.00, -63.70) active=True; WaypointContainer/WPM (9)/wp (2) @ (120.50, 0.00, -64.20) active=True; WaypointContainer/WPM (9)/wp (3) @ (123.11, 0.00, -50.29) active=True; WaypointContainer/WPM (9)/wp (4) @ (120.30, 0.00, -42.50) active=True

Hiding spots: .

Extraction / reach triggers: MissionObjective/3D RightArrow @ (-6.26, 1.50, -94.82) active=False.

Dialogue: MANAGERS/DialogueManager/Dialogue - Commander @ (360.00, 640.00, 0.00) active=True | {"name":"","sentences":["Lieutenant, your country thanks you for your service in eliminating the terrorists on the island. ","We are yet faced with another challenge of terrorism on this island. The inhabitants of the island have flee","due to the raid carried out by the terrorists. Your mission is to clear out all terrorist activities on the island."]}.

HUD: joystick=1, objective presenter=1, orbit=1, score=ScoreSystem @ (671.54, 1112.32, -0.96) active=False target=15.

NavMesh agents=16, colliders=257. Baked route reachability, collider fit, two viable approaches and duration need dedicated path/play checks; not inferred from counts.

Serialized UnityEvents, including inactive objects:

- Player/PauseCam @ (4.88, 1.85, -91.89) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- Player/PauseCam @ (4.88, 1.85, -91.89) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager/Dialogue - Commander.TriggerDialogue state=2
- Player/missionSecCam @ (8.05, 6.16, -93.44) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- Player/missionSecCam @ (8.05, 6.16, -93.44) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager/Dialogue - Commander.TriggerDialogue state=2
- Player/Health @ (9.90, -0.43, -93.40) active=True | QuantityBhv._onTypeChanged.m_PersistentCalls.m_Calls -> Player/Bar Canvas (World)/Health Bar (World).UpdateName state=1
- Player/Health @ (9.90, -0.43, -93.40) active=True | QuantityBhv._onAmountChanged.m_PersistentCalls.m_Calls -> Player/Bar Canvas (World)/Health Bar (World).UpdateBar state=1
- Player/Health @ (9.90, -0.43, -93.40) active=True | QuantityBhv._onInvalidAmount.m_PersistentCalls.m_Calls -> Player/Bar Canvas (World)/Health Bar (World).FlashBar state=1
- ScoreSystem @ (671.54, 1112.32, -0.96) active=False | ScoreSystem.eventTaskHandler.m_PersistentCalls.m_Calls -> M (2).SetActive state=2
- ScoreSystem @ (671.54, 1112.32, -0.96) active=False | ScoreSystem.eventTaskHandler.m_PersistentCalls.m_Calls -> M (1).SetActive state=2
- CANVASES/PauseCanvas/PauseMenu/Image/resumeButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Resume state=2
- CANVASES/PauseCanvas/PauseMenu/Image/restartButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Restart state=2
- CANVASES/PauseCanvas/PauseMenu/Image/soundButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Sound state=2
- CANVASES/PauseCanvas/PauseMenu/Image/mainMenuButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.MainMenu state=2
- CANVASES/MissionCompleteCanvas/MissionComplete/Image/BottomSection/restartButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Restart state=2
- CANVASES/MissionCompleteCanvas/MissionComplete/Image/BottomSection/nextButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.NextLevel state=2
- CANVASES/GamOverCanvas/GameOver/Image/BottomSection/restartButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Restart state=2
- CANVASES/GamOverCanvas/GameOver/Image/BottomSection/nextButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.MainMenu state=2
- CANVASES/Canvas/TopContainer/PauseButton @ (11.40, -33.60, -63.09) active=False | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Pause state=2
- CANVASES/Canvas/BottomContainer/switchCameraButton @ (11.40, -33.60, -63.09) active=False | Button.m_OnClick.m_PersistentCalls.m_Calls -> Player.ExecuteZoom state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Enemy.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> PrologueCam2.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> ScoreSystem.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> M (1).SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> switchCameraButton.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> DialogueManager.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> BottomContainer.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Bar Canvas (World).SetActive state=2
- MANAGERS/DialogueManager/DialogueCanvas/ContinueButton @ (360.00, 640.00, 0.00) active=False | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager.DisplayNextSentence state=2
- MissionObjective/M (1) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onComplete.m_PersistentCalls.m_Calls -> ScoreSystem.OnComplete state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> 3D RightArrow.SetActive state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> WindFX.SetActive state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> Chopper_Exfil.SetActive state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> Sounds (1).SetActive state=2
- MissionObjective/3D RightArrow @ (-6.26, 1.50, -94.82) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow @ (-6.26, 1.50, -94.82) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow @ (-6.26, 1.50, -94.82) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> missionSecCam.SetActive state=2
- MissionObjective/3D RightArrow @ (-6.26, 1.50, -94.82) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.MissionComplete state=2
- MissionObjective/3D RightArrow @ (-6.26, 1.50, -94.82) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- MissionObjective/3D RightArrow @ (-6.26, 1.50, -94.82) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow @ (-6.26, 1.50, -94.82) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MissionObjective/3D RightArrow.set_enabled state=2
- MissionObjective/3D RightArrow @ (-6.26, 1.50, -94.82) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MissionObjective/3D RightArrow.set_enabled state=2
- MissionObjective/3D RightArrow @ (-6.26, 1.50, -94.82) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- MissionObjective/3D RightArrow @ (-6.26, 1.50, -94.82) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Canvas.SetActive state=2
- MissionObjective/3D RightArrow @ (-6.26, 1.50, -94.82) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers @ (16.02, 0.49, 0.30) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers @ (16.02, 0.49, 0.30) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> HouseCam1.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers @ (16.02, 0.49, 0.30) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers @ (16.02, 0.49, 0.30) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> HouseCam1.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers @ (17.10, 0.00, -20.68) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers @ (17.10, 0.00, -20.68) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> HouseCam1 (1).SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers @ (17.10, 0.00, -20.68) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> HouseCam1 (1).SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers @ (17.10, 0.00, -20.68) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers @ (9.02, 0.00, -71.57) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers @ (9.02, 0.00, -71.57) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> UncompleteBuildingCam.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers @ (9.02, 0.00, -71.57) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers @ (9.02, 0.00, -71.57) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> UncompleteBuildingCam.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers  @ (41.31, 0.00, -65.74) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers  @ (41.31, 0.00, -65.74) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> BatchaCam.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers  @ (41.31, 0.00, -65.74) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers  @ (41.31, 0.00, -65.74) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> BatchaCam.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers  (1) @ (52.89, 0.00, -53.20) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers  (1) @ (52.89, 0.00, -53.20) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> BatchaCam (1).SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers  (1) @ (52.89, 0.00, -53.20) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers  (1) @ (52.89, 0.00, -53.20) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> BatchaCam (1).SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers  (2) @ (-8.36, 0.00, -18.48) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers  (2) @ (-8.36, 0.00, -18.48) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> BatchaCam (2).SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers  (2) @ (-8.36, 0.00, -18.48) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers  (2) @ (-8.36, 0.00, -18.48) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> BatchaCam (2).SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers (1) @ (22.25, 0.49, -24.39) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers (1) @ (22.25, 0.49, -24.39) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> HouseCam1 (3).SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers (1) @ (22.25, 0.49, -24.39) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> HouseCam1 (1).SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers (1) @ (22.25, 0.49, -24.39) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers (1) @ (22.25, 0.49, -24.39) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> HouseCam1 (3).SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers (1) @ (22.25, 0.49, -24.39) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> HouseCam1 (1).SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers  (3) @ (86.50, 1.59, -71.29) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers  (3) @ (86.50, 1.59, -71.29) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> BatchaCam (3).SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers  (3) @ (86.50, 1.59, -71.29) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers  (3) @ (86.50, 1.59, -71.29) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> BatchaCam (3).SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers  (4) @ (121.84, 0.00, -31.42) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers  (4) @ (121.84, 0.00, -31.42) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> BatchaCam (4).SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers  (4) @ (121.84, 0.00, -31.42) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers  (4) @ (121.84, 0.00, -31.42) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> BatchaCam (4).SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers  (5) @ (127.41, 2.33, -64.79) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers  (5) @ (127.41, 2.33, -64.79) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> BatchaCam (5).SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers  (5) @ (127.41, 2.33, -64.79) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers  (5) @ (127.41, 2.33, -64.79) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> BatchaCam (5).SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers  (6) @ (143.70, 1.64, -30.04) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers  (6) @ (143.70, 1.64, -30.04) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> BatchaCam (6).SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers  (6) @ (143.70, 1.64, -30.04) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers  (6) @ (143.70, 1.64, -30.04) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> BatchaCam (6).SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers  (7) @ (161.31, 1.57, -30.04) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers  (7) @ (161.31, 1.57, -30.04) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> BatchaCam (7).SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers  (7) @ (161.31, 1.57, -30.04) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers  (7) @ (161.31, 1.57, -30.04) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> BatchaCam (7).SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers  (8) @ (167.13, 1.57, -53.77) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers  (8) @ (167.13, 1.57, -53.77) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> BatchaCam (7).SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers  (8) @ (167.13, 1.57, -53.77) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers  (8) @ (167.13, 1.57, -53.77) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> BatchaCam (7).SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers  (9) @ (107.94, 0.00, -31.63) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers  (9) @ (107.94, 0.00, -31.63) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> BatchaCam (4).SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers  (9) @ (107.94, 0.00, -31.63) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/CameraTriggers  (9) @ (107.94, 0.00, -31.63) active=False | TriggerEvent.exitTrigger.m_PersistentCalls.m_Calls -> BatchaCam (4).SetActive state=2
- CAMERA SYSTEM/Cameras/PrologueCam2 @ (3.59, 1.58, -93.13) active=True | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- CAMERA SYSTEM/Cameras/PrologueCam2 @ (3.59, 1.58, -93.13) active=True | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager/Dialogue - Commander.TriggerDialogue state=2
- CAMERA SYSTEM/Cameras/PrologueCam1 @ (9.90, 21.17, -77.30) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- CAMERA SYSTEM/Cameras/PrologueCam1 @ (9.90, 21.17, -77.30) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> PrologueCam2.SetActive state=2
- CAMERA SYSTEM/Cameras/PrologueCam1 @ (9.90, 21.17, -77.30) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager/Dialogue - Commander.TriggerDialogue state=2

## LTA_004 — LARYNX LABYRINTH

Scene: `Assets/Scenes/LARYNX LABYRINTH.unity` · GUID `e24a72d5a1ea442ca9ec7f54542aa46b` · release=True · missing components=0

[Native before capture](MissionDesignCaptures/LTA_004-before.png)

Player entry: Player @ (-42.99, -0.53, -84.20) active=True.

Authored objectives (required/optional status inferred only from bindings; legacy text has no optional metadata):

- `MissionObjective/M (1) @ (0.00, 0.00, 0.00) active=False`: Objective(1/2): Retrieve the packages on the island. | timer=11 presenter=True
- `MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False`: Objective(2/2): Go back to exfil | timer=11 presenter=True

Guards and authored routes:

- Enemy/Insurgent (20) @ (8.10, 0.29, -158.46) active=False → WaypointParent/WP11 @ (25.70, 0.34, -156.10) active=True; WaypointParent/WP11 @ (5.90, 0.34, -156.10) active=True
- Enemy/Insurgent (1) @ (18.50, 0.29, -68.10) active=False → WaypointParent/WP1 @ (-0.70, 0.34, -72.44) active=True; WaypointParent/WP1 @ (13.55, 0.34, -68.71) active=True; WaypointParent/WP1 @ (10.59, 0.34, -82.40) active=True
- Enemy/Insurgent (2) @ (28.60, 0.29, -85.10) active=False → WaypointParent/WP2 @ (10.59, 0.34, -95.30) active=True; WaypointParent/WP2 @ (23.50, 0.34, -95.30) active=True; WaypointParent/WP2 @ (23.50, 0.34, -83.70) active=True
- Enemy/Insurgent (3) @ (30.90, 0.29, -110.30) active=False → WaypointParent/WP3 @ (33.49, 0.34, -95.57) active=True; WaypointParent/WP3 @ (33.49, 0.34, -111.40) active=True
- Enemy/Insurgent (4) @ (50.00, 0.29, -67.40) active=False → WaypointParent/WP5 @ (34.50, 0.34, -68.95) active=True; WaypointParent/WP5 @ (44.70, 0.34, -64.60) active=True; WaypointParent/WP5 @ (47.80, 0.34, -78.80) active=True
- Enemy/Insurgent (5) @ (66.90, 0.29, -71.00) active=False → WaypointParent/WP6 @ (53.40, 0.34, -68.50) active=True; WaypointParent/WP6 @ (63.70, 0.34, -68.50) active=True; WaypointParent/WP6 @ (63.70, 0.34, -56.70) active=True
- Enemy/Insurgent (6) @ (83.50, 0.29, -68.40) active=False → WaypointParent/WP7 @ (74.80, 0.34, -73.10) active=True; WaypointParent/WP7 @ (80.80, 0.34, -61.90) active=True
- Enemy/Insurgent (8) @ (59.30, 0.29, -101.59) active=False → WaypointParent/WP9 @ (73.90, 0.34, -84.70) active=True; WaypointParent/WP9 @ (64.40, 0.34, -100.50) active=True; WaypointParent/WP9 @ (50.10, 0.34, -100.50) active=True
- Enemy/Insurgent @ (2.84, 0.29, -85.10) active=False → WaypointParent/WP0 @ (-15.98, 0.34, -82.90) active=True; WaypointParent/WP0 @ (-0.70, 0.34, -82.90) active=True
- Enemy/Insurgent (7) @ (51.60, 0.29, -84.19) active=False → WaypointParent/WP8 @ (45.51, 0.34, -87.45) active=True; WaypointParent/WP8 @ (55.01, 0.34, -87.45) active=True; WaypointParent/WP8 @ (34.45, 0.34, -87.45) active=True
- Enemy/Insurgent (9) @ (32.00, 0.29, -130.30) active=False → WaypointParent/WP10 @ (24.30, 0.34, -141.70) active=True; WaypointParent/WP10 @ (6.40, 0.34, -141.70) active=True; WaypointParent/WP10 @ (-7.00, 0.34, -156.10) active=True

Hiding spots: .

Extraction / reach triggers: MissionObjective/3D RightArrow @ (-42.00, 1.50, -84.40) active=False; MissionObjective/3D RightArrow (1) @ (37.60, 1.50, -177.78) active=False; Hostage @ (-33.28, -0.10, -82.93) active=True.

Dialogue: MANAGERS/DialogueManager/Dialogue - Commander @ (360.00, 640.00, 0.00) active=True | {"name":"","sentences":["The island is heavily guarded with pirates and high alert terrorists.","Eliminate them with caution and retrieve the intel packages in their respective locations."]}.

HUD: joystick=1, objective presenter=1, orbit=1, score=ScoreSystem @ (671.54, 1112.32, -0.96) active=False target=1.

NavMesh agents=15, colliders=222. Baked route reachability, collider fit, two viable approaches and duration need dedicated path/play checks; not inferred from counts.

Serialized UnityEvents, including inactive objects:

- CAMERA SYSTEM/CameraTriggerParent/Cube @ (-8.58, 10.92, -85.47) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube @ (-8.58, 10.92, -85.47) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> PlayerCamera2.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube @ (-8.58, 10.92, -85.47) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Spotlights_1.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube @ (-8.58, 10.92, -85.47) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Spotlights_2.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (1) @ (-12.77, 10.92, -85.47) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (1) @ (-12.77, 10.92, -85.47) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> PlayerCamera2.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (1) @ (-12.77, 10.92, -85.47) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Spotlights_1.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (1) @ (-12.77, 10.92, -85.47) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Spotlights_2.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (2) @ (40.74, 10.92, -145.32) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (2) @ (40.74, 10.92, -145.32) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> PlayerCamera2.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (2) @ (40.74, 10.92, -145.32) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Spotlights_1.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (2) @ (40.74, 10.92, -145.32) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Spotlights_2.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (3) @ (40.74, 10.92, -148.72) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (3) @ (40.74, 10.92, -148.72) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> PlayerCamera2.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (3) @ (40.74, 10.92, -148.72) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Spotlights_1.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (3) @ (40.74, 10.92, -148.72) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Spotlights_2.SetActive state=2
- CAMERA SYSTEM/Cameras/PrologueCam2 @ (-37.57, 11.18, -82.98) active=True | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- CAMERA SYSTEM/Cameras/PrologueCam2 @ (-37.57, 11.18, -82.98) active=True | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager/Dialogue - Commander.TriggerDialogue state=2
- CAMERA SYSTEM/Cameras/PrologueCam1 @ (9.90, 21.17, -77.30) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- CAMERA SYSTEM/Cameras/PrologueCam1 @ (9.90, 21.17, -77.30) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> PrologueCam2.SetActive state=2
- CAMERA SYSTEM/Cameras/PrologueCam1 @ (9.90, 21.17, -77.30) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager/Dialogue - Commander.TriggerDialogue state=2
- Player/PauseCam @ (-48.21, 1.75, -83.73) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- Player/PauseCam @ (-48.21, 1.75, -83.73) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager/Dialogue - Commander.TriggerDialogue state=2
- Player/missionSecCam @ (-44.84, 0.77, -81.43) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- Player/missionSecCam @ (-44.84, 0.77, -81.43) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager/Dialogue - Commander.TriggerDialogue state=2
- Player/Health @ (-42.99, -0.53, -84.20) active=True | QuantityBhv._onTypeChanged.m_PersistentCalls.m_Calls -> Player/Bar Canvas (World)/Health Bar (World).UpdateName state=1
- Player/Health @ (-42.99, -0.53, -84.20) active=True | QuantityBhv._onAmountChanged.m_PersistentCalls.m_Calls -> Player/Bar Canvas (World)/Health Bar (World).UpdateBar state=1
- Player/Health @ (-42.99, -0.53, -84.20) active=True | QuantityBhv._onInvalidAmount.m_PersistentCalls.m_Calls -> Player/Bar Canvas (World)/Health Bar (World).FlashBar state=1
- CANVASES/PauseCanvas/PauseMenu/Image/resumeButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Resume state=2
- CANVASES/PauseCanvas/PauseMenu/Image/restartButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Restart state=2
- CANVASES/PauseCanvas/PauseMenu/Image/soundButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Sound state=2
- CANVASES/PauseCanvas/PauseMenu/Image/mainMenuButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.MainMenu state=2
- CANVASES/MissionCompleteCanvas/MissionComplete/Image/BottomSection/restartButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Restart state=2
- CANVASES/MissionCompleteCanvas/MissionComplete/Image/BottomSection/nextButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.NextLevel state=2
- CANVASES/GamOverCanvas/GameOver/Image/BottomSection/restartButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Restart state=2
- CANVASES/GamOverCanvas/GameOver/Image/BottomSection/nextButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.MainMenu state=2
- CANVASES/Canvas/TopContainer/PauseButton @ (11.40, -33.60, -63.09) active=False | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Pause state=2
- CANVASES/Canvas/BottomContainer/switchCameraButton @ (11.40, -33.60, -63.09) active=False | Button.m_OnClick.m_PersistentCalls.m_Calls -> Player.ExecuteZoom state=2
- CustomScore @ (259.71, 2.55, -85.28) active=True | CustomScore.finalTrigger.m_PersistentCalls.m_Calls -> M (2).SetActive state=2
- CustomScore/Valebox @ (26.31, 2.10, -91.28) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> CustomScore.AddScore state=2
- CustomScore/Valebox @ (26.31, 2.10, -91.28) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Valebox.SetActive state=2
- CustomScore/Valebox (1) @ (0.41, 2.10, -159.11) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> CustomScore.AddScore state=2
- CustomScore/Valebox (1) @ (0.41, 2.10, -159.11) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Valebox (1).SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Enemy.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> PrologueCam2.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> CustomScore.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> M (1).SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> DialogueManager.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> BottomContainer.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> switchCameraButton.SetActive state=2
- MANAGERS/DialogueManager/DialogueCanvas/ContinueButton @ (360.00, 640.00, 0.00) active=False | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager.DisplayNextSentence state=2
- MissionObjective/M (1) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onComplete.m_PersistentCalls.m_Calls -> ScoreSystem.OnComplete state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> 3D RightArrow.SetActive state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> M (1).SetActive state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> Chopper_Exfil.SetActive state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> 3D RightArrow (1).SetActive state=2
- MissionObjective/3D RightArrow @ (-42.00, 1.50, -84.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow @ (-42.00, 1.50, -84.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow @ (-42.00, 1.50, -84.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> missionSecCam.SetActive state=2
- MissionObjective/3D RightArrow @ (-42.00, 1.50, -84.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.MissionComplete state=2
- MissionObjective/3D RightArrow @ (-42.00, 1.50, -84.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- MissionObjective/3D RightArrow @ (-42.00, 1.50, -84.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow @ (-42.00, 1.50, -84.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MissionObjective/3D RightArrow.set_enabled state=2
- MissionObjective/3D RightArrow @ (-42.00, 1.50, -84.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MissionObjective/3D RightArrow.set_enabled state=2
- MissionObjective/3D RightArrow @ (-42.00, 1.50, -84.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- MissionObjective/3D RightArrow @ (-42.00, 1.50, -84.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Canvas.SetActive state=2
- MissionObjective/3D RightArrow @ (-42.00, 1.50, -84.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- MissionObjective/3D RightArrow @ (-42.00, 1.50, -84.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> PlayerCamera2.SetActive state=2
- MissionObjective/3D RightArrow (1) @ (37.60, 1.50, -177.78) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow (1) @ (37.60, 1.50, -177.78) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow (1) @ (37.60, 1.50, -177.78) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> missionSecCam.SetActive state=2
- MissionObjective/3D RightArrow (1) @ (37.60, 1.50, -177.78) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.MissionComplete state=2
- MissionObjective/3D RightArrow (1) @ (37.60, 1.50, -177.78) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- MissionObjective/3D RightArrow (1) @ (37.60, 1.50, -177.78) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow (1) @ (37.60, 1.50, -177.78) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MissionObjective/3D RightArrow (1).set_enabled state=2
- MissionObjective/3D RightArrow (1) @ (37.60, 1.50, -177.78) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MissionObjective/3D RightArrow (1).set_enabled state=2
- MissionObjective/3D RightArrow (1) @ (37.60, 1.50, -177.78) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- MissionObjective/3D RightArrow (1) @ (37.60, 1.50, -177.78) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Canvas.SetActive state=2
- MissionObjective/3D RightArrow (1) @ (37.60, 1.50, -177.78) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- MissionObjective/3D RightArrow (1) @ (37.60, 1.50, -177.78) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> PlayerCamera2.SetActive state=2
- ScoreSystem @ (671.54, 1112.32, -0.96) active=False | ScoreSystem.eventTaskHandler.m_PersistentCalls.m_Calls -> M (2).SetActive state=2
- ScoreSystem @ (671.54, 1112.32, -0.96) active=False | ScoreSystem.eventTaskHandler.m_PersistentCalls.m_Calls -> M (1).SetActive state=2
- Hostage @ (-33.28, -0.10, -82.93) active=True | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2
- Hostage @ (-33.28, -0.10, -82.93) active=True | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Hostage.set_enabled state=2
- Hostage @ (-33.28, -0.10, -82.93) active=True | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2

## LTA_005 — MEMO MELTDOWN

Scene: `Assets/Scenes/MEMO MELTDOWN.unity` · GUID `fc7f96e3d8b1449ce84477ed112d8150` · release=True · missing components=0

[Native before capture](MissionDesignCaptures/LTA_005-before.png)

Player entry: Player @ (-64.10, 0.26, 126.74) active=True.

Authored objectives (required/optional status inferred only from bindings; legacy text has no optional metadata):

- `MissionObjective/M (1) @ (0.00, 0.00, 0.00) active=False`: Objective(1/2): Eliminate all enemy operatives. | timer=11 presenter=True
- `MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False`: Objective(2/2): Go back to exfil | timer=11 presenter=True

Guards and authored routes:

- Enemy/Insurgent (20) @ (-52.40, 0.00, 131.50) active=True → Waypoint Manager/Waypoint 1 @ (-64.69, 0.30, 140.85) active=True; Waypoint Manager/Waypoint 2 @ (-59.01, 0.30, 149.35) active=True; Waypoint Manager/Waypoint 3 @ (-50.37, 0.30, 137.20) active=True
- Enemy/Insurgent (19) @ (-52.80, 0.00, 118.14) active=True → Waypoint Manager/Waypoint 4 @ (-35.38, 0.30, 146.53) active=True; Waypoint Manager/Waypoint 5 @ (-52.27, 0.30, 130.48) active=True; Waypoint Manager/Waypoint 6 @ (-52.27, 0.30, 123.09) active=True
- Enemy/Insurgent (18) @ (-39.50, 0.00, 116.80) active=True → Waypoint Manager/Waypoint 7 @ (-51.57, 0.30, 111.20) active=True; Waypoint Manager/Waypoint 8 @ (-45.98, 0.30, 103.66) active=True; Waypoint Manager/Waypoint 9 @ (-47.35, 0.21, 92.79) active=True
- Enemy/Insurgent (17) @ (-38.80, 0.00, 111.50) active=True → Waypoint Manager/Waypoint 10 @ (-38.59, 0.30, 130.46) active=True; Waypoint Manager/Waypoint 11 @ (-37.54, 0.30, 112.53) active=True; Waypoint Manager/Waypoint 12 @ (-38.48, 0.30, 98.27) active=True
- Enemy/Insurgent (21) @ (-38.90, 0.00, 94.60) active=True → Waypoint Manager/Waypoint 13 @ (-25.95, 0.21, 87.25) active=True; Waypoint Manager/Waypoint 14 @ (-36.82, 0.21, 78.57) active=True; Waypoint Manager/Waypoint 15 @ (-51.61, 0.21, 70.01) active=True
- Enemy/Insurgent (16) @ (-35.80, 0.00, 51.80) active=True → Waypoint Manager/Waypoint 16 @ (-36.41, 0.21, 66.97) active=True; Waypoint Manager/Waypoint 17 @ (-37.63, 0.21, 46.79) active=True; Waypoint Manager/Waypoint 18 @ (-24.33, 0.21, 50.32) active=True
- Enemy/C_2/Insurgent (22) @ (-6.30, 0.00, 74.30) active=False → Waypoint Manager/Waypoint 19 @ (-12.05, 0.21, 71.23) active=True; Waypoint Manager/Waypoint 20 @ (-0.09, 0.21, 64.67) active=True; Waypoint Manager/Waypoint 21 @ (-0.73, 0.21, 53.02) active=True
- Enemy/C_2/Insurgent (23) @ (-7.70, 0.00, 39.40) active=False → Waypoint Manager/Waypoint 22 @ (14.34, 0.21, 50.30) active=True; Waypoint Manager/Waypoint 23 @ (14.53, 0.21, 39.01) active=True; Waypoint Manager/Waypoint 24 @ (-1.73, 0.21, 36.99) active=True
- Enemy/C_2/Insurgent (24) @ (-0.20, 0.00, 27.10) active=False → Waypoint Manager/Waypoint 25 @ (-12.44, 0.21, 36.31) active=True; Waypoint Manager/Waypoint 26 @ (-12.36, 0.21, 29.82) active=True; Waypoint Manager/Waypoint 27 @ (-0.73, 0.21, 21.49) active=True
- Enemy/C_2/Insurgent (26) @ (-1.60, 0.00, 10.30) active=False → Waypoint Manager/Waypoint 28 @ (-1.29, 0.30, 10.36) active=True; Waypoint Manager/Waypoint 29 @ (-14.15, 0.30, 7.39) active=True; Waypoint Manager/Waypoint 30 @ (-8.42, 0.30, -3.09) active=True
- Enemy/C_3/Insurgent (25) @ (-6.80, 0.00, -13.80) active=False → Waypoint Manager/Waypoint 31 @ (-22.04, 0.30, -0.10) active=True; Waypoint Manager/Waypoint 32 @ (-24.16, 0.30, -15.77) active=True; Waypoint Manager/Waypoint 33 @ (-11.75, 0.30, -15.28) active=True
- Enemy/C_3/Insurgent (27) @ (1.90, 0.00, -2.20) active=False → Waypoint Manager/Waypoint 34 @ (-1.31, 0.30, -14.90) active=True; Waypoint Manager/Waypoint 35 @ (5.71, 0.30, -13.62) active=True; Waypoint Manager/Waypoint 36 @ (15.00, 0.30, -9.53) active=True
- Enemy/C_3/Insurgent (15) @ (11.10, 0.00, 11.20) active=False → Waypoint Manager/Waypoint 37 @ (7.47, 0.30, -1.76) active=True; Waypoint Manager/Waypoint 38 @ (11.09, 0.30, 10.38) active=True
- Enemy/Side 2/Insurgent (37) @ (152.40, 0.00, 101.80) active=False → MISSING; MISSING; MISSING
- Enemy/Side 2/Insurgent (36) @ (145.60, 0.00, 91.60) active=False → MISSING; MISSING; MISSING
- Enemy/Side 2/Insurgent (31) @ (129.40, 0.00, 79.90) active=False → MISSING; MISSING; MISSING
- Enemy/Side 2/Insurgent (30) @ (122.00, 0.00, 58.70) active=False → MISSING; MISSING; MISSING; MISSING
- Enemy/Side 2/Insurgent (29) @ (144.80, 0.00, 46.40) active=False → MISSING; MISSING; MISSING
- Enemy/Side 2/Insurgent (28) @ (134.00, 0.00, 29.10) active=False → MISSING; MISSING; MISSING
- Enemy/Side 3/Insurgent (38) @ (187.90, 0.00, 104.30) active=False → MISSING; MISSING; MISSING; MISSING
- Enemy/Side 3/Insurgent (32) @ (215.00, 0.00, 111.00) active=False → MISSING; MISSING; MISSING; MISSING
- Enemy/Side 3/Insurgent (33) @ (246.20, 0.00, 101.98) active=False → MISSING; MISSING; MISSING
- Enemy/Side 3/Insurgent (39) @ (265.89, 0.00, 73.20) active=False → MISSING; MISSING; MISSING
- Enemy/Side 3/Insurgent (40) @ (276.80, 0.00, 106.80) active=False → MISSING; MISSING; MISSING
- Enemy/Side 3/Insurgent (41) @ (297.70, 0.00, 64.73) active=False → MISSING; MISSING; MISSING
- Enemy/Side 3/Insurgent (42) @ (323.50, 0.00, 68.70) active=False → MISSING; MISSING
- Enemy/Insurgent (43) @ (128.72, 0.00, 101.20) active=False → MISSING; MISSING
- Enemy/Insurgent (44) @ (157.10, 0.00, 80.95) active=False → MISSING; MISSING

Hiding spots: .

Extraction / reach triggers: CustomScore/Hostage @ (223.05, 0.25, -63.76) active=False; MissionObjective/3D RightArrow @ (-37.70, 2.00, -1.40) active=False.

Dialogue: MANAGERS/DialogueManager/Dialogue - Commander @ (360.00, 640.00, 0.00) active=True | {"name":"","sentences":["The enemy base is heavily guarded with high alert operatives. ","Your mission is to rid the office of all the opposition for our troops to head in and establish command."]}.

HUD: joystick=1, objective presenter=1, orbit=1, score=ScoreSystem @ (671.54, 1112.32, -0.96) active=True target=13.

NavMesh agents=30, colliders=2707. Baked route reachability, collider fit, two viable approaches and duration need dedicated path/play checks; not inferred from counts.

Serialized UnityEvents, including inactive objects:

- Player/PauseCam @ (-58.88, 2.54, 126.27) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- Player/PauseCam @ (-58.88, 2.54, 126.27) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager/Dialogue - Commander.TriggerDialogue state=2
- Player/missionSecCam @ (-62.87, 14.50, 125.32) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- Player/missionSecCam @ (-62.87, 14.50, 125.32) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager/Dialogue - Commander.TriggerDialogue state=2
- Player/Health @ (-64.10, 0.26, 126.74) active=True | QuantityBhv._onTypeChanged.m_PersistentCalls.m_Calls -> Player/Bar Canvas (World)/Health Bar (World).UpdateName state=1
- Player/Health @ (-64.10, 0.26, 126.74) active=True | QuantityBhv._onAmountChanged.m_PersistentCalls.m_Calls -> Player/Bar Canvas (World)/Health Bar (World).UpdateBar state=1
- Player/Health @ (-64.10, 0.26, 126.74) active=True | QuantityBhv._onInvalidAmount.m_PersistentCalls.m_Calls -> Player/Bar Canvas (World)/Health Bar (World).FlashBar state=1
- CANVASES/PauseCanvas/PauseMenu/Image/resumeButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Resume state=2
- CANVASES/PauseCanvas/PauseMenu/Image/restartButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Restart state=2
- CANVASES/PauseCanvas/PauseMenu/Image/soundButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Sound state=2
- CANVASES/PauseCanvas/PauseMenu/Image/mainMenuButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.MainMenu state=2
- CANVASES/MissionCompleteCanvas/MissionComplete/Image/BottomSection/restartButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Restart state=2
- CANVASES/MissionCompleteCanvas/MissionComplete/Image/BottomSection/nextButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.NextLevel state=2
- CANVASES/GamOverCanvas/GameOver/Image/BottomSection/restartButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Restart state=2
- CANVASES/GamOverCanvas/GameOver/Image/BottomSection/nextButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.MainMenu state=2
- CANVASES/Canvas/TopContainer/PauseButton @ (11.40, -33.60, -63.09) active=False | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Pause state=2
- CANVASES/Canvas/BottomContainer/switchCameraButton @ (11.40, -33.60, -63.09) active=False | Button.m_OnClick.m_PersistentCalls.m_Calls -> Player.ExecuteZoom state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube @ (-36.09, 0.49, 77.96) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Light_2.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (5) @ (-36.93, 0.49, 103.07) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> C_2.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (7) @ (-0.76, -1.74, 25.33) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> C_3.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (8) @ (-8.03, -1.74, 40.87) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> C_3.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (6) @ (-36.93, 0.49, 114.23) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> C_2.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (1) @ (-10.76, 0.49, 39.10) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Light_1.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (1) @ (-10.76, 0.49, 39.10) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Light_3.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (2) @ (-10.76, 0.49, 19.93) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Light_3.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (2) @ (-10.76, 0.49, 19.93) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Light_1.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (3) @ (-10.76, 0.49, 4.03) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Light_2.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (4) @ (-6.66, 0.49, -17.77) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Light_2.SetActive state=2
- CAMERA SYSTEM/Cameras/PrologueCam2 @ (-39.50, 7.76, 111.68) active=True | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- CAMERA SYSTEM/Cameras/PrologueCam2 @ (-39.50, 7.76, 111.68) active=True | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager/Dialogue - Commander.TriggerDialogue state=2
- CAMERA SYSTEM/Cameras/PrologueCam1 @ (9.90, 21.17, -77.30) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- CAMERA SYSTEM/Cameras/PrologueCam1 @ (9.90, 21.17, -77.30) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> PrologueCam2.SetActive state=2
- CAMERA SYSTEM/Cameras/PrologueCam1 @ (9.90, 21.17, -77.30) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager/Dialogue - Commander.TriggerDialogue state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> PrologueCam2.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> CustomScore.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> M (1).SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> DialogueManager.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> BottomContainer.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> ScoreSystem.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> switchCameraButton.SetActive state=2
- MANAGERS/DialogueManager/DialogueCanvas/ContinueButton @ (360.00, 640.00, 0.00) active=False | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager.DisplayNextSentence state=2
- CustomScore @ (259.71, 2.55, -85.28) active=False | CustomScore.finalTrigger.m_PersistentCalls.m_Calls -> M (2).SetActive state=2
- CustomScore/Valebox (2) @ (259.71, 2.10, -85.28) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> MISSING.AddScore state=2
- CustomScore/Valebox (2) @ (259.71, 2.10, -85.28) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Valebox (2).SetActive state=2
- CustomScore/Valebox (2) @ (259.71, 2.10, -85.28) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> CustomScore.AddScore state=2
- CustomScore/Valebox (2) @ (259.71, 2.10, -85.28) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Valebox (2).SetActive state=2
- CustomScore/Valebox @ (95.26, 2.10, -87.44) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> MISSING.AddScore state=2
- CustomScore/Valebox @ (95.26, 2.10, -87.44) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Valebox.SetActive state=2
- CustomScore/Valebox @ (95.26, 2.10, -87.44) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> CustomScore.AddScore state=2
- CustomScore/Valebox @ (95.26, 2.10, -87.44) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Valebox.SetActive state=2
- CustomScore/Hostage @ (223.05, 0.25, -63.76) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2
- CustomScore/Hostage @ (223.05, 0.25, -63.76) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> CustomScore/Hostage.set_enabled state=2
- CustomScore/Hostage @ (223.05, 0.25, -63.76) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2
- CustomScore/Valebox (1) @ (180.67, 2.10, -86.12) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> MISSING.AddScore state=2
- CustomScore/Valebox (1) @ (180.67, 2.10, -86.12) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Valebox (1).SetActive state=2
- CustomScore/Valebox (1) @ (180.67, 2.10, -86.12) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> CustomScore.AddScore state=2
- CustomScore/Valebox (1) @ (180.67, 2.10, -86.12) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Valebox (1).SetActive state=2
- MissionObjective/M (1) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onComplete.m_PersistentCalls.m_Calls -> ScoreSystem.OnComplete state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> 3D RightArrow.SetActive state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> M (1).SetActive state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> Chopper_Exfil.SetActive state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> Sounds (1).SetActive state=2
- MissionObjective/3D RightArrow @ (-37.70, 2.00, -1.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow @ (-37.70, 2.00, -1.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow @ (-37.70, 2.00, -1.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> missionSecCam.SetActive state=2
- MissionObjective/3D RightArrow @ (-37.70, 2.00, -1.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.MissionComplete state=2
- MissionObjective/3D RightArrow @ (-37.70, 2.00, -1.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- MissionObjective/3D RightArrow @ (-37.70, 2.00, -1.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow @ (-37.70, 2.00, -1.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MissionObjective/3D RightArrow.set_enabled state=2
- MissionObjective/3D RightArrow @ (-37.70, 2.00, -1.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MissionObjective/3D RightArrow.set_enabled state=2
- MissionObjective/3D RightArrow @ (-37.70, 2.00, -1.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- MissionObjective/3D RightArrow @ (-37.70, 2.00, -1.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Canvas.SetActive state=2
- MissionObjective/3D RightArrow @ (-37.70, 2.00, -1.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- MissionObjective/3D RightArrow @ (-37.70, 2.00, -1.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> PlayerCamera2.SetActive state=2
- ScoreSystem @ (671.54, 1112.32, -0.96) active=True | ScoreSystem.eventTaskHandler.m_PersistentCalls.m_Calls -> M (2).SetActive state=2
- ScoreSystem @ (671.54, 1112.32, -0.96) active=True | ScoreSystem.eventTaskHandler.m_PersistentCalls.m_Calls -> M (1).SetActive state=2

## LTA_006 — SINUS SECRETS

Scene: `Assets/Scenes/SINUS SECRETS.unity` · GUID `87b3af0632786421686d81c89e768e86` · release=True · missing components=0

[Native before capture](MissionDesignCaptures/LTA_006-before.png)

Player entry: Player @ (-30.90, -0.53, -98.27) active=True.

Authored objectives (required/optional status inferred only from bindings; legacy text has no optional metadata):

- `MissionObjective/M (1) @ (0.00, 0.00, 0.00) active=False`: Objective(1/2): Retrieve the packages in the warehouse | timer=11 presenter=True
- `MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False`: Objective(2/2): Go back to exfil | timer=11 presenter=True

Guards and authored routes:

- Enemy/Insurgent (21) @ (-7.79, 0.29, -89.53) active=False → WaypointParent/WP0 @ (-10.48, -0.15, -88.89) active=True; WaypointParent/WP0 (1) @ (-20.11, -0.15, -86.29) active=True
- Enemy/Insurgent (20) @ (5.22, 0.29, -100.60) active=False → WaypointParent/WP0 (2) @ (-6.76, -0.15, -94.58) active=True; WaypointParent/WP0 (3) @ (3.77, -0.15, -94.58) active=True; WaypointParent/WP0 (4) @ (3.77, -0.15, -105.96) active=True
- Enemy/Insurgent (19) @ (4.22, 0.29, -82.60) active=False → WaypointParent/WP0 (5) @ (3.77, -0.15, -91.39) active=True; WaypointParent/WP0 (6) @ (7.35, -0.15, -82.07) active=True; WaypointParent/WP0 (7) @ (-4.10, -0.15, -78.61) active=True
- Enemy/Insurgent (18) @ (20.88, 0.29, -90.02) active=False → WaypointParent/WP0 (8) @ (14.77, -0.15, -78.81) active=True; WaypointParent/WP0 (9) @ (13.16, -0.15, -70.21) active=True; WaypointParent/WP0 (10) @ (23.55, -0.15, -85.12) active=True
- Enemy/Insurgent (17) @ (24.88, 0.29, -100.50) active=False → WaypointParent/WP0 (11) @ (7.70, -0.15, -107.50) active=True; WaypointParent/WP0 (12) @ (20.40, -0.15, -105.10) active=True; WaypointParent/WP0 (13) @ (25.10, -0.15, -96.00) active=True
- Enemy/Insurgent (16) @ (42.90, 0.29, -97.40) active=False → WaypointParent_1/WP1 @ (38.88, 0.55, -107.04) active=True; WaypointParent_1/WP1 (1) @ (36.83, 0.55, -94.64) active=True; WaypointParent_1/WP1 (2) @ (51.92, 0.55, -94.64) active=True
- Enemy/Insurgent (22) @ (42.90, 0.29, -66.68) active=False → WaypointParent_1/WP1 (3) @ (36.77, 0.55, -86.03) active=True; WaypointParent_1/WP1 (4) @ (36.77, 0.55, -70.51) active=True
- Enemy/Insurgent (23) @ (53.42, 0.29, -75.29) active=False → WaypointParent_1/WP1 (5) @ (52.57, 0.55, -70.51) active=True; WaypointParent_1/WP1 (6) @ (67.35, 0.55, -64.00) active=True; WaypointParent_1/WP1 (7) @ (67.35, 0.55, -79.49) active=True
- Enemy/Insurgent (24) @ (55.04, 0.29, -107.90) active=False → WaypointParent_1/WP1 (8) @ (57.03, 0.55, -101.16) active=True; WaypointParent_1/WP1 (9) @ (66.91, 0.55, -110.72) active=True; WaypointParent_1/WP1 (10) @ (66.91, 0.55, -97.82) active=True
- Enemy/Insurgent (25) @ (79.49, 0.29, -96.24) active=False → WaypointParent_1/WP1 (11) @ (82.27, 0.55, -83.34) active=True; WaypointParent_1/WP1 (12) @ (95.22, 0.55, -75.29) active=True; WaypointParent_1/WP1 (13) @ (95.22, 0.55, -93.86) active=True
- Enemy/EnemyBatch_1/Insurgent (15) @ (141.98, 0.29, -107.92) active=False → WaypointParent_2/WP2 (6) @ (133.48, 0.55, -109.50) active=True; WaypointParent_2/WP2 (7) @ (142.70, 0.55, -109.50) active=True; WaypointParent_2/WP2 (8) @ (142.70, 0.55, -120.69) active=True; WaypointParent_2/WP2 (14) @ (154.00, 0.55, -109.90) active=True; WaypointParent_2/WP2 (15) @ (150.65, 0.55, -120.99) active=True
- Enemy/EnemyBatch_1/Insurgent (28) @ (121.08, 0.29, -107.92) active=False → WaypointParent_2/WP2 (3) @ (122.80, 0.55, -101.20) active=True; WaypointParent_2/WP2 (4) @ (133.60, 0.55, -101.20) active=True; WaypointParent_2/WP2 (5) @ (122.80, 0.55, -119.66) active=True
- Enemy/EnemyBatch_1/Insurgent (30) @ (142.38, 0.29, -71.90) active=False → WaypointParent_2/WP2 (9) @ (142.70, 0.55, -87.30) active=True; WaypointParent_2/WP2 (10) @ (136.10, 0.55, -72.30) active=True; WaypointParent_2/WP2 (11) @ (154.50, 0.55, -87.60) active=True; WaypointParent_2/WP2 (12) @ (154.50, 0.55, -67.00) active=True; WaypointParent_2/WP2 (13) @ (151.60, 0.55, -56.80) active=True
- Enemy/EnemyBatch_1/Insurgent (29) @ (121.08, 0.29, -71.90) active=False → WaypointParent_2/WP2 @ (120.80, 0.55, -72.66) active=True; WaypointParent_2/WP2 (1) @ (120.80, 0.55, -86.20) active=True; WaypointParent_2/WP2 (2) @ (122.80, 0.55, -60.40) active=True
- Enemy/EnemyBatch_1/Insurgent (27) @ (110.43, 0.29, -77.98) active=False → WaypointParent_1/WP1 (17) @ (102.76, 0.55, -92.39) active=True; WaypointParent_1/WP1 (18) @ (109.09, 0.55, -83.13) active=True; WaypointParent_2/WP2 @ (120.80, 0.55, -72.66) active=True
- Enemy/EnemyBatch_1/Insurgent (26) @ (110.43, 0.29, -99.32) active=False → WaypointParent_1/WP1 (14) @ (95.22, 0.55, -112.09) active=True; WaypointParent_1/WP1 (15) @ (110.75, 0.55, -112.09) active=True; WaypointParent_1/WP1 (16) @ (110.75, 0.55, -101.45) active=True
- Enemy/EnemyBatch_2/Insurgent (31) @ (168.66, 0.29, -107.92) active=False → WaypointParent_3/WP1 (19) @ (164.20, 0.55, -105.60) active=True; WaypointParent_3/WP1 (20) @ (178.09, 0.55, -105.60) active=True; WaypointParent_3/WP1 (21) @ (164.20, 0.55, -95.03) active=True
- Enemy/EnemyBatch_2/Insurgent (32) @ (168.66, 0.29, -84.65) active=False → WaypointParent_3/WP1 (22) @ (164.20, 0.55, -78.79) active=True; WaypointParent_3/WP1 (23) @ (164.20, 0.55, -63.43) active=True; WaypointParent_3/WP1 (24) @ (180.69, 0.55, -78.79) active=True
- Enemy/EnemyBatch_2/Insurgent (33) @ (199.56, 0.29, -72.09) active=False → WaypointParent_3/WP1 (25) @ (185.56, 0.55, -73.36) active=True; WaypointParent_3/WP1 (26) @ (204.99, 0.55, -73.36) active=True; WaypointParent_3/WP1 (27) @ (211.83, 0.55, -82.86) active=True
- Enemy/EnemyBatch_2/Insurgent (34) @ (199.56, 0.29, -100.71) active=False → WaypointParent_3/WP1 (28) @ (206.69, 0.55, -90.56) active=True; WaypointParent_3/WP1 (29) @ (206.98, 0.55, -102.55) active=True; WaypointParent_3/WP1 (30) @ (191.10, 0.55, -101.99) active=True
- Enemy/EnemyBatch_2/Insurgent (35) @ (226.13, 0.29, -100.71) active=False → WaypointParent_3/WP1 (31) @ (230.71, 0.55, -113.81) active=True; WaypointParent_3/WP1 (32) @ (219.23, 0.55, -99.52) active=True; WaypointParent_3/WP1 (33) @ (234.28, 0.55, -93.85) active=True; WaypointParent_3/WP1 (34) @ (229.63, 0.55, -71.01) active=True; WaypointParent_3/WP1 (35) @ (217.29, 0.55, -84.09) active=True

Hiding spots: .

Extraction / reach triggers: CustomScore/Hostage (1) @ (95.26, 2.10, -87.44) active=True; CustomScore/Hostage @ (223.05, 0.25, -63.76) active=True; MissionObjective/3D RightArrow @ (128.50, 1.50, -56.90) active=False.

Dialogue: MANAGERS/DialogueManager/Dialogue - Commander @ (360.00, 640.00, 0.00) active=True | {"name":"","sentences":["Break through enemy lines to the warehouse, recover the intel box, and extract the hostage to the exfil location."]}.

HUD: joystick=1, objective presenter=1, orbit=1, score=ScoreSystem @ (671.54, 1112.32, -0.96) active=False target=1.

NavMesh agents=24, colliders=280. Baked route reachability, collider fit, two viable approaches and duration need dedicated path/play checks; not inferred from counts.

Serialized UnityEvents, including inactive objects:

- Player/PauseCam @ (-36.12, 1.75, -97.80) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- Player/PauseCam @ (-36.12, 1.75, -97.80) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager/Dialogue - Commander.TriggerDialogue state=2
- Player/missionSecCam @ (-32.75, 0.77, -95.50) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- Player/missionSecCam @ (-32.75, 0.77, -95.50) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager/Dialogue - Commander.TriggerDialogue state=2
- Player/Health @ (-30.90, -0.53, -98.27) active=True | QuantityBhv._onTypeChanged.m_PersistentCalls.m_Calls -> Player/Bar Canvas (World)/Health Bar (World).UpdateName state=1
- Player/Health @ (-30.90, -0.53, -98.27) active=True | QuantityBhv._onAmountChanged.m_PersistentCalls.m_Calls -> Player/Bar Canvas (World)/Health Bar (World).UpdateBar state=1
- Player/Health @ (-30.90, -0.53, -98.27) active=True | QuantityBhv._onInvalidAmount.m_PersistentCalls.m_Calls -> Player/Bar Canvas (World)/Health Bar (World).FlashBar state=1
- CANVASES/PauseCanvas/PauseMenu/Image/resumeButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Resume state=2
- CANVASES/PauseCanvas/PauseMenu/Image/restartButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Restart state=2
- CANVASES/PauseCanvas/PauseMenu/Image/soundButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Sound state=2
- CANVASES/PauseCanvas/PauseMenu/Image/mainMenuButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.MainMenu state=2
- CANVASES/MissionCompleteCanvas/MissionComplete/Image/BottomSection/restartButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Restart state=2
- CANVASES/MissionCompleteCanvas/MissionComplete/Image/BottomSection/nextButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.NextLevel state=2
- CANVASES/GamOverCanvas/GameOver/Image/BottomSection/restartButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Restart state=2
- CANVASES/GamOverCanvas/GameOver/Image/BottomSection/nextButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.MainMenu state=2
- CANVASES/Canvas/TopContainer/PauseButton @ (11.40, -33.60, -63.09) active=False | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Pause state=2
- CANVASES/Canvas/BottomContainer/switchCameraButton @ (11.40, -33.60, -63.09) active=False | Button.m_OnClick.m_PersistentCalls.m_Calls -> Player.ExecuteZoom state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube @ (76.50, 10.92, -89.10) active=True | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> PlayerCamera2.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube @ (76.50, 10.92, -89.10) active=True | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> Directional Light.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube @ (76.50, 10.92, -89.10) active=True | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> Lights_3.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube @ (76.50, 10.92, -89.10) active=True | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> Lights_2.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube @ (76.50, 10.92, -89.10) active=True | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> OutdoorLight.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube @ (76.50, 10.92, -89.10) active=True | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> EnemyBatch_1.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (1) @ (199.24, 10.84, -90.30) active=True | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> Lights_2.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (1) @ (199.24, 10.84, -90.30) active=True | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> Directional Light.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (1) @ (199.24, 10.84, -90.30) active=True | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> Lights_3.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (2) @ (33.04, 10.92, -89.10) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Directional Light.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (3) @ (128.34, 10.92, -89.10) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> EnemyBatch_2.SetActive state=2
- CAMERA SYSTEM/Cameras/PrologueCam2 @ (-37.57, 11.18, -82.98) active=True | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- CAMERA SYSTEM/Cameras/PrologueCam2 @ (-37.57, 11.18, -82.98) active=True | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager/Dialogue - Commander.TriggerDialogue state=2
- CAMERA SYSTEM/Cameras/PrologueCam1 @ (9.90, 21.17, -77.30) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- CAMERA SYSTEM/Cameras/PrologueCam1 @ (9.90, 21.17, -77.30) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> PrologueCam2.SetActive state=2
- CAMERA SYSTEM/Cameras/PrologueCam1 @ (9.90, 21.17, -77.30) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager/Dialogue - Commander.TriggerDialogue state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Enemy.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> PrologueCam2.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> CustomScore.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> M (1).SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> DialogueManager.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> BottomContainer.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> switchCameraButton.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Bar Canvas (World).SetActive state=2
- MANAGERS/DialogueManager/DialogueCanvas/ContinueButton @ (360.00, 640.00, 0.00) active=False | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager.DisplayNextSentence state=2
- CustomScore @ (259.71, 2.55, -85.28) active=True | CustomScore.finalTrigger.m_PersistentCalls.m_Calls -> M (2).SetActive state=2
- CustomScore/Valebox (2) @ (259.71, 2.10, -85.28) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> MISSING.AddScore state=2
- CustomScore/Valebox (2) @ (259.71, 2.10, -85.28) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Valebox (2).SetActive state=2
- CustomScore/Valebox (2) @ (259.71, 2.10, -85.28) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> CustomScore.AddScore state=2
- CustomScore/Valebox (2) @ (259.71, 2.10, -85.28) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Valebox (2).SetActive state=2
- CustomScore/Valebox @ (95.26, 2.10, -87.44) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> CustomScore.AddScore state=2
- CustomScore/Valebox @ (95.26, 2.10, -87.44) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Valebox.SetActive state=2
- CustomScore/Hostage @ (223.05, 0.25, -63.76) active=True | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> CustomScore.AddScore state=2
- CustomScore/Hostage @ (223.05, 0.25, -63.76) active=True | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> CustomScore/Hostage.set_enabled state=2
- CustomScore/Hostage @ (223.05, 0.25, -63.76) active=True | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Chopper_Exfil.SetActive state=2
- CustomScore/Hostage @ (223.05, 0.25, -63.76) active=True | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Sounds (1).SetActive state=2
- CustomScore/Valebox (1) @ (180.67, 2.10, -86.12) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> MISSING.AddScore state=2
- CustomScore/Valebox (1) @ (180.67, 2.10, -86.12) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Valebox (1).SetActive state=2
- CustomScore/Valebox (1) @ (180.67, 2.10, -86.12) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> CustomScore.AddScore state=2
- CustomScore/Valebox (1) @ (180.67, 2.10, -86.12) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Valebox (1).SetActive state=2
- MissionObjective/M (1) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onComplete.m_PersistentCalls.m_Calls -> ScoreSystem.OnComplete state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> 3D RightArrow.SetActive state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> M (1).SetActive state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> Chopper_Exfil.SetActive state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> Sounds (1).SetActive state=2
- MissionObjective/3D RightArrow @ (128.50, 1.50, -56.90) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow @ (128.50, 1.50, -56.90) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow @ (128.50, 1.50, -56.90) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> missionSecCam.SetActive state=2
- MissionObjective/3D RightArrow @ (128.50, 1.50, -56.90) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.MissionComplete state=2
- MissionObjective/3D RightArrow @ (128.50, 1.50, -56.90) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- MissionObjective/3D RightArrow @ (128.50, 1.50, -56.90) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow @ (128.50, 1.50, -56.90) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MissionObjective/3D RightArrow.set_enabled state=2
- MissionObjective/3D RightArrow @ (128.50, 1.50, -56.90) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MissionObjective/3D RightArrow.set_enabled state=2
- MissionObjective/3D RightArrow @ (128.50, 1.50, -56.90) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- MissionObjective/3D RightArrow @ (128.50, 1.50, -56.90) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Canvas.SetActive state=2
- MissionObjective/3D RightArrow @ (128.50, 1.50, -56.90) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- MissionObjective/3D RightArrow @ (128.50, 1.50, -56.90) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> PlayerCamera2.SetActive state=2
- ScoreSystem @ (671.54, 1112.32, -0.96) active=False | ScoreSystem.eventTaskHandler.m_PersistentCalls.m_Calls -> M (2).SetActive state=2
- ScoreSystem @ (671.54, 1112.32, -0.96) active=False | ScoreSystem.eventTaskHandler.m_PersistentCalls.m_Calls -> M (1).SetActive state=2

## LTA_007 — Voicebox Vale

Scene: `Assets/Scenes/Voicebox Vale.unity` · GUID `e2f650e3a43b04756a61b0d35d7f1e0b` · release=True · missing components=0

[Native before capture](MissionDesignCaptures/LTA_007-before.png)

Player entry: Player @ (-42.99, -0.53, -84.20) active=True.

Authored objectives (required/optional status inferred only from bindings; legacy text has no optional metadata):

- `MissionObjective/M (1) @ (0.00, 0.00, 0.00) active=False`: Objective(1/2): Retrieve the packages in the warehouse | timer=11 presenter=False
- `MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False`: Objective(2/2): Go back to exfil | timer=11 presenter=False

Guards and authored routes:

- Enemy/Insurgent (21) @ (4.38, 0.29, -98.20) active=True → WAYPOINTS/WaypointParent_00/WP (1) @ (17.90, 0.24, -73.90) active=True; WAYPOINTS/WaypointParent_00/WP (2) @ (14.30, 0.24, -87.80) active=True; WAYPOINTS/WaypointParent_00/WP (3) @ (14.30, 0.24, -101.50) active=True; WAYPOINTS/WaypointParent_00/WP (4) @ (9.30, 0.24, -110.50) active=True
- Enemy/Insurgent (1) @ (70.27, 0.29, -73.00) active=True → WAYPOINTS/WaypointParent_1/WP (4) @ (41.59, 0.62, -71.22) active=True; WAYPOINTS/WaypointParent_1/WP (5) @ (55.07, 0.62, -65.69) active=True; WAYPOINTS/WaypointParent_1/WP (6) @ (66.78, 0.62, -65.69) active=True; WAYPOINTS/WaypointParent_1/WP (7) @ (75.03, 0.62, -79.57) active=True
- Enemy/Insurgent (2) @ (87.76, 0.29, -73.00) active=True → WAYPOINTS/WaypointParent_1/WP (8) @ (82.89, 0.62, -104.86) active=True; WAYPOINTS/WaypointParent_1/WP (9) @ (90.20, 0.62, -95.42) active=True; WAYPOINTS/WaypointParent_1/WP (10) @ (90.20, 0.62, -79.90) active=True; WAYPOINTS/WaypointParent_1/WP (11) @ (81.79, 0.62, -69.25) active=True
- Enemy/Insurgent (3) @ (106.28, 0.29, -109.90) active=True → WAYPOINTS/WaypointParent_1/WP (12) @ (96.64, 0.62, -111.92) active=True; WAYPOINTS/WaypointParent_1/WP (13) @ (111.52, 0.62, -106.68) active=True; WAYPOINTS/WaypointParent_1/WP (14) @ (105.87, 0.62, -95.18) active=True; WAYPOINTS/WaypointParent_1/WP (15) @ (108.50, 0.62, -82.10) active=True; WAYPOINTS/WaypointParent_1/WP (16) @ (104.37, 0.62, -69.23) active=True
- Enemy/Insurgent (4) @ (66.61, 0.29, -111.22) active=True → WAYPOINTS/WaypointParent_1/WP (17) @ (86.47, 0.62, -111.92) active=True; WAYPOINTS/WaypointParent_1/WP (18) @ (65.01, 0.62, -106.50) active=True; WAYPOINTS/WaypointParent_1/WP (19) @ (62.88, 0.62, -98.18) active=True
- Enemy/Insurgent (5) @ (46.52, 0.29, -102.92) active=True → WAYPOINTS/WaypointParent_1/WP (20) @ (43.13, 0.62, -116.50) active=True; WAYPOINTS/WaypointParent_1/WP (21) @ (35.60, 0.62, -104.01) active=True; WAYPOINTS/WaypointParent_1/WP (22) @ (42.03, 0.62, -94.58) active=True
- Enemy/Side2_Enemies/Insurgent (8) @ (140.52, 0.29, -89.49) active=False → WAYPOINTS/WaypointParent_2/WP(3) (1) @ (139.80, 1.03, -87.88) active=True; WAYPOINTS/WaypointParent_2/WP(3) (2) @ (146.36, 1.03, -93.21) active=True; WAYPOINTS/WaypointParent_2/WP(3) (3) @ (137.47, 1.03, -105.14) active=True
- Enemy/Side2_Enemies/Insurgent (7) @ (121.78, 0.29, -72.09) active=False → WAYPOINTS/WaypointParent_2/WP(2) (1) @ (133.93, 1.03, -87.54) active=True; WAYPOINTS/WaypointParent_2/WP(2) (2) @ (122.79, 1.03, -80.92) active=True; WAYPOINTS/WaypointParent_2/WP(2) (3) @ (122.79, 1.03, -66.84) active=True
- Enemy/Side2_Enemies/Insurgent (6) @ (121.78, 0.29, -102.92) active=False → WAYPOINTS/WaypointParent_2/WP(1) @ (122.63, 1.03, -116.56) active=True; WAYPOINTS/WaypointParent_2/WP(1) (1) @ (122.63, 1.03, -104.09) active=True; WAYPOINTS/WaypointParent_2/WP(1) (2) @ (122.63, 1.03, -87.54) active=True
- Enemy/Side2_Enemies/Insurgent (9) @ (151.58, 0.29, -89.49) active=False → WAYPOINTS/WaypointParent_2/WP(4) (1) @ (150.56, 1.03, -111.65) active=True; WAYPOINTS/WaypointParent_2/WP(4) (2) @ (154.10, 1.03, -98.54) active=True; WAYPOINTS/WaypointParent_2/WP(4) (3) @ (154.10, 1.03, -83.87) active=True; WAYPOINTS/WaypointParent_2/WP(4) (4) @ (139.62, 1.03, -74.89) active=True
- Enemy/Side2_Enemies/Insurgent (10) @ (160.43, 0.29, -82.67) active=False → WAYPOINTS/WaypointParent_2/WP(5) (1) @ (158.82, 1.03, -82.12) active=True; WAYPOINTS/WaypointParent_2/WP(5) (2) @ (171.71, 1.03, -83.64) active=True; WAYPOINTS/WaypointParent_2/WP(5) (3) @ (181.72, 1.03, -83.64) active=True
- Enemy/Side2_Enemies/Insurgent (11) @ (181.41, 0.29, -84.74) active=False → WAYPOINTS/WaypointParent_2/WP(6) (1) @ (181.72, 1.03, -75.20) active=True; WAYPOINTS/WaypointParent_2/WP(6) (2) @ (184.16, 1.03, -93.73) active=True; WAYPOINTS/WaypointParent_2/WP(6) (3) @ (184.16, 1.03, -116.99) active=True
- Enemy/Side2_Enemies/Insurgent (12) @ (194.44, 0.29, -84.74) active=False → WAYPOINTS/WaypointParent_2/WP(6) (4) @ (195.86, 1.03, -103.75) active=True; WAYPOINTS/WaypointParent_2/WP(6) (5) @ (195.86, 1.03, -75.46) active=True
- Enemy/Insurgent @ (46.52, 0.29, -73.00) active=True → WAYPOINTS/WaypointParent_1/WP (1) @ (36.58, 0.62, -77.91) active=True; WAYPOINTS/WaypointParent_1/WP (2) @ (57.53, 0.62, -76.80) active=True; WAYPOINTS/WaypointParent_1/WP (3) @ (66.83, 0.62, -82.32) active=True
- Enemy/Insurgent (20) @ (-11.02, 0.29, -81.00) active=True → WAYPOINTS/WaypointParent_00/WP @ (-18.38, 0.24, -81.00) active=True; WAYPOINTS/WaypointParent_00/WP2 @ (-2.30, 0.24, -81.00) active=True; WAYPOINTS/WaypointParent_00/WP1 @ (-2.30, 0.24, -90.09) active=True; WAYPOINTS/WaypointParent_00/WP1 (1) @ (11.80, 0.24, -77.00) active=True
- Enemy/Side3_Enemies/Insurgent (13) @ (209.69, 0.29, -84.74) active=False → WAYPOINTS/WaypointParent_3/WP(2) @ (205.82, 1.00, -79.58) active=True; WAYPOINTS/WaypointParent_3/WP(2) (1) @ (213.96, 1.00, -89.85) active=True; WAYPOINTS/WaypointParent_3/WP(2) (2) @ (223.77, 1.00, -89.85) active=True
- Enemy/Side3_Enemies/Insurgent (16) @ (238.57, 0.29, -73.44) active=False → WAYPOINTS/WaypointParent_3/WP(2) (9) @ (222.64, 1.00, -69.39) active=True; WAYPOINTS/WaypointParent_3/WP(2) (10) @ (232.70, 1.00, -77.02) active=True; WAYPOINTS/WaypointParent_3/WP(2) (11) @ (243.71, 1.00, -71.67) active=True
- Enemy/Side3_Enemies/Insurgent (15) @ (209.69, 0.29, -107.92) active=False → WAYPOINTS/WaypointParent_3/WP(2) (7) @ (202.26, 1.00, -109.76) active=True; WAYPOINTS/WaypointParent_3/WP(2) (8) @ (223.31, 1.00, -109.76) active=True
- Enemy/Side3_Enemies/Insurgent (14) @ (209.69, 0.29, -107.92) active=False → WAYPOINTS/WaypointParent_3/WP(2) (3) @ (223.77, 1.00, -95.98) active=True; WAYPOINTS/WaypointParent_3/WP(2) (4) @ (223.77, 1.00, -106.91) active=True; WAYPOINTS/WaypointParent_3/WP(2) (5) @ (205.54, 1.00, -106.91) active=True; WAYPOINTS/WaypointParent_3/WP(2) (6) @ (205.54, 1.00, -94.50) active=True
- Enemy/Side3_Enemies/Insurgent (18) @ (275.41, 0.29, -98.14) active=False → WAYPOINTS/WaypointParent_3/WP(2) (15) @ (272.83, 1.00, -71.67) active=True; WAYPOINTS/WaypointParent_3/WP(2) (16) @ (263.52, 1.00, -84.51) active=True; WAYPOINTS/WaypointParent_3/WP(2) (17) @ (279.35, 1.00, -95.20) active=True
- Enemy/Side3_Enemies/Insurgent (17) @ (258.48, 0.29, -73.44) active=False → WAYPOINTS/WaypointParent_3/WP(2) (12) @ (238.79, 1.00, -89.26) active=True; WAYPOINTS/WaypointParent_3/WP(2) (13) @ (256.30, 1.00, -83.99) active=True; WAYPOINTS/WaypointParent_3/WP(2) (14) @ (259.79, 1.00, -71.67) active=True
- Enemy/Side3_Enemies/Insurgent (19) @ (256.29, 0.29, -98.14) active=False → WAYPOINTS/WaypointParent_3/WP(2) (18) @ (267.46, 1.00, -102.75) active=True; WAYPOINTS/WaypointParent_3/WP(2) (20) @ (275.50, 1.00, -115.74) active=True; WAYPOINTS/WaypointParent_3/WP(2) (19) @ (247.82, 1.00, -102.75) active=True

Hiding spots: .

Extraction / reach triggers: MissionObjective/3D RightArrow @ (-42.00, 1.50, -84.40) active=False.

Dialogue: MANAGERS/DialogueManager/Dialogue - Commander @ (360.00, 640.00, 0.00) active=True | {"name":"COMMANDER","sentences":["Force your way to the warehouse and retrieve the intel box in the enemies possession."]}.

HUD: joystick=0, objective presenter=0, orbit=0, score=ScoreSystem @ (671.54, 1112.32, -0.96) active=False target=1.

NavMesh agents=23, colliders=340. Baked route reachability, collider fit, two viable approaches and duration need dedicated path/play checks; not inferred from counts.

Serialized UnityEvents, including inactive objects:

- Player/PauseCam @ (-48.21, 1.75, -83.73) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- Player/PauseCam @ (-48.21, 1.75, -83.73) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager/Dialogue - Commander.TriggerDialogue state=2
- Player/missionSecCam @ (-44.84, 0.77, -81.43) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- Player/missionSecCam @ (-44.84, 0.77, -81.43) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager/Dialogue - Commander.TriggerDialogue state=2
- Player/Health @ (-42.99, -0.53, -84.20) active=True | QuantityBhv._onTypeChanged.m_PersistentCalls.m_Calls -> Player/Bar Canvas (World)/Health Bar (World).UpdateName state=1
- Player/Health @ (-42.99, -0.53, -84.20) active=True | QuantityBhv._onAmountChanged.m_PersistentCalls.m_Calls -> Player/Bar Canvas (World)/Health Bar (World).UpdateBar state=1
- Player/Health @ (-42.99, -0.53, -84.20) active=True | QuantityBhv._onInvalidAmount.m_PersistentCalls.m_Calls -> Player/Bar Canvas (World)/Health Bar (World).FlashBar state=1
- CANVASES/PauseCanvas/PauseMenu/Image/resumeButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Resume state=2
- CANVASES/PauseCanvas/PauseMenu/Image/restartButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Restart state=2
- CANVASES/PauseCanvas/PauseMenu/Image/soundButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Sound state=2
- CANVASES/PauseCanvas/PauseMenu/Image/mainMenuButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.MainMenu state=2
- CANVASES/MissionCompleteCanvas/MissionComplete/Image/BottomSection/restartButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Restart state=2
- CANVASES/MissionCompleteCanvas/MissionComplete/Image/BottomSection/nextButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.NextLevel state=2
- CANVASES/GamOverCanvas/GameOver/Image/BottomSection/restartButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Restart state=2
- CANVASES/GamOverCanvas/GameOver/Image/BottomSection/nextButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.MainMenu state=2
- CANVASES/Canvas/TopContainer/PauseButton @ (11.40, -33.60, -63.09) active=False | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Pause state=2
- CANVASES/Canvas/AbilityUI/stealthButton @ (11.40, -33.60, -63.09) active=False | Button.m_OnClick.m_PersistentCalls.m_Calls -> Player.ExecuteAbility state=2
- CANVASES/Canvas/AbilityUI/adrenalineButton @ (11.40, -33.60, -63.09) active=False | Button.m_OnClick.m_PersistentCalls.m_Calls -> Player.ExecuteAbility state=2
- CANVASES/Canvas/CameraSwitch/switchCameraButton @ (11.40, -33.60, -63.09) active=False | Button.m_OnClick.m_PersistentCalls.m_Calls -> Player.ExecuteZoom state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube @ (74.65, 10.92, -89.10) active=True | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube @ (74.65, 10.92, -89.10) active=True | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> PlayerCamera2.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube @ (74.65, 10.92, -89.10) active=True | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> Lights.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube @ (74.65, 10.92, -89.10) active=True | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> Outside_Lighting.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube @ (74.65, 10.92, -89.10) active=True | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> Lights_3.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube @ (74.65, 10.92, -89.10) active=True | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> Side2_Enemies.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (1) @ (157.61, 10.84, -90.30) active=True | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> Lights.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (1) @ (157.61, 10.84, -90.30) active=True | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> Lights_2.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (1) @ (157.61, 10.84, -90.30) active=True | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> Outside_Lighting.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (1) @ (157.61, 10.84, -90.30) active=True | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> Lights_3.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (1) @ (157.61, 10.84, -90.30) active=True | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> Side3_Enemies.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (2) @ (31.66, 10.92, -89.10) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Outside_Lighting.SetActive state=2
- CAMERA SYSTEM/Cameras/PrologueCam2 @ (-37.57, 11.18, -82.98) active=True | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- CAMERA SYSTEM/Cameras/PrologueCam2 @ (-37.57, 11.18, -82.98) active=True | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager/Dialogue - Commander.TriggerDialogue state=2
- CAMERA SYSTEM/Cameras/PrologueCam1 @ (9.90, 21.17, -77.30) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- CAMERA SYSTEM/Cameras/PrologueCam1 @ (9.90, 21.17, -77.30) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> PrologueCam2.SetActive state=2
- CAMERA SYSTEM/Cameras/PrologueCam1 @ (9.90, 21.17, -77.30) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager/Dialogue - Commander.TriggerDialogue state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Enemy.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> PrologueCam2.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> CustomScore.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> M (1).SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> DialogueManager.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> AbilityUI.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> CameraSwitch.SetActive state=2
- MANAGERS/DialogueManager/DialogueCanvas/ContinueButton @ (360.00, 640.00, 0.00) active=False | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager.DisplayNextSentence state=2
- CustomScore @ (259.71, 2.55, -85.28) active=True | CustomScore.finalTrigger.m_PersistentCalls.m_Calls -> M (2).SetActive state=2
- CustomScore/Valebox (2) @ (259.71, 2.10, -85.28) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> CustomScore.AddScore state=2
- CustomScore/Valebox (2) @ (259.71, 2.10, -85.28) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Valebox (2).SetActive state=2
- CustomScore/Valebox @ (94.13, 2.10, -116.26) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> CustomScore.AddScore state=2
- CustomScore/Valebox @ (94.13, 2.10, -116.26) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Valebox.SetActive state=2
- CustomScore/Valebox (1) @ (180.67, 2.10, -86.12) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> CustomScore.AddScore state=2
- CustomScore/Valebox (1) @ (180.67, 2.10, -86.12) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Valebox (1).SetActive state=2
- MissionObjective/M (1) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onComplete.m_PersistentCalls.m_Calls -> ScoreSystem.OnComplete state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> 3D RightArrow.SetActive state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> M (1).SetActive state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> Chopper_Exfil.SetActive state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> Sounds (1).SetActive state=2
- MissionObjective/3D RightArrow @ (-42.00, 1.50, -84.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow @ (-42.00, 1.50, -84.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow @ (-42.00, 1.50, -84.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> missionSecCam.SetActive state=2
- MissionObjective/3D RightArrow @ (-42.00, 1.50, -84.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.MissionComplete state=2
- MissionObjective/3D RightArrow @ (-42.00, 1.50, -84.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- MissionObjective/3D RightArrow @ (-42.00, 1.50, -84.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow @ (-42.00, 1.50, -84.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MissionObjective/3D RightArrow.set_enabled state=2
- MissionObjective/3D RightArrow @ (-42.00, 1.50, -84.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MissionObjective/3D RightArrow.set_enabled state=2
- MissionObjective/3D RightArrow @ (-42.00, 1.50, -84.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- MissionObjective/3D RightArrow @ (-42.00, 1.50, -84.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Canvas.SetActive state=2
- MissionObjective/3D RightArrow @ (-42.00, 1.50, -84.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- MissionObjective/3D RightArrow @ (-42.00, 1.50, -84.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> PlayerCamera2.SetActive state=2
- ScoreSystem @ (671.54, 1112.32, -0.96) active=False | ScoreSystem.eventTaskHandler.m_PersistentCalls.m_Calls -> M (2).SetActive state=2
- ScoreSystem @ (671.54, 1112.32, -0.96) active=False | ScoreSystem.eventTaskHandler.m_PersistentCalls.m_Calls -> M (1).SetActive state=2

## LTA_008 — VOCAL CORD VORTEX

Scene: `Assets/Scenes/VOCAL CORD VORTEX.unity` · GUID `4558d5441be7b409ab4a79b0d70a8602` · release=True · missing components=0

[Native before capture](MissionDesignCaptures/LTA_008-before.png)

Player entry: Player @ (-10.00, -0.53, -91.00) active=True.

Authored objectives (required/optional status inferred only from bindings; legacy text has no optional metadata):

- `MissionObjective/M (1) @ (0.00, 0.00, 0.00) active=False`: Objective(1/2): Eliminate all enemy operatives. | timer=11 presenter=True
- `MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False`: Objective(2/2): Go back to exfil | timer=11 presenter=True

Guards and authored routes:

- Enemy/Insurgent (21) @ (21.04, 0.29, -66.94) active=True → WaypointContainer/WP0 @ (-4.00, 0.00, -71.00) active=True; WaypointContainer/WP0 (1) @ (7.40, 0.00, -79.10) active=True; WaypointContainer/WP0 (2) @ (7.40, 0.00, -90.50) active=True
- Enemy/Insurgent (20) @ (5.22, 0.29, -112.30) active=True → WaypointContainer/WP0 (3) @ (7.40, 0.00, -120.10) active=True; WaypointContainer/WP0 (4) @ (7.40, 0.00, -100.51) active=True; WaypointContainer/WP0 (5) @ (-1.84, 0.00, -101.82) active=True
- Enemy/Insurgent (19) @ (15.18, 0.29, -79.80) active=True → WaypointContainer/WP0 (6) @ (13.30, 0.00, -101.82) active=True; WaypointContainer/WP0 (7) @ (25.40, 0.00, -97.20) active=True
- Enemy/Insurgent (18) @ (20.88, 0.29, -104.50) active=True → WaypointContainer/WP0 (8) @ (25.40, 0.00, -85.80) active=True; WaypointContainer/WP0 (9) @ (13.38, 0.00, -70.92) active=True
- Enemy/Insurgent (16) @ (85.18, 0.29, -84.60) active=True → WaypointContainer/WP0 (13) @ (64.20, 0.00, -98.20) active=True; WaypointContainer/WP0 (14) @ (84.50, 0.00, -84.50) active=True; WaypointContainer/WP0 (15) @ (87.40, 0.00, -100.60) active=True
- Enemy/Insurgent (22) @ (88.48, 0.29, -106.00) active=True → WaypointContainer/WP0 (16) @ (79.30, 0.00, -112.10) active=True; WaypointContainer/WP0 (17) @ (93.20, 0.00, -118.70) active=True; WaypointContainer/WP0 (18) @ (93.20, 0.00, -134.40) active=True
- Enemy/Insurgent (23) @ (85.18, 0.29, -140.80) active=True → WaypointContainer/WP0 (19) @ (83.80, 0.00, -138.40) active=True; WaypointContainer/WP0 (20) @ (81.40, 0.00, -154.50) active=True; WaypointContainer/WP0 (21) @ (83.70, 0.00, -169.10) active=True
- Enemy/Insurgent (24) @ (55.04, 0.29, -147.60) active=True → WaypointContainer/WP0 (22) @ (73.50, 0.00, -140.50) active=True; WaypointContainer/WP0 (23) @ (64.70, 0.00, -165.20) active=True; WaypointContainer/WP0 (24) @ (56.50, 0.00, -140.90) active=True
- Enemy/Insurgent (25) @ (100.18, 0.29, -141.00) active=True → WaypointContainer/WP0 (25) @ (93.30, 0.00, -138.60) active=True; WaypointContainer/WP0 (26) @ (103.80, 0.00, -142.20) active=True; WaypointContainer/WP0 (27) @ (107.20, 0.00, -154.30) active=True; WaypointContainer/WP0 (28) @ (103.50, 0.00, -165.30) active=True
- Enemy/Insurgent (27) @ (125.88, 0.29, -140.60) active=True → WaypointContainer/WP0 (31) @ (121.00, 0.00, -138.30) active=True; WaypointContainer/WP0 (32) @ (123.50, 0.00, -158.40) active=True
- Enemy/Insurgent (15) @ (103.68, 0.29, -92.00) active=True → WaypointContainer/WP0 (33) @ (92.80, 0.00, -92.20) active=True; WaypointContainer/WP0 (34) @ (112.90, 0.00, -97.60) active=True
- Enemy/Insurgent (29) @ (168.88, 0.29, -95.50) active=True → WaypointContainer/WP0 (38) @ (157.70, 0.00, -84.60) active=True; WaypointContainer/WP0 (39) @ (178.40, 0.00, -97.20) active=True; WaypointContainer/WP0 (40) @ (201.90, 0.00, -97.20) active=True
- Enemy/Insurgent (30) @ (192.38, 0.29, -108.90) active=True → WaypointContainer/WP0 (41) @ (187.60, 0.00, -86.90) active=True; WaypointContainer/WP0 (42) @ (194.10, 0.00, -122.20) active=True
- Enemy/Insurgent (31) @ (194.18, 0.29, -132.40) active=True → WaypointContainer/WP0 (43) @ (194.10, 0.00, -139.60) active=True; WaypointContainer/WP0 (44) @ (194.10, 0.00, -161.20) active=True
- Enemy/Insurgent (37) @ (211.58, 0.29, -164.50) active=True → WaypointContainer/WP0 (47) @ (212.50, 0.00, -178.60) active=True; WaypointContainer/WP0 (48) @ (212.50, 0.00, -161.10) active=True
- Enemy/Insurgent (38) @ (194.28, 0.29, -183.00) active=True → WaypointContainer/WP0 (49) @ (194.20, 0.00, -178.60) active=True; WaypointContainer/WP0 (50) @ (192.80, 0.00, -196.90) active=True; WaypointContainer/WP0 (51) @ (196.10, 0.00, -210.10) active=True
- Enemy/Insurgent (32) @ (135.98, 0.29, -71.40) active=True → WaypointContainer/WP0 (52) @ (140.40, 0.00, -79.70) active=True; WaypointContainer/WP0 (53) @ (144.00, 0.00, -67.70) active=True; WaypointContainer/WP0 (54) @ (133.40, 0.00, -54.60) active=True
- Enemy/Insurgent (33) @ (133.08, 0.29, -46.20) active=True → WaypointContainer/WP0 (55) @ (140.20, 0.00, -45.10) active=True; WaypointContainer/WP0 (56) @ (149.40, 0.00, -39.60) active=True; WaypointContainer/WP0 (57) @ (140.00, 0.00, -31.20) active=True
- Enemy/Insurgent (39) @ (133.08, 0.29, -28.80) active=True → WaypointContainer/WP0 (58) @ (129.80, 0.00, -31.20) active=True; WaypointContainer/WP0 (59) @ (152.80, 0.00, -31.20) active=True; WaypointContainer/WP0 (60) @ (132.60, 0.00, -21.50) active=True
- Enemy/Insurgent (40) @ (133.08, 0.29, -17.94) active=True → WaypointContainer/WP0 (61) @ (132.60, 1.01, -12.80) active=True; WaypointContainer/WP0 (62) @ (146.94, 1.01, -12.80) active=True; WaypointContainer/WP0 (63) @ (117.37, 1.01, 1.65) active=True
- Enemy/Insurgent (41) @ (161.81, 0.29, 1.33) active=True → WaypointContainer/WP0 (64) @ (152.79, 1.01, 1.65) active=True; WaypointContainer/WP0 (65) @ (167.37, 1.01, -4.66) active=True; WaypointContainer/WP0 (66) @ (161.43, 1.01, 18.19) active=True
- Enemy/Insurgent (42) @ (135.10, 0.29, 14.50) active=True → WaypointContainer/WP0 (67) @ (133.95, 1.01, 10.21) active=True; WaypointContainer/WP0 (68) @ (133.95, 1.01, 32.65) active=True
- Enemy/Insurgent (43) @ (135.10, 0.29, 37.80) active=True → WaypointContainer/WP0 (69) @ (129.89, 1.01, 38.87) active=True; WaypointContainer/WP0 (70) @ (142.71, 1.01, 48.49) active=True
- Enemy/Insurgent (44) @ (163.48, 0.29, 17.55) active=True → WaypointContainer/WP0 (71) @ (161.46, 1.01, 27.34) active=True; WaypointContainer/WP0 (72) @ (168.20, 1.01, 47.80) active=True

Hiding spots: .

Extraction / reach triggers: CustomScore/Hostage @ (223.05, 0.25, -63.76) active=False; MissionObjective/3D RightArrow @ (136.63, 2.63, -83.10) active=False; MissionObjective/3D RightArrow/3D RightArrow @ (136.63, 2.63, -83.10) active=False.

Dialogue: MANAGERS/DialogueManager/Dialogue - Commander @ (360.00, 640.00, 0.00) active=True | {"name":"COMMANDER","sentences":["The enemy base is heavily guarded with high alert operatives. ","Your mission is to rid the island of all the opposition for our troops to head in and establish command."]}.

HUD: joystick=1, objective presenter=1, orbit=1, score=ScoreSystem @ (671.54, 1112.32, -0.96) active=True target=24.

NavMesh agents=28, colliders=351. Baked route reachability, collider fit, two viable approaches and duration need dedicated path/play checks; not inferred from counts.

Serialized UnityEvents, including inactive objects:

- Player/PauseCam @ (-4.78, 1.75, -91.47) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- Player/PauseCam @ (-4.78, 1.75, -91.47) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager/Dialogue - Commander.TriggerDialogue state=2
- Player/missionSecCam @ (-8.77, 13.71, -92.42) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- Player/missionSecCam @ (-8.77, 13.71, -92.42) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager/Dialogue - Commander.TriggerDialogue state=2
- Player/Health @ (-10.00, -0.53, -91.00) active=True | QuantityBhv._onTypeChanged.m_PersistentCalls.m_Calls -> Player/Bar Canvas (World)/Health Bar (World).UpdateName state=1
- Player/Health @ (-10.00, -0.53, -91.00) active=True | QuantityBhv._onAmountChanged.m_PersistentCalls.m_Calls -> Player/Bar Canvas (World)/Health Bar (World).UpdateBar state=1
- Player/Health @ (-10.00, -0.53, -91.00) active=True | QuantityBhv._onInvalidAmount.m_PersistentCalls.m_Calls -> Player/Bar Canvas (World)/Health Bar (World).FlashBar state=1
- CANVASES/PauseCanvas/PauseMenu/Image/resumeButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Resume state=2
- CANVASES/PauseCanvas/PauseMenu/Image/restartButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Restart state=2
- CANVASES/PauseCanvas/PauseMenu/Image/soundButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Sound state=2
- CANVASES/PauseCanvas/PauseMenu/Image/mainMenuButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.MainMenu state=2
- CANVASES/MissionCompleteCanvas/MissionComplete/Image/BottomSection/restartButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Restart state=2
- CANVASES/MissionCompleteCanvas/MissionComplete/Image/BottomSection/nextButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.NextLevel state=2
- CANVASES/GamOverCanvas/GameOver/Image/BottomSection/restartButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Restart state=2
- CANVASES/GamOverCanvas/GameOver/Image/BottomSection/nextButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.MainMenu state=2
- CANVASES/Canvas/TopContainer/PauseButton @ (11.40, -33.60, -63.09) active=False | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Pause state=2
- CANVASES/Canvas/BottomContainer/switchCameraButton @ (11.40, -33.60, -63.09) active=False | Button.m_OnClick.m_PersistentCalls.m_Calls -> Player.ExecuteZoom state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube @ (76.50, 10.92, -89.10) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> PlayerCamera2.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube @ (76.50, 10.92, -89.10) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> Directional Light.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube @ (76.50, 10.92, -89.10) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube @ (76.50, 10.92, -89.10) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> Lights_2.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (1) @ (199.24, 10.84, -90.30) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> Lights_2.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (1) @ (199.24, 10.84, -90.30) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> Directional Light.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (1) @ (199.24, 10.84, -90.30) active=False | TriggerEvent.stayTrigger.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (2) @ (33.04, 10.92, -89.10) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Directional Light.SetActive state=2
- CAMERA SYSTEM/Cameras/PrologueCam2 @ (42.66, 3.30, -101.66) active=True | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- CAMERA SYSTEM/Cameras/PrologueCam2 @ (42.66, 3.30, -101.66) active=True | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager/Dialogue - Commander.TriggerDialogue state=2
- CAMERA SYSTEM/Cameras/PrologueCam1 @ (9.90, 21.17, -77.30) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- CAMERA SYSTEM/Cameras/PrologueCam1 @ (9.90, 21.17, -77.30) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> PrologueCam2.SetActive state=2
- CAMERA SYSTEM/Cameras/PrologueCam1 @ (9.90, 21.17, -77.30) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager/Dialogue - Commander.TriggerDialogue state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> PrologueCam2.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> CustomScore.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> M (1).SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> DialogueManager.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> BottomContainer.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> ScoreSystem.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> switchCameraButton.SetActive state=2
- MANAGERS/DialogueManager/DialogueCanvas/ContinueButton @ (360.00, 640.00, 0.00) active=False | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager.DisplayNextSentence state=2
- CustomScore @ (259.71, 2.55, -85.28) active=False | CustomScore.finalTrigger.m_PersistentCalls.m_Calls -> M (2).SetActive state=2
- CustomScore/Valebox (2) @ (259.71, 2.10, -85.28) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> MISSING.AddScore state=2
- CustomScore/Valebox (2) @ (259.71, 2.10, -85.28) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Valebox (2).SetActive state=2
- CustomScore/Valebox (2) @ (259.71, 2.10, -85.28) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> CustomScore.AddScore state=2
- CustomScore/Valebox (2) @ (259.71, 2.10, -85.28) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Valebox (2).SetActive state=2
- CustomScore/Valebox @ (95.26, 2.10, -87.44) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> MISSING.AddScore state=2
- CustomScore/Valebox @ (95.26, 2.10, -87.44) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Valebox.SetActive state=2
- CustomScore/Valebox @ (95.26, 2.10, -87.44) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> CustomScore.AddScore state=2
- CustomScore/Valebox @ (95.26, 2.10, -87.44) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Valebox.SetActive state=2
- CustomScore/Hostage @ (223.05, 0.25, -63.76) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2
- CustomScore/Hostage @ (223.05, 0.25, -63.76) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> CustomScore/Hostage.set_enabled state=2
- CustomScore/Hostage @ (223.05, 0.25, -63.76) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2
- CustomScore/Valebox (1) @ (180.67, 2.10, -86.12) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> MISSING.AddScore state=2
- CustomScore/Valebox (1) @ (180.67, 2.10, -86.12) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Valebox (1).SetActive state=2
- CustomScore/Valebox (1) @ (180.67, 2.10, -86.12) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> CustomScore.AddScore state=2
- CustomScore/Valebox (1) @ (180.67, 2.10, -86.12) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Valebox (1).SetActive state=2
- MissionObjective/M (1) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onComplete.m_PersistentCalls.m_Calls -> ScoreSystem.OnComplete state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> 3D RightArrow.SetActive state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> M (1).SetActive state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> Chopper_Exfil.SetActive state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> Sounds (1).SetActive state=2
- MissionObjective/3D RightArrow @ (136.63, 2.63, -83.10) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow @ (136.63, 2.63, -83.10) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow @ (136.63, 2.63, -83.10) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> missionSecCam.SetActive state=2
- MissionObjective/3D RightArrow @ (136.63, 2.63, -83.10) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.MissionComplete state=2
- MissionObjective/3D RightArrow @ (136.63, 2.63, -83.10) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- MissionObjective/3D RightArrow @ (136.63, 2.63, -83.10) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow @ (136.63, 2.63, -83.10) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MissionObjective/3D RightArrow.set_enabled state=2
- MissionObjective/3D RightArrow @ (136.63, 2.63, -83.10) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MissionObjective/3D RightArrow.set_enabled state=2
- MissionObjective/3D RightArrow @ (136.63, 2.63, -83.10) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- MissionObjective/3D RightArrow @ (136.63, 2.63, -83.10) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Canvas.SetActive state=2
- MissionObjective/3D RightArrow @ (136.63, 2.63, -83.10) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- MissionObjective/3D RightArrow @ (136.63, 2.63, -83.10) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> PlayerCamera2.SetActive state=2
- MissionObjective/3D RightArrow/3D RightArrow @ (136.63, 2.63, -83.10) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow/3D RightArrow @ (136.63, 2.63, -83.10) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow/3D RightArrow @ (136.63, 2.63, -83.10) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> missionSecCam.SetActive state=2
- MissionObjective/3D RightArrow/3D RightArrow @ (136.63, 2.63, -83.10) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.MissionComplete state=2
- MissionObjective/3D RightArrow/3D RightArrow @ (136.63, 2.63, -83.10) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- MissionObjective/3D RightArrow/3D RightArrow @ (136.63, 2.63, -83.10) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow/3D RightArrow @ (136.63, 2.63, -83.10) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MissionObjective/3D RightArrow/3D RightArrow.set_enabled state=2
- MissionObjective/3D RightArrow/3D RightArrow @ (136.63, 2.63, -83.10) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MissionObjective/3D RightArrow/3D RightArrow.set_enabled state=2
- MissionObjective/3D RightArrow/3D RightArrow @ (136.63, 2.63, -83.10) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- MissionObjective/3D RightArrow/3D RightArrow @ (136.63, 2.63, -83.10) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Canvas.SetActive state=2
- MissionObjective/3D RightArrow/3D RightArrow @ (136.63, 2.63, -83.10) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- MissionObjective/3D RightArrow/3D RightArrow @ (136.63, 2.63, -83.10) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> PlayerCamera2.SetActive state=2
- ScoreSystem @ (671.54, 1112.32, -0.96) active=True | ScoreSystem.eventTaskHandler.m_PersistentCalls.m_Calls -> M (2).SetActive state=2
- ScoreSystem @ (671.54, 1112.32, -0.96) active=True | ScoreSystem.eventTaskHandler.m_PersistentCalls.m_Calls -> M (1).SetActive state=2

## LTA_009 — SILENT WHIRLWIND

Scene: `Assets/Scenes/SILENT WHIRLWIND.unity` · GUID `9d13ea9f696d04b1db0f21a689131e84` · release=True · missing components=0

[Native before capture](MissionDesignCaptures/LTA_009-before.png)

Player entry: Player @ (35.19, -0.53, -237.84) active=True.

Authored objectives (required/optional status inferred only from bindings; legacy text has no optional metadata):

- `MissionObjective/M (1) @ (0.00, 0.00, 0.00) active=False`: Objective(1/1): Force your way to the EXFIL. | timer=11 presenter=True
- `MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False`: Objective(2/2): Go back to exfil | timer=11 presenter=True

Guards and authored routes:

- Enemy/Insurgent (13) @ (112.40, 0.29, -381.80) active=True → Waypoint_Parent/Island_2/WP1 (14) @ (87.30, 0.00, -367.60) active=True; Waypoint_Parent/Island_2/WP1 (15) @ (111.90, 0.00, -367.60) active=True
- Enemy/Insurgent (14) @ (70.40, 0.29, -371.60) active=True → Waypoint_Parent/Island_2/WP1 (12) @ (67.00, 0.00, -383.00) active=True; Waypoint_Parent/Island_2/WP1 (13) @ (67.00, 0.00, -370.80) active=True
- Enemy/Insurgent (15) @ (62.20, 0.29, -385.60) active=True → Waypoint_Parent/Island_2/WP1 (9) @ (41.38, 0.00, -417.80) active=True; Waypoint_Parent/Island_2/WP1 (10) @ (58.30, 0.00, -417.80) active=True; Waypoint_Parent/Island_2/WP1 (11) @ (67.00, 0.00, -404.70) active=True
- Enemy/Insurgent (16) @ (55.90, 0.29, -367.10) active=True → Waypoint_Parent/Island_2/WP1 (6) @ (47.10, 0.00, -366.10) active=True; Waypoint_Parent/Island_2/WP1 (7) @ (31.20, 0.00, -392.80) active=True; Waypoint_Parent/Island_2/WP1 (8) @ (31.20, 0.00, -408.50) active=True
- Enemy/Insurgent (18) @ (37.90, 0.29, -357.50) active=True → Waypoint_Parent/Island_2/WP1 (3) @ (22.40, 0.00, -369.10) active=True; Waypoint_Parent/Island_2/WP1 (4) @ (27.60, 0.00, -382.70) active=True; Waypoint_Parent/Island_2/WP1 (5) @ (41.50, 0.00, -382.70) active=True
- Enemy/Insurgent (19) @ (112.40, 0.29, -409.30) active=True → Waypoint_Parent/Island_2/WP1 (16) @ (119.00, 0.00, -386.70) active=True; Waypoint_Parent/Island_2/WP1 (17) @ (119.00, 0.00, -403.20) active=True; Waypoint_Parent/Island_2/WP1 (18) @ (107.70, 0.00, -417.80) active=True
- Enemy/Insurgent (20) @ (123.50, 0.29, -430.20) active=True → Waypoint_Parent/Island_2/WP1 (19) @ (135.50, 0.00, -427.00) active=True; Waypoint_Parent/Island_2/WP1 (20) @ (135.50, 0.00, -449.50) active=True
- Enemy/Insurgent (21) @ (137.80, 0.29, -460.20) active=True → Waypoint_Parent/Island_2/WP1 (21) @ (155.20, 0.00, -439.70) active=True; Waypoint_Parent/Island_2/WP1 (22) @ (155.20, 0.00, -459.10) active=True
- Enemy/Insurgent (22) @ (38.70, 0.29, -321.80) active=True → Waypoint_Parent/Island_2/WP1 (23) @ (40.20, 0.00, -329.00) active=True; Waypoint_Parent/Island_2/WP1 (24) @ (36.80, 0.00, -318.00) active=True; Waypoint_Parent/Island_2/WP1 (25) @ (36.80, 0.00, -305.90) active=True
- Enemy/Insurgent (23) @ (66.87, 0.29, -280.04) active=True → Waypoint_Parent/Island_2/WP1 (29) @ (28.00, 0.00, -285.10) active=True; Waypoint_Parent/Island_2/WP1 (30) @ (48.90, 0.00, -280.10) active=True; Waypoint_Parent/Island_2/WP1 (31) @ (64.02, 0.00, -280.10) active=True; Waypoint_Parent/Island_2/WP1 (32) @ (61.50, 0.00, -270.50) active=True
- Enemy/Insurgent (24) @ (58.40, 0.29, -254.30) active=True → Waypoint_Parent/Island_2/WP1 (33) @ (64.90, 0.00, -260.30) active=True; Waypoint_Parent/Island_2/WP1 (34) @ (53.90, 0.00, -260.30) active=True; Waypoint_Parent/Island_2/WP1 (35) @ (53.90, 0.00, -254.30) active=True; Waypoint_Parent/Island_2/WP1 (36) @ (53.90, 0.00, -247.00) active=True
- Enemy/Insurgent (25) @ (58.40, 0.29, -237.20) active=True → Waypoint_Parent/Island_2/WP1 (37) @ (65.40, 0.00, -243.80) active=True; Waypoint_Parent/Island_2/WP1 (38) @ (65.40, 0.00, -234.50) active=True; Waypoint_Parent/Island_2/WP1 (39) @ (51.90, 0.00, -234.50) active=True
- Enemy/Insurgent (26) @ (14.70, 0.29, -237.20) active=True → Waypoint_Parent/Island_2/WP1 (40) @ (6.70, 0.00, -239.60) active=True; Waypoint_Parent/Island_2/WP1 (41) @ (19.30, 0.00, -251.50) active=True; Waypoint_Parent/Island_2/WP1 (42) @ (19.30, 0.00, -270.70) active=True

Hiding spots: .

Extraction / reach triggers: MissionObjective/3D RightArrow @ (-42.00, 1.50, -84.40) active=False; MissionObjective/3D RightArrow (1) @ (108.30, 1.50, -465.40) active=False; Hostage @ (-33.05, -0.09, -83.07) active=False.

Dialogue: MANAGERS/DialogueManager/Dialogue - Commander @ (360.00, 640.00, 0.00) active=True | {"name":"COMMANDER","sentences":["Clear the island of these terrorists.","Force your way to the other side of the island. I have exfil waiting to bring you home.\nStay Safe."]}.

HUD: joystick=1, objective presenter=1, orbit=1, score=ScoreSystem @ (671.54, 1112.32, -0.96) active=True target=13.

NavMesh agents=31, colliders=430. Baked route reachability, collider fit, two viable approaches and duration need dedicated path/play checks; not inferred from counts.

Serialized UnityEvents, including inactive objects:

- CAMERA SYSTEM/CameraTriggerParent/Cube @ (-8.58, 10.92, -85.47) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube @ (-8.58, 10.92, -85.47) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> PlayerCamera2.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube @ (-8.58, 10.92, -85.47) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube @ (-8.58, 10.92, -85.47) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Spotlights_2.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (1) @ (-12.77, 10.92, -85.47) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (1) @ (-12.77, 10.92, -85.47) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> PlayerCamera2.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (1) @ (-12.77, 10.92, -85.47) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (1) @ (-12.77, 10.92, -85.47) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Spotlights_2.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (2) @ (40.74, 10.92, -145.32) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (2) @ (40.74, 10.92, -145.32) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> PlayerCamera2.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (2) @ (40.74, 10.92, -145.32) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (2) @ (40.74, 10.92, -145.32) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Spotlights_2.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (3) @ (40.74, 10.92, -148.72) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (3) @ (40.74, 10.92, -148.72) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> PlayerCamera2.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (3) @ (40.74, 10.92, -148.72) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (3) @ (40.74, 10.92, -148.72) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Spotlights_2.SetActive state=2
- CAMERA SYSTEM/Cameras/PrologueCam2 @ (64.76, 2.46, -235.63) active=True | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- CAMERA SYSTEM/Cameras/PrologueCam2 @ (64.76, 2.46, -235.63) active=True | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager/Dialogue - Commander.TriggerDialogue state=2
- CAMERA SYSTEM/Cameras/PrologueCam1 @ (9.90, 21.17, -77.30) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- CAMERA SYSTEM/Cameras/PrologueCam1 @ (9.90, 21.17, -77.30) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> PrologueCam2.SetActive state=2
- CAMERA SYSTEM/Cameras/PrologueCam1 @ (9.90, 21.17, -77.30) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager/Dialogue - Commander.TriggerDialogue state=2
- CANVASES/PauseCanvas/PauseMenu/Image/resumeButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Resume state=2
- CANVASES/PauseCanvas/PauseMenu/Image/restartButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Restart state=2
- CANVASES/PauseCanvas/PauseMenu/Image/soundButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Sound state=2
- CANVASES/PauseCanvas/PauseMenu/Image/mainMenuButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.MainMenu state=2
- CANVASES/MissionCompleteCanvas/MissionComplete/Image/BottomSection/restartButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Restart state=2
- CANVASES/MissionCompleteCanvas/MissionComplete/Image/BottomSection/nextButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.NextLevel state=2
- CANVASES/GamOverCanvas/GameOver/Image/BottomSection/restartButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Restart state=2
- CANVASES/GamOverCanvas/GameOver/Image/BottomSection/nextButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.MainMenu state=2
- CANVASES/Canvas/TopContainer/PauseButton @ (11.40, -33.60, -63.09) active=False | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Pause state=2
- CANVASES/Canvas/BottomContainer/switchCameraButton @ (11.40, -33.60, -63.09) active=False | Button.m_OnClick.m_PersistentCalls.m_Calls -> Player.ExecuteZoom state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Enemy.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> PrologueCam2.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> M (1).SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> DialogueManager.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> BottomContainer.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> ScoreSystem.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Collectibles.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> switchCameraButton.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Bar Canvas (World).SetActive state=2
- MANAGERS/DialogueManager/DialogueCanvas/ContinueButton @ (360.00, 640.00, 0.00) active=False | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager.DisplayNextSentence state=2
- Triggers/CubeTrigger @ (38.53, 1.60, -165.55) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> 2nd_Island.SetActive state=2
- Triggers/CubeTrigger @ (38.53, 1.60, -165.55) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2
- Triggers/CubeTrigger (1) @ (38.53, 1.60, -204.30) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2
- Triggers/CubeTrigger (1) @ (38.53, 1.60, -204.30) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2
- Triggers/CubeTrigger (1) @ (38.53, 1.60, -204.30) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2
- Triggers/CubeTrigger (2) @ (38.53, 1.60, -154.50) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2
- Triggers/CubeTrigger (2) @ (38.53, 1.60, -154.50) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2
- Triggers/CubeTrigger (2) @ (38.53, 1.60, -154.50) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2
- CustomScore @ (259.71, 2.55, -85.28) active=False | CustomScore.finalTrigger.m_PersistentCalls.m_Calls -> M (2).SetActive state=2
- CustomScore/Valebox @ (26.31, 2.10, -91.28) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> MISSING.AddScore state=2
- CustomScore/Valebox @ (26.31, 2.10, -91.28) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Valebox.SetActive state=2
- CustomScore/Valebox @ (26.31, 2.10, -91.28) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> CustomScore.AddScore state=2
- CustomScore/Valebox @ (26.31, 2.10, -91.28) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Valebox.SetActive state=2
- CustomScore/Valebox (1) @ (0.41, 2.10, -159.11) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> MISSING.AddScore state=2
- CustomScore/Valebox (1) @ (0.41, 2.10, -159.11) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Valebox (1).SetActive state=2
- CustomScore/Valebox (1) @ (0.41, 2.10, -159.11) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> CustomScore.AddScore state=2
- CustomScore/Valebox (1) @ (0.41, 2.10, -159.11) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Valebox (1).SetActive state=2
- MissionObjective/M (1) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onComplete.m_PersistentCalls.m_Calls -> ScoreSystem.OnComplete state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> M (1).SetActive state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> Chopper_Exfil.SetActive state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> 3D RightArrow (1).SetActive state=2
- MissionObjective/3D RightArrow @ (-42.00, 1.50, -84.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow @ (-42.00, 1.50, -84.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow @ (-42.00, 1.50, -84.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> missionSecCam.SetActive state=2
- MissionObjective/3D RightArrow @ (-42.00, 1.50, -84.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.MissionComplete state=2
- MissionObjective/3D RightArrow @ (-42.00, 1.50, -84.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- MissionObjective/3D RightArrow @ (-42.00, 1.50, -84.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow @ (-42.00, 1.50, -84.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MissionObjective/3D RightArrow.set_enabled state=2
- MissionObjective/3D RightArrow @ (-42.00, 1.50, -84.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MissionObjective/3D RightArrow.set_enabled state=2
- MissionObjective/3D RightArrow @ (-42.00, 1.50, -84.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- MissionObjective/3D RightArrow @ (-42.00, 1.50, -84.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Canvas.SetActive state=2
- MissionObjective/3D RightArrow @ (-42.00, 1.50, -84.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- MissionObjective/3D RightArrow @ (-42.00, 1.50, -84.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> PlayerCamera2.SetActive state=2
- MissionObjective/3D RightArrow (1) @ (108.30, 1.50, -465.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow (1) @ (108.30, 1.50, -465.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow (1) @ (108.30, 1.50, -465.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> missionSecCam.SetActive state=2
- MissionObjective/3D RightArrow (1) @ (108.30, 1.50, -465.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.MissionComplete state=2
- MissionObjective/3D RightArrow (1) @ (108.30, 1.50, -465.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- MissionObjective/3D RightArrow (1) @ (108.30, 1.50, -465.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow (1) @ (108.30, 1.50, -465.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MissionObjective/3D RightArrow (1).set_enabled state=2
- MissionObjective/3D RightArrow (1) @ (108.30, 1.50, -465.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MissionObjective/3D RightArrow (1).set_enabled state=2
- MissionObjective/3D RightArrow (1) @ (108.30, 1.50, -465.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- MissionObjective/3D RightArrow (1) @ (108.30, 1.50, -465.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Canvas.SetActive state=2
- MissionObjective/3D RightArrow (1) @ (108.30, 1.50, -465.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- MissionObjective/3D RightArrow (1) @ (108.30, 1.50, -465.40) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> PlayerCamera2.SetActive state=2
- ScoreSystem @ (671.54, 1112.32, -0.96) active=True | ScoreSystem.eventTaskHandler.m_PersistentCalls.m_Calls -> M (2).SetActive state=2
- ScoreSystem @ (671.54, 1112.32, -0.96) active=True | ScoreSystem.eventTaskHandler.m_PersistentCalls.m_Calls -> M (1).SetActive state=2
- Player/PauseCam @ (29.97, 1.75, -237.37) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- Player/PauseCam @ (29.97, 1.75, -237.37) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager/Dialogue - Commander.TriggerDialogue state=2
- Player/missionSecCam @ (33.34, 0.77, -235.07) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- Player/missionSecCam @ (33.34, 0.77, -235.07) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager/Dialogue - Commander.TriggerDialogue state=2
- Player/Health @ (35.19, -0.53, -237.84) active=True | QuantityBhv._onTypeChanged.m_PersistentCalls.m_Calls -> Player/Bar Canvas (World)/Health Bar (World).UpdateName state=1
- Player/Health @ (35.19, -0.53, -237.84) active=True | QuantityBhv._onAmountChanged.m_PersistentCalls.m_Calls -> Player/Bar Canvas (World)/Health Bar (World).UpdateBar state=1
- Player/Health @ (35.19, -0.53, -237.84) active=True | QuantityBhv._onInvalidAmount.m_PersistentCalls.m_Calls -> Player/Bar Canvas (World)/Health Bar (World).FlashBar state=1
- Hostage @ (-33.05, -0.09, -83.07) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2
- Hostage @ (-33.05, -0.09, -83.07) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Hostage.set_enabled state=2
- Hostage @ (-33.05, -0.09, -83.07) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2

## LTA_010 — ARCANE BREEZE

Scene: `Assets/Scenes/ARCANE BREEZE.unity` · GUID `1452a7254419044ff838546930b69500` · release=True · missing components=0

[Native before capture](MissionDesignCaptures/LTA_010-before.png)

Player entry: Player @ (-42.99, -0.53, -84.20) active=True.

Authored objectives (required/optional status inferred only from bindings; legacy text has no optional metadata):

- `MissionObjective/M (1) @ (0.00, 0.00, 0.00) active=False`: Objective(1/1): Force your way to the bridge. | timer=11 presenter=True
- `MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False`: Objective(2/2): Go back to exfil | timer=11 presenter=True

Guards and authored routes:

- Enemy/Insurgent (20) @ (8.10, 0.29, -158.46) active=True → WaypointParent/Island1_WP/WP11 @ (25.70, 0.34, -156.10) active=True; WaypointParent/Island1_WP/WP11 @ (5.90, 0.34, -156.10) active=True
- Enemy/Insurgent (1) @ (18.50, 0.29, -68.10) active=True → WaypointParent/Island1_WP/WP1 @ (-0.70, 0.34, -72.44) active=True; WaypointParent/Island1_WP/WP1 @ (13.55, 0.34, -68.71) active=True; WaypointParent/Island1_WP/WP1 @ (10.59, 0.34, -82.40) active=True
- Enemy/Insurgent (2) @ (28.60, 0.29, -85.10) active=True → WaypointParent/Island1_WP/WP2 @ (10.59, 0.34, -95.30) active=True; WaypointParent/Island1_WP/WP2 @ (23.50, 0.34, -95.30) active=True; WaypointParent/Island1_WP/WP2 @ (23.50, 0.34, -83.70) active=True
- Enemy/Insurgent (3) @ (30.90, 0.29, -110.30) active=True → WaypointParent/Island1_WP/WP3 @ (33.49, 0.34, -95.57) active=True; WaypointParent/Island1_WP/WP3 @ (33.49, 0.34, -111.40) active=True
- Enemy/Insurgent (4) @ (50.00, 0.29, -67.40) active=True → WaypointParent/Island1_WP/WP5 @ (34.50, 0.34, -68.95) active=True; WaypointParent/Island1_WP/WP5 @ (44.70, 0.34, -64.60) active=True; WaypointParent/Island1_WP/WP5 @ (47.80, 0.34, -78.80) active=True
- Enemy/Insurgent (5) @ (66.90, 0.29, -71.00) active=True → WaypointParent/Island1_WP/WP6 @ (53.40, 0.34, -68.50) active=True; WaypointParent/Island1_WP/WP6 @ (63.70, 0.34, -68.50) active=True; WaypointParent/Island1_WP/WP6 @ (63.70, 0.34, -56.70) active=True
- Enemy/Insurgent (6) @ (83.50, 0.29, -68.40) active=True → WaypointParent/Island1_WP/WP7 @ (74.80, 0.34, -73.10) active=True; WaypointParent/Island1_WP/WP7 @ (80.80, 0.34, -61.90) active=True
- Enemy/Insurgent (8) @ (59.30, 0.29, -101.59) active=True → WaypointParent/Island1_WP/WP9 @ (73.90, 0.34, -84.70) active=True; WaypointParent/Island1_WP/WP9 @ (64.40, 0.34, -100.50) active=True; WaypointParent/Island1_WP/WP9 @ (50.10, 0.34, -100.50) active=True
- Enemy/Insurgent @ (2.84, 0.29, -85.10) active=True → WaypointParent/Island1_WP/WP0 @ (-15.98, 0.34, -82.90) active=True; WaypointParent/Island1_WP/WP0 @ (-0.70, 0.34, -82.90) active=True
- Enemy/Insurgent (7) @ (51.60, 0.29, -84.19) active=True → WaypointParent/Island1_WP/WP8 @ (45.51, 0.34, -87.45) active=True; WaypointParent/Island1_WP/WP8 @ (55.01, 0.34, -87.45) active=True; WaypointParent/Island1_WP/WP8 @ (34.45, 0.34, -87.45) active=True
- Enemy/Insurgent (9) @ (32.00, 0.29, -130.30) active=True → WaypointParent/Island1_WP/WP10 @ (24.30, 0.34, -141.70) active=True; WaypointParent/Island1_WP/WP10 @ (6.40, 0.34, -141.70) active=True; WaypointParent/Island1_WP/WP10 @ (-7.00, 0.34, -156.10) active=True
- Enemy/Insurgent (10) @ (37.90, 0.29, -165.77) active=True → WaypointParent/Bridge_WP/WP1 @ (37.02, 0.34, -158.03) active=True; WaypointParent/Bridge_WP/WP1 (1) @ (42.22, 0.34, -181.80) active=True
- Enemy/Insurgent (11) @ (37.90, 0.29, -183.08) active=False → WaypointParent/Bridge_WP/WP1 (4) @ (42.02, 0.34, -209.00) active=True; WaypointParent/Bridge_WP/WP1 (5) @ (35.12, 0.34, -209.00) active=True
- Enemy/Insurgent (12) @ (37.90, 0.29, -202.89) active=True → WaypointParent/Island1_WP/WP10 @ (24.30, 0.34, -141.70) active=True; WaypointParent/Island1_WP/WP10 @ (6.40, 0.34, -141.70) active=True; WaypointParent/Island1_WP/WP10 @ (-7.00, 0.34, -156.10) active=True
- Enemy/Insurgent (13) @ (31.40, 0.29, -216.79) active=True → WaypointParent/Island2_WP/WP1 (6) @ (35.12, 0.34, -216.20) active=True; WaypointParent/Island2_WP/WP1 (7) @ (45.32, 0.34, -223.00) active=True
- Enemy/Insurgent (14) @ (31.80, 0.29, -238.40) active=False → WaypointParent/Island2_WP/WP1 (8) @ (32.12, 0.34, -224.30) active=True; WaypointParent/Island2_WP/WP1 (9) @ (32.12, 0.34, -234.10) active=True
- Enemy/Insurgent (15) @ (22.00, 0.29, -245.70) active=True → WaypointParent/Island2_WP/WP1 (10) @ (33.92, 0.34, -253.40) active=True; WaypointParent/Island2_WP/WP1 (11) @ (23.02, 0.34, -235.40) active=True
- Enemy/Insurgent (16) @ (8.10, 0.29, -252.80) active=True → WaypointParent/Island2_WP/WP1 (12) @ (23.02, 0.34, -259.60) active=True; WaypointParent/Island2_WP/WP1 (13) @ (7.52, 0.34, -259.60) active=True; WaypointParent/Island2_WP/WP1 (14) @ (9.62, 0.34, -236.70) active=True
- Enemy/Insurgent (17) @ (37.90, 0.29, -281.90) active=True → WaypointParent/Island2_WP/WP1 (15) @ (23.32, 0.34, -279.70) active=True; WaypointParent/Island2_WP/WP1 (16) @ (40.62, 0.34, -279.70) active=True
- Enemy/Insurgent (18) @ (37.90, 0.29, -305.50) active=True → WaypointParent/Island2_WP/WP1 (17) @ (40.62, 0.34, -290.00) active=True; WaypointParent/Island2_WP/WP1 (18) @ (40.62, 0.34, -305.60) active=True

Hiding spots: .

Extraction / reach triggers: MissionObjective/3D RightArrow @ (39.10, 1.50, -329.00) active=False; Hostage @ (-33.05, -0.09, -83.07) active=True.

Dialogue: MANAGERS/DialogueManager/Dialogue - Commander @ (360.00, 640.00, 0.00) active=True | {"name":"COMMANDER","sentences":["Get the hostage out of the island unharmed.","The weather is not entirely good for this Ops.\nMake do with what you have, that is what you were trained for."]}.

HUD: joystick=1, objective presenter=1, orbit=1, score=ScoreSystem @ (671.54, 1112.32, -0.96) active=False target=18.

NavMesh agents=22, colliders=352. Baked route reachability, collider fit, two viable approaches and duration need dedicated path/play checks; not inferred from counts.

Serialized UnityEvents, including inactive objects:

- CAMERA SYSTEM/CameraTriggerParent/Cube @ (-8.58, 10.92, -85.47) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube @ (-8.58, 10.92, -85.47) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> PlayerCamera2.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube @ (-8.58, 10.92, -85.47) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Spotlights_1.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube @ (-8.58, 10.92, -85.47) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Spotlights_2.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (1) @ (-12.77, 10.92, -85.47) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (1) @ (-12.77, 10.92, -85.47) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> PlayerCamera2.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (1) @ (-12.77, 10.92, -85.47) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Spotlights_1.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (1) @ (-12.77, 10.92, -85.47) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Spotlights_2.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (2) @ (40.74, 10.92, -145.32) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (2) @ (40.74, 10.92, -145.32) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> PlayerCamera2.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (2) @ (40.74, 10.92, -145.32) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Spotlights_1.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (2) @ (40.74, 10.92, -145.32) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Spotlights_2.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (3) @ (40.74, 10.92, -148.72) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (3) @ (40.74, 10.92, -148.72) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> PlayerCamera2.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (3) @ (40.74, 10.92, -148.72) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Spotlights_1.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (3) @ (40.74, 10.92, -148.72) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Spotlights_2.SetActive state=2
- CAMERA SYSTEM/Cameras/PrologueCam2 @ (-36.98, 5.10, -78.39) active=True | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- CAMERA SYSTEM/Cameras/PrologueCam2 @ (-36.98, 5.10, -78.39) active=True | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager/Dialogue - Commander.TriggerDialogue state=2
- CAMERA SYSTEM/Cameras/PrologueCam1 @ (9.90, 21.17, -77.30) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- CAMERA SYSTEM/Cameras/PrologueCam1 @ (9.90, 21.17, -77.30) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> PrologueCam2.SetActive state=2
- CAMERA SYSTEM/Cameras/PrologueCam1 @ (9.90, 21.17, -77.30) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager/Dialogue - Commander.TriggerDialogue state=2
- CANVASES/PauseCanvas/PauseMenu/Image/resumeButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Resume state=2
- CANVASES/PauseCanvas/PauseMenu/Image/restartButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Restart state=2
- CANVASES/PauseCanvas/PauseMenu/Image/soundButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Sound state=2
- CANVASES/PauseCanvas/PauseMenu/Image/mainMenuButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.MainMenu state=2
- CANVASES/MissionCompleteCanvas/MissionComplete/Image/BottomSection/restartButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Restart state=2
- CANVASES/MissionCompleteCanvas/MissionComplete/Image/BottomSection/nextButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.NextLevel state=2
- CANVASES/GamOverCanvas/GameOver/Image/BottomSection/restartButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Restart state=2
- CANVASES/GamOverCanvas/GameOver/Image/BottomSection/nextButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.MainMenu state=2
- CANVASES/Canvas/TopContainer/PauseButton @ (11.40, -33.60, -63.09) active=False | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Pause state=2
- CANVASES/Canvas/BottomContainer/switchCameraButton @ (11.40, -33.60, -63.09) active=False | Button.m_OnClick.m_PersistentCalls.m_Calls -> Player.ExecuteZoom state=2
- CubeTrigger @ (38.53, 1.60, -165.55) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> 2nd_Island.SetActive state=2
- CubeTrigger @ (38.53, 1.60, -165.55) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2
- CubeTrigger (1) @ (38.53, 1.60, -204.30) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> 1st_Island.SetActive state=2
- CubeTrigger (1) @ (38.53, 1.60, -204.30) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> FireFX.SetActive state=2
- CubeTrigger (1) @ (38.53, 1.60, -204.30) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2
- CubeTrigger (2) @ (38.53, 1.60, -154.50) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> 1st_Island.SetActive state=2
- CubeTrigger (2) @ (38.53, 1.60, -154.50) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> FireFX.SetActive state=2
- CustomScore @ (259.71, 2.55, -85.28) active=False | CustomScore.finalTrigger.m_PersistentCalls.m_Calls -> M (2).SetActive state=2
- CustomScore/Valebox @ (26.31, 2.10, -91.28) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> MISSING.AddScore state=2
- CustomScore/Valebox @ (26.31, 2.10, -91.28) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Valebox.SetActive state=2
- CustomScore/Valebox @ (26.31, 2.10, -91.28) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> CustomScore.AddScore state=2
- CustomScore/Valebox @ (26.31, 2.10, -91.28) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Valebox.SetActive state=2
- CustomScore/Valebox (1) @ (0.41, 2.10, -159.11) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> MISSING.AddScore state=2
- CustomScore/Valebox (1) @ (0.41, 2.10, -159.11) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Valebox (1).SetActive state=2
- CustomScore/Valebox (1) @ (0.41, 2.10, -159.11) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> CustomScore.AddScore state=2
- CustomScore/Valebox (1) @ (0.41, 2.10, -159.11) active=False | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Valebox (1).SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Enemy.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> PrologueCam2.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> CustomScore.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> M (1).SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> DialogueManager.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> BottomContainer.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> ScoreSystem.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> switchCameraButton.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Bar Canvas (World).SetActive state=2
- MANAGERS/DialogueManager/DialogueCanvas/ContinueButton @ (360.00, 640.00, 0.00) active=False | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager.DisplayNextSentence state=2
- MissionObjective/M (1) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onComplete.m_PersistentCalls.m_Calls -> ScoreSystem.OnComplete state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> M (1).SetActive state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> Chopper_Exfil.SetActive state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> 3D RightArrow.SetActive state=2
- MissionObjective/3D RightArrow @ (39.10, 1.50, -329.00) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow @ (39.10, 1.50, -329.00) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow @ (39.10, 1.50, -329.00) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> missionSecCam.SetActive state=2
- MissionObjective/3D RightArrow @ (39.10, 1.50, -329.00) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.MissionComplete state=2
- MissionObjective/3D RightArrow @ (39.10, 1.50, -329.00) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- MissionObjective/3D RightArrow @ (39.10, 1.50, -329.00) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow @ (39.10, 1.50, -329.00) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MissionObjective/3D RightArrow.set_enabled state=2
- MissionObjective/3D RightArrow @ (39.10, 1.50, -329.00) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MissionObjective/3D RightArrow.set_enabled state=2
- MissionObjective/3D RightArrow @ (39.10, 1.50, -329.00) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- MissionObjective/3D RightArrow @ (39.10, 1.50, -329.00) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Canvas.SetActive state=2
- MissionObjective/3D RightArrow @ (39.10, 1.50, -329.00) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- MissionObjective/3D RightArrow @ (39.10, 1.50, -329.00) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> PlayerCamera2.SetActive state=2
- ScoreSystem @ (671.54, 1112.32, -0.96) active=False | ScoreSystem.eventTaskHandler.m_PersistentCalls.m_Calls -> M (1).SetActive state=2
- ScoreSystem @ (671.54, 1112.32, -0.96) active=False | ScoreSystem.eventTaskHandler.m_PersistentCalls.m_Calls -> M (2).SetActive state=2
- Player/PauseCam @ (-48.21, 1.75, -83.73) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- Player/PauseCam @ (-48.21, 1.75, -83.73) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager/Dialogue - Commander.TriggerDialogue state=2
- Player/missionSecCam @ (-44.84, 0.77, -81.43) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- Player/missionSecCam @ (-44.84, 0.77, -81.43) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager/Dialogue - Commander.TriggerDialogue state=2
- Player/Health @ (-42.99, -0.53, -84.20) active=True | QuantityBhv._onTypeChanged.m_PersistentCalls.m_Calls -> Player/Bar Canvas (World)/Health Bar (World).UpdateName state=1
- Player/Health @ (-42.99, -0.53, -84.20) active=True | QuantityBhv._onAmountChanged.m_PersistentCalls.m_Calls -> Player/Bar Canvas (World)/Health Bar (World).UpdateBar state=1
- Player/Health @ (-42.99, -0.53, -84.20) active=True | QuantityBhv._onInvalidAmount.m_PersistentCalls.m_Calls -> Player/Bar Canvas (World)/Health Bar (World).FlashBar state=1
- Hostage @ (-33.05, -0.09, -83.07) active=True | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2
- Hostage @ (-33.05, -0.09, -83.07) active=True | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Hostage.set_enabled state=2

## LTA_011 — KEYBOARD KAMIKAZE 1

Scene: `Assets/Scenes/KEYBOARD KAMIKAZE 1.unity` · GUID `756d4e463b652450c8e624ba7613550e` · release=False · missing components=0

[Native before capture](MissionDesignCaptures/LTA_011-before.png)

Player entry: Player @ (-20.00, 0.00, -26.00) active=True.

Authored objectives (required/optional status inferred only from bindings; legacy text has no optional metadata):

- `MissionObjective/M (1) @ (0.00, 0.00, 0.00) active=True`: Objective(1/2): Infiltrate the Signals campus. Eliminate all seven enemy operatives. | timer=30 presenter=True
- `MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False`: Objective(2/2): Campus secured. Return to the green extraction point beside the helipad. | timer=30 presenter=True

Guards and authored routes:

- Enemy/Insurgent (19) @ (7.00, 0.00, -2.00) active=True → KEYBOARD | Signals compound/04 Guard patrol routes/G03 / 01 @ (7.00, 0.00, -2.00) active=True; KEYBOARD | Signals compound/04 Guard patrol routes/G03 / 02 @ (7.00, 0.00, 7.00) active=True; KEYBOARD | Signals compound/04 Guard patrol routes/G03 / 03 @ (1.00, 0.00, 8.00) active=True
- Enemy/Insurgent (18) @ (-25.00, 0.00, -5.00) active=True → KEYBOARD | Signals compound/04 Guard patrol routes/G02 / 01 @ (-25.00, 0.00, -5.00) active=True; KEYBOARD | Signals compound/04 Guard patrol routes/G02 / 02 @ (-18.00, 0.00, -5.00) active=True; KEYBOARD | Signals compound/04 Guard patrol routes/G02 / 03 @ (-18.00, 0.00, 4.00) active=True
- Enemy/Insurgent (17) @ (-4.00, 0.00, -15.00) active=True → KEYBOARD | Signals compound/04 Guard patrol routes/G01 / 01 @ (-4.00, 0.00, -15.00) active=True; KEYBOARD | Signals compound/04 Guard patrol routes/G01 / 02 @ (3.00, 0.00, -15.00) active=True; KEYBOARD | Signals compound/04 Guard patrol routes/G01 / 03 @ (3.00, 0.00, -8.00) active=True
- Enemy/Insurgent (22) @ (20.00, 0.00, -8.00) active=True → KEYBOARD | Signals compound/04 Guard patrol routes/G04 / 01 @ (20.00, 0.00, -8.00) active=True; KEYBOARD | Signals compound/04 Guard patrol routes/G04 / 02 @ (20.00, 0.00, 2.00) active=True; KEYBOARD | Signals compound/04 Guard patrol routes/G04 / 03 @ (20.00, 0.00, 10.00) active=True
- Enemy/Insurgent (23) @ (28.00, 0.00, 24.00) active=True → KEYBOARD | Signals compound/04 Guard patrol routes/G05 / 01 @ (28.00, 0.00, 24.00) active=True; KEYBOARD | Signals compound/04 Guard patrol routes/G05 / 02 @ (20.00, 0.00, 24.00) active=True; KEYBOARD | Signals compound/04 Guard patrol routes/G05 / 03 @ (20.00, 0.00, 31.00) active=True
- Enemy/Insurgent (24) @ (-10.00, 0.00, 19.00) active=True → KEYBOARD | Signals compound/04 Guard patrol routes/G06 / 01 @ (-10.00, 0.00, 19.00) active=True; KEYBOARD | Signals compound/04 Guard patrol routes/G06 / 02 @ (-10.00, 0.00, 29.00) active=True; KEYBOARD | Signals compound/04 Guard patrol routes/G06 / 03 @ (-5.00, 0.00, 34.00) active=True
- Enemy/Insurgent (26) @ (13.50, 0.00, 20.00) active=True → KEYBOARD | Signals compound/04 Guard patrol routes/G07 / 01 @ (13.50, 0.00, 20.00) active=True; KEYBOARD | Signals compound/04 Guard patrol routes/G07 / 02 @ (13.50, 0.00, 34.00) active=True; KEYBOARD | Signals compound/04 Guard patrol routes/G07 / 03 @ (6.00, 0.00, 34.00) active=True

Hiding spots: .

Extraction / reach triggers: MissionObjective/3D RightArrow @ (73.60, 2.00, -179.68) active=False.

Dialogue: MANAGERS/DialogueManager/Dialogue - Commander @ (360.00, 640.00, 0.00) active=True | {"name":"COMMANDER","sentences":["The enemy base is heavily guarded with high alert operatives. ","Your mission is to rid the office of all the opposition for our troops to head in and establish command."]}.

HUD: joystick=1, objective presenter=1, orbit=1, score=ScoreSystem @ (671.54, 1112.32, -0.96) active=True target=7.

NavMesh agents=8, colliders=885. Baked route reachability, collider fit, two viable approaches and duration need dedicated path/play checks; not inferred from counts.

Serialized UnityEvents, including inactive objects:

- Player/PauseCam @ (-19.53, 2.28, -20.78) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- Player/PauseCam @ (-19.53, 2.28, -20.78) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager/Dialogue - Commander.TriggerDialogue state=2
- Player/missionSecCam @ (-18.58, 14.24, -24.77) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- Player/missionSecCam @ (-18.58, 14.24, -24.77) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager/Dialogue - Commander.TriggerDialogue state=2
- Player/Health @ (-20.00, 0.00, -26.00) active=True | QuantityBhv._onTypeChanged.m_PersistentCalls.m_Calls -> Player/Bar Canvas (World)/Health Bar (World).UpdateName state=1
- Player/Health @ (-20.00, 0.00, -26.00) active=True | QuantityBhv._onAmountChanged.m_PersistentCalls.m_Calls -> Player/Bar Canvas (World)/Health Bar (World).UpdateBar state=1
- Player/Health @ (-20.00, 0.00, -26.00) active=True | QuantityBhv._onInvalidAmount.m_PersistentCalls.m_Calls -> Player/Bar Canvas (World)/Health Bar (World).FlashBar state=1
- CANVASES/PauseCanvas/PauseMenu/Image/resumeButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Resume state=2
- CANVASES/PauseCanvas/PauseMenu/Image/restartButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Restart state=2
- CANVASES/PauseCanvas/PauseMenu/Image/soundButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Sound state=2
- CANVASES/PauseCanvas/PauseMenu/Image/mainMenuButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.MainMenu state=2
- CANVASES/MissionCompleteCanvas/MissionComplete/Image/BottomSection/restartButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Restart state=2
- CANVASES/MissionCompleteCanvas/MissionComplete/Image/BottomSection/nextButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.NextLevel state=2
- CANVASES/GamOverCanvas/GameOver/Image/BottomSection/restartButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Restart state=2
- CANVASES/GamOverCanvas/GameOver/Image/BottomSection/nextButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.MainMenu state=2
- CANVASES/Canvas/TopContainer/PauseButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Pause state=2
- CANVASES/Canvas/BottomContainer/switchCameraButton @ (11.40, -33.60, -63.09) active=False | Button.m_OnClick.m_PersistentCalls.m_Calls -> Player.ExecuteZoom state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> M (1).SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> DialogueManager.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> BottomContainer.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> ScoreSystem.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> switchCameraButton.SetActive state=2
- MANAGERS/DialogueManager/DialogueCanvas/ContinueButton @ (360.00, 640.00, 0.00) active=False | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager.DisplayNextSentence state=2
- MissionObjective/M (1) @ (0.00, 0.00, 0.00) active=True | MissionObjective.onComplete.m_PersistentCalls.m_Calls -> KEYBOARD | Signals compound.EnableExtraction state=2
- MissionObjective/3D RightArrow @ (73.60, 2.00, -179.68) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow @ (73.60, 2.00, -179.68) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow @ (73.60, 2.00, -179.68) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> missionSecCam.SetActive state=2
- MissionObjective/3D RightArrow @ (73.60, 2.00, -179.68) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.MissionComplete state=2
- MissionObjective/3D RightArrow @ (73.60, 2.00, -179.68) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- MissionObjective/3D RightArrow @ (73.60, 2.00, -179.68) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow @ (73.60, 2.00, -179.68) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MissionObjective/3D RightArrow.set_enabled state=2
- MissionObjective/3D RightArrow @ (73.60, 2.00, -179.68) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MissionObjective/3D RightArrow.set_enabled state=2
- MissionObjective/3D RightArrow @ (73.60, 2.00, -179.68) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2
- MissionObjective/3D RightArrow @ (73.60, 2.00, -179.68) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Canvas.SetActive state=2
- MissionObjective/3D RightArrow @ (73.60, 2.00, -179.68) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- MissionObjective/3D RightArrow @ (73.60, 2.00, -179.68) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MISSING.SetActive state=2

## LTA_012 — ALVEOLI ABYSS

Scene: `Assets/Scenes/ALVEOLI ABYSS.unity` · GUID `37c86e377b25549a781d3066e951cd64` · release=True · missing components=6

[Native before capture](MissionDesignCaptures/LTA_012-before.png)

Player entry: Player @ (-124.60, -0.53, -28.90) active=True.

Authored objectives (required/optional status inferred only from bindings; legacy text has no optional metadata):

- `MissionObjective/M (1) @ (0.00, 0.00, 0.00) active=False`: Objective(1/2): Retrieve the packages in the warehouse | timer=11 presenter=True
- `MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False`: Objective(2/2): Go back to exfil | timer=11 presenter=True

Guards and authored routes:

- Enemy/Insurgent (21) @ (48.68, 0.29, -27.70) active=True → Waypoint Manager/Waypoint 54 @ (54.59, -0.51, -33.82) active=True; Waypoint Manager/Waypoint 55 @ (43.21, -0.52, -20.79) active=True; Waypoint Manager/Waypoint 56 @ (32.85, -0.51, -33.37) active=True
- Enemy/Insurgent (1) @ (16.18, 0.29, -29.40) active=True → Waypoint Manager/Waypoint 57 @ (26.32, -0.52, -20.96) active=True; Waypoint Manager/Waypoint 58 @ (23.04, -0.19, -33.42) active=True; Waypoint Manager/Waypoint 59 @ (12.02, 0.41, -33.81) active=True
- Enemy/Insurgent @ (5.18, 0.29, -39.90) active=True → Waypoint Manager/Waypoint 60 @ (6.65, 0.41, -41.65) active=True; Waypoint Manager/Waypoint 61 @ (-8.44, 0.41, -47.81) active=True; Waypoint Manager/Waypoint 62 @ (-6.38, -0.19, -26.48) active=True
- Enemy/Insurgent (18) @ (-7.62, 0.29, -36.50) active=True → Waypoint Manager/Waypoint 63 @ (5.00, -0.24, -12.90) active=True; Waypoint Manager/Waypoint 64 @ (20.19, -0.25, -11.24) active=True
- Enemy/Insurgent (9) @ (-0.02, 0.29, -17.30) active=True → Waypoint Manager/Waypoint 65 @ (0.90, -0.10, -28.82) active=True; Waypoint Manager/Waypoint 66 @ (-3.52, -0.19, -17.79) active=True; Waypoint Manager/Waypoint 67 @ (-2.26, -0.27, -10.50) active=True
- Enemy/Insurgent (20) @ (16.28, 0.29, -19.20) active=True → Waypoint Manager/Waypoint 68 @ (-13.14, 0.42, -12.06) active=True; Waypoint Manager/Waypoint 69 @ (-12.55, -0.26, -26.86) active=True
- Enemy/Insurgent (2) @ (-32.62, 0.29, -26.70) active=True → Waypoint Manager/Waypoint 70 @ (-21.81, 9.02, -14.02) active=True; Waypoint Manager/Waypoint 71 @ (-26.96, 6.26, -23.93) active=True; Waypoint Manager/Waypoint 72 @ (-35.14, 8.31, -14.32) active=True
- Enemy/Insurgent (3) @ (-49.22, 0.29, -27.40) active=True → Waypoint Manager/Waypoint 73 @ (-46.82, -0.37, -25.63) active=True; Waypoint Manager/Waypoint 74 @ (-54.98, -0.18, -35.15) active=True; Waypoint Manager/Waypoint 75 @ (-66.51, -0.16, -40.73) active=True
- Enemy/Insurgent (4) @ (-58.82, 0.29, -22.60) active=True → Waypoint Manager/Waypoint 76 @ (-64.31, -0.08, -25.88) active=True; Waypoint Manager/Waypoint 77 @ (-61.13, -0.13, -17.41) active=True; Waypoint Manager/Waypoint 78 @ (-56.05, -0.19, -11.99) active=True
- Enemy/Insurgent (5) @ (-78.92, 0.29, -32.00) active=True → Waypoint Manager/Waypoint 79 @ (-76.37, 0.01, -28.75) active=True; Waypoint Manager/Waypoint 80 @ (-78.27, -0.14, -39.65) active=True; Waypoint Manager/Waypoint 81 @ (-77.23, -0.12, -17.07) active=True
- Enemy/Insurgent (6) @ (-93.12, 0.29, -37.00) active=True → Waypoint Manager/Waypoint 82 @ (-83.92, -0.23, -11.29) active=True; Waypoint Manager/Waypoint 83 @ (-93.60, -0.20, -18.55) active=True; Waypoint Manager/Waypoint 84 @ (-91.76, -0.22, -29.65) active=True
- Enemy/Insurgent (8) @ (-92.12, 0.29, -18.60) active=True → Waypoint Manager/Waypoint 85 @ (-92.29, -0.20, -39.64) active=True; Waypoint Manager/Waypoint 86 @ (-104.79, -0.09, -20.02) active=True
- Enemy/Insurgent (13) @ (64.88, 0.29, -24.90) active=True → Waypoint Manager/Waypoint 90 @ (63.39, -0.24, -20.72) active=True; Waypoint Manager/Waypoint 91 @ (63.07, -0.20, -30.04) active=True; Waypoint Manager/Waypoint 92 @ (79.06, -0.04, -36.46) active=True
- Enemy/Insurgent (17) @ (89.48, 0.29, -26.10) active=True → Waypoint Manager/Waypoint 93 @ (89.40, -0.16, -25.97) active=True; Waypoint Manager/Waypoint 94 @ (91.13, -0.10, -48.15) active=True; Waypoint Manager/Waypoint 95 @ (70.89, -0.14, -51.63) active=True
- Enemy/Insurgent (15) @ (62.38, 0.29, -49.90) active=True → Waypoint Manager/Waypoint 96 @ (60.83, -0.25, -53.29) active=True; Waypoint Manager/Waypoint 97 @ (58.79, -0.25, -69.55) active=True; Waypoint Manager/Waypoint 98 @ (66.65, -0.17, -69.83) active=True
- Enemy/Insurgent (7) @ (79.05, 0.29, -72.09) active=True → Waypoint Manager/Waypoint 99 @ (71.82, -0.10, -75.53) active=True; Waypoint Manager/Waypoint 100 @ (84.57, -0.12, -72.57) active=True; Waypoint Manager/Waypoint 101 @ (91.46, -0.25, -60.84) active=True
- Enemy/Insurgent (14) @ (87.18, 0.29, -75.70) active=True → Waypoint Manager/Waypoint 102 @ (77.17, -0.03, -86.40) active=True; Waypoint Manager/Waypoint 103 @ (93.00, -0.16, -76.53) active=True; Waypoint Manager/Waypoint 104 @ (105.35, -0.16, -70.34) active=True
- Enemy/Insurgent (10) @ (117.70, 0.29, -82.67) active=True → Waypoint Manager/Waypoint 105 @ (103.58, -0.15, -86.88) active=True; Waypoint Manager/Waypoint 106 @ (116.65, -0.01, -88.87) active=True; Waypoint Manager/Waypoint 107 @ (122.95, -0.06, -77.54) active=True; Waypoint Manager/Waypoint 108 @ (113.16, -0.16, -69.45) active=True; Waypoint Manager/Waypoint 109 @ (114.32, -0.28, -60.06) active=True
- Enemy/Insurgent (11) @ (111.28, 0.29, 31.70) active=False → 
- Enemy/Insurgent (19) @ (213.56, 0.29, -98.14) active=False → 
- Enemy/Insurgent (16) @ (195.84, 0.29, -73.44) active=False → 
- Enemy/Insurgent (12) @ (151.71, 0.29, -84.74) active=False → 
- Insurgent @ (-42.33, -0.04, -87.26) active=False → MISSING; MISSING; MISSING

Hiding spots: .

Extraction / reach triggers: CustomScore/Valebox (2) @ (-69.59, 2.10, -121.38) active=False; CustomScore/Valebox @ (19.71, 2.10, -18.32) active=False; CustomScore/Valebox (1) @ (-49.79, 2.10, 35.83) active=False; MissionObjective/3D RightArrow @ (-64.37, 1.79, -41.05) active=False.

Dialogue: MANAGERS/DialogueManager/Dialogue - Commander @ (360.00, 640.00, 0.00) active=True | {"name":"COMMANDER","sentences":["Take out all enemy extremists."]}.

HUD: joystick=1, objective presenter=1, orbit=1, score=ScoreSystem @ (671.54, 1112.32, -0.96) active=True target=18.

NavMesh agents=27, colliders=271. Baked route reachability, collider fit, two viable approaches and duration need dedicated path/play checks; not inferred from counts.

Serialized UnityEvents, including inactive objects:

- Player/PauseCam @ (-129.82, 1.75, -28.43) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- Player/PauseCam @ (-129.82, 1.75, -28.43) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager/Dialogue - Commander.TriggerDialogue state=2
- Player/missionSecCam @ (-126.45, 0.77, -26.13) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- Player/missionSecCam @ (-126.45, 0.77, -26.13) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager/Dialogue - Commander.TriggerDialogue state=2
- Player/Health @ (-124.60, -0.53, -28.90) active=True | QuantityBhv._onTypeChanged.m_PersistentCalls.m_Calls -> Player/Bar Canvas (World)/Health Bar (World).UpdateName state=1
- Player/Health @ (-124.60, -0.53, -28.90) active=True | QuantityBhv._onAmountChanged.m_PersistentCalls.m_Calls -> Player/Bar Canvas (World)/Health Bar (World).UpdateBar state=1
- Player/Health @ (-124.60, -0.53, -28.90) active=True | QuantityBhv._onInvalidAmount.m_PersistentCalls.m_Calls -> Player/Bar Canvas (World)/Health Bar (World).FlashBar state=1
- CANVASES/PauseCanvas/PauseMenu/Image/resumeButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Resume state=2
- CANVASES/PauseCanvas/PauseMenu/Image/restartButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Restart state=2
- CANVASES/PauseCanvas/PauseMenu/Image/soundButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Sound state=2
- CANVASES/PauseCanvas/PauseMenu/Image/mainMenuButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.MainMenu state=2
- CANVASES/MissionCompleteCanvas/MissionComplete/Image/BottomSection/restartButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Restart state=2
- CANVASES/MissionCompleteCanvas/MissionComplete/Image/BottomSection/nextButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.NextLevel state=2
- CANVASES/GamOverCanvas/GameOver/Image/BottomSection/restartButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Restart state=2
- CANVASES/GamOverCanvas/GameOver/Image/BottomSection/nextButton @ (11.40, -33.60, -63.09) active=True | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.MainMenu state=2
- CANVASES/Canvas/TopContainer/PauseButton @ (11.40, -33.60, -63.09) active=False | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.Pause state=2
- CANVASES/Canvas/BottomContainer/switchCameraButton @ (11.40, -33.60, -63.09) active=False | Button.m_OnClick.m_PersistentCalls.m_Calls -> Player.ExecuteZoom state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube @ (-31.56, 10.92, -63.57) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Lights.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube @ (-31.56, 10.92, -63.57) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Lights_3.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (1) @ (-62.46, 10.92, -92.77) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Lights_2.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (1) @ (-62.46, 10.92, -92.77) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Lights_3.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (2) @ (-15.96, 10.92, -48.87) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Lights_2.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (3) @ (-0.66, 10.92, -34.37) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Lights.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (3) @ (-0.66, 10.92, -34.37) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Lights_3.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (4) @ (-25.36, -2.71, 0.03) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Lights_3.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (6) @ (-13.36, -2.71, -5.97) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Lights_2.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (5) @ (-51.06, -2.71, 19.43) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Lights_2.SetActive state=2
- CAMERA SYSTEM/CameraTriggerParent/Cube (5) @ (-51.06, -2.71, 19.43) active=True | TriggerEvent.enterTrigger.m_PersistentCalls.m_Calls -> Lights.SetActive state=2
- CAMERA SYSTEM/Cameras/PrologueCam2 @ (-60.90, 8.07, -29.74) active=True | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- CAMERA SYSTEM/Cameras/PrologueCam2 @ (-60.90, 8.07, -29.74) active=True | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager/Dialogue - Commander.TriggerDialogue state=2
- CAMERA SYSTEM/Cameras/PrologueCam1 @ (9.90, 21.17, -77.30) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> DialogueCanvas.SetActive state=2
- CAMERA SYSTEM/Cameras/PrologueCam1 @ (9.90, 21.17, -77.30) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> PrologueCam2.SetActive state=2
- CAMERA SYSTEM/Cameras/PrologueCam1 @ (9.90, 21.17, -77.30) active=False | CameraTrigger.trigger.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager/Dialogue - Commander.TriggerDialogue state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Enemy.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> PrologueCam2.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> CustomScore.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> M (1).SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> DialogueManager.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> BottomContainer.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> switchCameraButton.SetActive state=2
- MANAGERS/DialogueManager @ (360.00, 640.00, 0.00) active=True | DialogueManager.dialogueOnEnd.m_PersistentCalls.m_Calls -> ScoreSystem.set_enabled state=2
- MANAGERS/DialogueManager/DialogueCanvas/ContinueButton @ (360.00, 640.00, 0.00) active=False | Button.m_OnClick.m_PersistentCalls.m_Calls -> MANAGERS/DialogueManager.DisplayNextSentence state=2
- CustomScore @ (259.71, 2.55, -85.28) active=False | CustomScore.finalTrigger.m_PersistentCalls.m_Calls -> M (2).SetActive state=2
- CustomScore/Valebox (2) @ (-69.59, 2.10, -121.38) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> CustomScore.AddScore state=2
- CustomScore/Valebox (2) @ (-69.59, 2.10, -121.38) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Valebox (2).SetActive state=2
- CustomScore/Valebox @ (19.71, 2.10, -18.32) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> CustomScore.AddScore state=2
- CustomScore/Valebox @ (19.71, 2.10, -18.32) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Valebox.SetActive state=2
- CustomScore/Valebox (1) @ (-49.79, 2.10, 35.83) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> CustomScore.AddScore state=2
- CustomScore/Valebox (1) @ (-49.79, 2.10, 35.83) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Valebox (1).SetActive state=2
- MissionObjective/M (1) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onComplete.m_PersistentCalls.m_Calls -> ScoreSystem.OnComplete state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> 3D RightArrow.SetActive state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> M (1).SetActive state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> Chopper_Exfil.SetActive state=2
- MissionObjective/M (2) @ (0.00, 0.00, 0.00) active=False | MissionObjective.onStart.m_PersistentCalls.m_Calls -> Sounds (1).SetActive state=2
- MissionObjective/3D RightArrow @ (-64.37, 1.79, -41.05) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow @ (-64.37, 1.79, -41.05) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow @ (-64.37, 1.79, -41.05) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> missionSecCam.SetActive state=2
- MissionObjective/3D RightArrow @ (-64.37, 1.79, -41.05) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MANAGERS/GameManager.MissionComplete state=2
- MissionObjective/3D RightArrow @ (-64.37, 1.79, -41.05) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- MissionObjective/3D RightArrow @ (-64.37, 1.79, -41.05) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Player.set_enabled state=2
- MissionObjective/3D RightArrow @ (-64.37, 1.79, -41.05) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MissionObjective/3D RightArrow.set_enabled state=2
- MissionObjective/3D RightArrow @ (-64.37, 1.79, -41.05) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MissionObjective/3D RightArrow.set_enabled state=2
- MissionObjective/3D RightArrow @ (-64.37, 1.79, -41.05) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> PlayerCamera.SetActive state=2
- MissionObjective/3D RightArrow @ (-64.37, 1.79, -41.05) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> Canvas.SetActive state=2
- MissionObjective/3D RightArrow @ (-64.37, 1.79, -41.05) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> MinimapSystem.SetActive state=2
- MissionObjective/3D RightArrow @ (-64.37, 1.79, -41.05) active=False | ArrowTrigger.onTrigger.m_PersistentCalls.m_Calls -> PlayerCamera2.SetActive state=2
- ScoreSystem @ (671.54, 1112.32, -0.96) active=True | ScoreSystem.eventTaskHandler.m_PersistentCalls.m_Calls -> M (2).SetActive state=2
- ScoreSystem @ (671.54, 1112.32, -0.96) active=True | ScoreSystem.eventTaskHandler.m_PersistentCalls.m_Calls -> M (1).SetActive state=2


## Authoring constraints and conflicts

Baseline branch `Solana`, commit `177399d39280ae597e0e9253656deb2dd3c91436`; clean working tree at task start. Unity 6000.2.6f2. All 12 catalog scenes were inspected natively before any scene edits, including disabled Keyboard as read-only. Relevant GUIDs, captures, inactive callbacks and narrative are recorded above and in `Logs/mission-design-audit.json`.

- Paper Trail, Windpipe, Memo, Vocal Cord and Alveoli have explicit clearance dialogue. Preserve it; the proposed non-clearance retrieval/target flavours cannot replace those orders without narrative review. Paper's retrieval adapter can be optional alongside the required eight guards.
- Genesis briefing names a singular target despite its six-guard kill counter; a designated-actor interpretation is narratively compatible, subject to actor and route validation.
- Voicebox explicitly orders intel recovery, not sabotage. Preserve its three authored packages and use an intel-relocation complication; do not invent a communications target or rewrite the commander's dialogue. Its excluded mixed-case HUD must be tested directly.
- Sinus and Arcane explicitly mention a hostage. The existing NpcFollow manipulates PlayerScript/NavMeshAgent directly, lacks pause/terminal/obstruction/death guards, and cannot establish safe escort support. Escort remains pending; do not silently substitute a completed rescue claim.
- Several inactive legacy UnityEvents have missing targets. They are listed above; do not globally delete events or rebuild scenes to erase this historical data.
- Keyboard remains disabled in both the catalog and Build Settings. Never enable or rebuild it in this pass. Historical 67-check/44-path reports are not new acceptance evidence.
- Initial read-only NavMesh probes are in `Logs/mission-design-path-baseline-raw-start.txt`. Those paths used raw player transforms; sampled-start checks must distinguish a height projection issue from disconnected navigation before any repair. They do not prove physical traversal, route choice or collider fit.
- Mission durations and two genuinely viable approaches are not measured by the survey. Pilot play/path checks, complete gameplay runs and physical mobile profiling remain separate gates.

Sampled-start native path follow-up: all current enabled mission exits have complete sampled NavMesh paths from entry in the saved scenes. The unreachable extra Silent Whirlwind arrow and Keyboard's retained legacy arrow are inactive leftovers; Keyboard's actual OfficeMissionFlow helipad remains its terminal route. These are path probes, not joystick traversal or collider/playthrough proof. See `Logs/mission-design-path-baseline.txt`.
