#!/usr/bin/env python3
"""Explicit mixed-case Voicebox HUD migration using the established HUD synchronizer."""
from pathlib import Path
import argparse
import json
import shutil
import tempfile
import re
import hashlib
from sync_gameplay_ui import Scene, synchronize

ROOT = Path(__file__).resolve().parent.parent

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--apply', action='store_true')
    parser.add_argument('--project', type=Path, default=ROOT)
    args = parser.parse_args()
    target = args.project / 'Assets/Scenes/Voicebox Vale.unity'
    source = Scene(args.project / 'Assets/Scenes/KEYBOARD KAMIKAZE 1.unity')
    def package_label(text):
        return re.sub(r'(?m)^  m_text: OPERATIVES$', '  m_text: PACKAGES', text)
    updated, report = synchronize(source, Scene(target))
    updated = package_label(updated)
    again, _ = synchronize(source, Scene(target, updated))
    again = package_label(again)
    assert updated == again, 'HUD migration must be idempotent'
    report['changed'] = updated != target.read_text()
    report['sha256_after'] = hashlib.sha256(updated.encode()).hexdigest()
    if args.apply and updated != target.read_text():
        backup = Path(tempfile.mkdtemp(prefix='lt-ahmed-voicebox-hud-before-', dir='/private/tmp'))
        shutil.copy2(target, backup / target.name)
        target.write_text(updated)
        report['backup'] = str(backup)
    print(json.dumps(report, indent=2))

if __name__ == '__main__':
    main()
