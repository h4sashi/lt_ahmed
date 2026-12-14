#!/usr/bin/env python3
"""Compile the actual economy, daily reward, character, weapon, takedown and bundle adapters in isolation."""
from pathlib import Path
import runpy
import shutil
ROOT = Path(__file__).resolve().parent.parent
runpy.run_path(str(ROOT / 'Tools/prepare_daily_rewards_validation.py'))
PROJECT = Path('/private/tmp/lt-ahmed-rewards-validation')
for path in ('Assets/Scripts/CharacterSelector.cs','Assets/Scripts/WeaponSelector.cs','Assets/Scripts/WeaponActivator.cs',
             'Assets/Scripts/PlayableCharacterCatalog.cs','Assets/Scripts/PairedTakedown.cs','Assets/Scripts/CharacterActivator.cs',
             'Assets/LtAhmedTakedownsUI/Runtime/TakedownShopCatalog.cs','Assets/LtAhmedBundlesShowcaseUI/Runtime/BundleShopCatalog.cs'):
    for suffix in ('','.meta'):
        shutil.copy2(str(ROOT/path)+suffix,str(PROJECT/'Assets/Scripts'/Path(path).name)+suffix)
manifest=PROJECT/'Packages/manifest.json'
import json
content=json.loads(manifest.read_text());content['dependencies']['com.unity.modules.ai']='1.0.0';manifest.write_text(json.dumps(content,indent=2))
(PROJECT/'Assets/Scripts/PreviewFixtures.cs').write_text('''using UnityEngine;
using UnityEngine.AI;
public class PlayerScript : MonoBehaviour {public Animator CharacterAnimator;public void SetCharacterAnimator(Animator a) {CharacterAnimator=a;}}
public static class CharacterVisualScale {
 public const float GameplayHeight=1.8f;
 public static void Fit(Transform model,Renderer[] renderers,float height,float ground) {}
 public static void FitStanding(Transform model,Animator animator,Renderer[] renderers,float height,float ground) {}
}
public class HandWeaponGripCatalog : ScriptableObject {public const string ResourcePath="unused-fixture";}
public static class HandWeaponGrip {
 public static bool TryFind(Transform t,HandWeaponGripCatalog c,out object a,out object b) {a=null;b=null;return false;}
 public static bool Attach(Transform t,Animator a,HandWeaponGripCatalog c) {return false;}
}
public class PlayerFootPlacement : MonoBehaviour {public void Initialize(Animator a,NavMeshAgent n,PlayerScript p) {}}
''')
shutil.copy2(ROOT/'Tools/EconomyClientValidation.cs',PROJECT/'Assets/Editor/EconomyClientValidation.cs')
print('Prepared real economy and ownership adapters; only unrelated character rendering and equipment services are stubbed.')
