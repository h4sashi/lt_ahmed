#!/usr/bin/env python3
"""Install Unity-generated enemy assets, retaining other takedown calibrations."""
import argparse
from pathlib import Path
import re
import shutil
import tempfile

ROOT = Path(__file__).resolve().parent.parent
PROJECT = Path('/private/tmp/lt-ahmed-takedown-validation')
POSE = re.compile(r'^  - avatar:.*?(?=^  - avatar:|\Z)', re.M | re.S)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--apply', action='store_true')
    args = parser.parse_args()
    paths = []
    for folder in ('Assets/Prefabs/EnemyModels', 'Assets/Materials/EnemyModels'):
        paths.extend(p.relative_to(PROJECT) for p in (PROJECT / folder).rglob('*') if p.is_file())
        paths.append(Path(folder + '.meta'))
    paths.extend(Path('Assets/Resources/EnemyModels.asset' + suffix) for suffix in ('', '.meta'))
    for path in (PROJECT / 'Assets/Model/Ahmed New Models/Enemies').rglob('*.meta'):
        if path.name.endswith('.fbx.meta') or 'normal' in path.name.lower():
            paths.append(path.relative_to(PROJECT))
    pending = {ROOT / path: (PROJECT / path).read_bytes() for path in paths
               if (PROJECT / path).is_file() and (not (ROOT / path).exists() or
                   (ROOT / path).read_bytes() != (PROJECT / path).read_bytes())}
    avatars = {re.search(r'^guid: (\w+)', p.read_text(), re.M)[1]
               for p in (PROJECT / 'Assets/Prefabs/EnemyModels').glob('*Avatar.asset.meta')}
    assert len(avatars) == 4
    calibration = Path('Assets/Resources/PairedTakedownAlignment.asset')
    source = (PROJECT / calibration).read_text()
    new_poses = [pose for pose in POSE.findall(source) if any('guid: ' + guid in pose for guid in avatars)]
    assert len(new_poses) == 32
    original = (ROOT / calibration).read_text()
    merged = POSE.sub(lambda match: '' if any('guid: ' + guid in match[0] for guid in avatars) else match[0], original)
    merged += ''.join(new_poses)
    if merged != original:
        pending[ROOT / calibration] = merged.encode()
    print(f'{len(pending)} files to install; 32 new victim contacts, preserving existing roster contacts.')
    if args.apply and pending:
        backup = Path(tempfile.mkdtemp(prefix='lt-ahmed-enemy-assets-backup-'))
        for path, content in pending.items():
            if path.exists():
                dest = backup / path.relative_to(ROOT)
                dest.parent.mkdir(parents=True, exist_ok=True)
                shutil.copy2(path, dest)
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_bytes(content)
        print('Previous files backed up to', backup)


if __name__ == '__main__':
    main()
