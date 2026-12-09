#!/usr/bin/env python3
"""Create a copy-on-write Unity validation checkout; production scenes/profiles stay untouched."""
from pathlib import Path
import re
import shutil
import subprocess

ROOT = Path(__file__).resolve().parent.parent
PROJECT = Path('/private/tmp/lt-ahmed-mission-design')
if (PROJECT / 'Temp/UnityLockfile').exists():
    raise SystemExit('Validation editor is open (UnityLockfile exists); close it before refreshing the copy.')
PROJECT.mkdir(parents=True, exist_ok=True)
if not (PROJECT / 'Library/ArtifactDB').exists():
    # macOS APFS clone avoids importing the full art project or duplicating its cache storage.
    subprocess.run(['cp', '-cR', *(str(ROOT / p) for p in ('Assets', 'Library', 'Packages', 'ProjectSettings')), str(PROJECT)], check=True)
else:
    # After initial cloning, refresh authored content without copying Library databases from a running editor.
    shutil.copytree(ROOT / 'Assets/Scripts', PROJECT / 'Assets/Scripts', dirs_exist_ok=True)
    shutil.copytree(ROOT / 'Assets/Editor', PROJECT / 'Assets/Editor', dirs_exist_ok=True)
    shutil.copytree(ROOT / 'Assets/Scenes', PROJECT / 'Assets/Scenes', dirs_exist_ok=True)
    shutil.copytree(ROOT / 'Assets/Resources/Progression', PROJECT / 'Assets/Resources/Progression', dirs_exist_ok=True)
shutil.copytree(ROOT / 'Docs', PROJECT / 'Docs', dirs_exist_ok=True)
settings = PROJECT / 'ProjectSettings/ProjectSettings.asset'
content = re.sub(r'^  companyName:.*$', '  companyName: LtAhmedValidation', settings.read_text(), flags=re.M)
content = re.sub(r'^  productName:.*$', '  productName: MissionDesignValidation', content, flags=re.M)
settings.write_text(content)
print('Prepared isolated project:', PROJECT)
print('Run Unity only after any previous validation process exits. Never run against a real player profile.')
