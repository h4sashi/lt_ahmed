#!/usr/bin/env python3
"""Prepare read-only native scene checks plus isolated catalog-swap checks.

The level's unrelated world assets/scripts are intentionally omitted. Runtime
checks use the real CharacterActivator/PlayerFootPlacement with a stand-in for
unrelated player gameplay. No working scenes or PlayerPrefs are written.
"""
import json
import runpy
import shutil
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
PROJECT = Path('/private/tmp/lt-ahmed-spring-validation')
runpy.run_path(str(ROOT / 'Tools/prepare_spring_bone_validation.py'), run_name='__main__')
for relative in (
    'Assets/Scripts/CharacterActivator.cs', 'Assets/Scripts/HandWeaponGrip.cs', 'Assets/Scripts/HandWeaponGripCatalog.cs', 'Assets/Scripts/PlayerFootPlacement.cs',
    'Assets/Scripts/PlayableCharacterCatalog.cs', 'Assets/Resources/PlayableCharacters.asset',
    'Assets/Scenes/PAPER TRAIL PROTOCOL 1.unity', 'Assets/Scripts/PlayerScript.cs.meta',
    'ProjectSettings/TagManager.asset',
):
    source, dest = ROOT / relative, PROJECT / relative
    dest.parent.mkdir(parents=True, exist_ok=True)
    shutil.copy2(source, dest)
    if Path(str(source) + '.meta').exists():
        shutil.copy2(str(source) + '.meta', str(dest) + '.meta')
shutil.copy2(ROOT / 'Tools/PaperTrailAhmedVisualValidation.cs',
             PROJECT / 'Assets/Editor/PaperTrailAhmedVisualValidation.cs')
(PROJECT / 'Assets/Scripts/PlayerScript.cs').write_text('''using UnityEngine;
public sealed class PlayerScript : MonoBehaviour {
    Animator actor;
    public Animator CharacterAnimator => actor != null ? actor : GetComponent<Animator>();
    public bool IsAttacking => false;
    public void SetCharacterAnimator(Animator value) { actor = value; }
}
[System.Serializable] public class Character {
    public string id; public Texture2D portrait; public string name;
    public GameObject character; public int price; public GameObject[] extraItems;
    public string alias; public int legacyPurchaseIndex = -1;
}
public class WeaponActivator : MonoBehaviour { public WeaponDetails[] weapons; }
[System.Serializable] public class WeaponDetails { public GameObject weapon; }
''')
manifest = PROJECT / 'Packages/manifest.json'
data = json.loads(manifest.read_text())
data['dependencies']['com.unity.modules.ai'] = '1.0.0'
manifest.write_text(json.dumps(data, indent=2) + '\n')
print('Run Unity -executeMethod PaperTrailAhmedVisualValidation.Run')
print('Result: /private/tmp/lt-ahmed-paper-trail-result.txt')
