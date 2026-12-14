#!/usr/bin/env python3
"""Compile the real login scripts/UI against the installed SDK without live account access."""
import json
from pathlib import Path
import re
import shutil
import uuid

ROOT = Path(__file__).resolve().parent.parent
PROJECT = Path('/private/tmp/lt-ahmed-login-validation')
for directory in ('Assets/Editor', 'Assets/Plugins', 'Assets/Scripts', 'Packages', 'ProjectSettings'):
    (PROJECT / directory).mkdir(parents=True, exist_ok=True)
(PROJECT / 'Packages/manifest.json').write_text(json.dumps({'dependencies': {
    'com.unity.modules.' + name: '1.0.0' for name in
    ('audio', 'ui', 'imgui', 'jsonserialize', 'unitywebrequest', 'unitywebrequestwww', 'unitywebrequestaudio')
}}, indent=2))
shutil.copy2(ROOT / 'ProjectSettings/ProjectVersion.txt', PROJECT / 'ProjectSettings/ProjectVersion.txt')
(PROJECT / 'ProjectSettings/ProjectSettings.asset').write_text('''%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!129 &1
PlayerSettings:
  companyName: LtAhmedValidation
  productName: LoginChecks
  activeInputHandler: 0
''')
sources = (
    'Assets/LoginManager.cs', 'Assets/Scripts/PlayFab/PlayFabManager.cs',
    'Assets/Scripts/HanzoGoogleAuth/GoogleLogin.cs',
    'Assets/Scripts/PlayFab/PlayerIdentityView.cs',
    'Assets/Scripts/PlayFab/GoogleAccountSettings.cs',
    'Assets/Scripts/UserTagDisplay.cs',
    'Assets/LtAhmedMainMenuUI/Runtime/MainMenuView.cs',
    'Assets/LtAhmedMainMenuUI/Runtime/MainMenuGameBridge.cs',
    'Assets/LtAhmedMainMenuUI/Runtime/MainMenuSafeArea.cs', 'Assets/Editor/LoginScreenSetup.cs')
for name in sources:
    source = ROOT / name
    meta = Path(str(source) + '.meta')
    if not meta.exists():
        meta.write_text('fileFormatVersion: 2\nguid: ' + uuid.uuid4().hex + '\n')
    destination = PROJECT / name
    destination.parent.mkdir(parents=True, exist_ok=True)
    for suffix in ('', '.meta'):
        shutil.copy2(str(source) + suffix, str(destination) + suffix)
# XP itself is outside this fixture; authentication still calls its normal entry point.
(PROJECT / 'Assets/Scripts/PlayFabPlayerXPService.cs').write_text('''using UnityEngine;
namespace LtAhmed.Progression {
 public class PlayFabPlayerXPService : MonoBehaviour {
  public static PlayFabPlayerXPService Instance; public string PlayerId; public int? XP; public string Message => "XP";
  public static PlayFabPlayerXPService Ensure() {
   if (Instance == null) Instance = new GameObject("XP fixture").AddComponent<PlayFabPlayerXPService>();
   return Instance;
  }
  public void Refresh() {}
 }
}''')
# The real profile bridge is compiled; unrelated menu/economy services are inert in this fixture.
(PROJECT / 'Assets/Scripts/MenuServiceFixtures.cs').write_text('''using UnityEngine;
public class NewMenuManager : MonoBehaviour {
 public string CurrentPage = "Home"; public bool IsTransitioning, IsDeparting;
 public void OnAction(string action) {}
}
public class CurrencyManager : MonoBehaviour {
 public static CurrencyManager Instance; public int CurrentCurrency;
}
public class Rewarder : MonoBehaviour {}
namespace SleepySailor.Economy {
 public class EconomyClient { public static bool Enabled => false; public static EconomyClient Ensure() => null; public void Refresh() {} }
}
namespace SixPathStudios.DailyRewards {
 public class DailyRewardsService {
  public static DailyRewardsService Instance; public bool CanClaim, IsSignedIn, IsReady;
  public double SecondsUntilReset;
 }
}
''')
shutil.copy2(ROOT / 'Library/ScriptAssemblies/PlayFab.dll', PROJECT / 'Assets/Plugins/PlayFab.dll')
ugui = next((ROOT / 'Library/PackageCache').glob('com.unity.ugui@*'))
if not (PROJECT / 'Packages/com.unity.ugui').exists():
    shutil.copytree(ugui, PROJECT / 'Packages/com.unity.ugui')
    shutil.rmtree(PROJECT / 'Packages/com.unity.ugui/Tests', ignore_errors=True)
newtonsoft = next((ROOT / 'Library/PackageCache').glob('com.unity.nuget.newtonsoft-json@*/Runtime/Newtonsoft.Json.dll'))
shutil.copy2(newtonsoft, PROJECT / 'Assets/Plugins/Newtonsoft.Json.dll')
paths = {}
for meta in (ROOT / 'Assets').rglob('*.meta'):
    match = re.search(r'^guid: (\w+)', meta.read_text(errors='replace'), re.M)
    if match: paths[match[1]] = Path(str(meta)[:-5])
pending = [ROOT / 'Assets/Sprites/All New/Desktop Fonts/TMP/BarlowCondensed-Regular SDF.asset',
           ROOT / 'Assets/Sprites/All New/Desktop Fonts/TMP/BarlowCondensed-Bold SDF.asset',
           ROOT / 'Assets/LtAhmedTakedownsUI/Resources/BarlowCondensed-ExtraBold SDF.asset',
           ROOT / 'Assets/Sprites/Ahmed/Characters/Lt. Ahmed Character Select UI Atlas.png',
           ROOT / 'Assets/LtAhmedMainMenuUI/Sprites/button_row.png',
           ROOT / 'Assets/UltimateTextDamage/TextMesh Pro/Resources/TMP Settings.asset']
copied = set()
while pending:
    path = pending.pop()
    if path in copied or not path.exists(): continue
    copied.add(path)
    target = PROJECT / path.relative_to(ROOT)
    target.parent.mkdir(parents=True, exist_ok=True)
    for suffix in ('', '.meta'): shutil.copy2(str(path) + suffix, str(target) + suffix)
    if path.suffix in ('.asset', '.mat', '.shader'):
        pending.extend(paths[g] for g in re.findall(r'guid: (\w+)', path.read_text(errors='replace')) if g in paths)
    if path.suffix == '.shader':
        for inc in path.parent.glob('*.cginc*'): shutil.copy2(inc, target.parent / inc.name)
shutil.copy2(ROOT / 'Tools/LoginScreenValidation.cs', PROJECT / 'Assets/Editor/LoginScreenValidation.cs')
shutil.copy2(ROOT / 'Tools/PlayerIdentityValidation.cs', PROJECT / 'Assets/Editor/PlayerIdentityValidation.cs')
shutil.copy2(ROOT / 'Tools/GoogleAccountValidation.cs', PROJECT / 'Assets/Editor/GoogleAccountValidation.cs')
shutil.copy2(ROOT / 'Tools/GoogleLoginDiagnosticsValidation.cs', PROJECT / 'Assets/Editor/GoogleLoginDiagnosticsValidation.cs')
(PROJECT / 'Assets/LtAhmedMainMenuUI/Data').mkdir(parents=True, exist_ok=True)
shutil.copy2(ROOT / 'Assets/LtAhmedMainMenuUI/Data/Layout.json', PROJECT / 'Assets/LtAhmedMainMenuUI/Data/Layout.json')
print('Prepared', PROJECT)
