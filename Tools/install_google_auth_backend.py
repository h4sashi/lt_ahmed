#!/usr/bin/env python3
"""Copy the reviewed backend into the supplied local project; never deploy or copy secrets."""
import argparse
from pathlib import Path
import shutil
import subprocess

ROOT = Path(__file__).resolve().parent.parent
FILES = ('sever.js', 'auth-app.js', 'package.json', 'package-lock.json', '.gitignore', '.env.example',
         'README.txt', 'playfab-openid-connection.example.json', 'test/auth.test.js')
parser = argparse.ArgumentParser()
parser.add_argument('--destination', type=Path, default=Path('/Users/macbook/Downloads/Sleepy Sailor/lt-ahmed-google-auth'))
parser.add_argument('--apply', action='store_true')
args = parser.parse_args()
assert (args.destination / 'sever.js').is_file(), 'Expected the supplied Google-auth project'
for name in FILES:
    src = ROOT / 'Backend/GoogleAuth' / name
    dest = args.destination / name
    if dest.exists() and dest.read_bytes() == src.read_bytes():
        continue
    if dest.exists():
        # Refuse to overwrite local source edits that were not made by this installer.
        status = subprocess.run(['git', 'diff', '--quiet', '--', name], cwd=args.destination)
        assert status.returncode == 0, f'Preserve local changes in {name}; review before applying.'
    print(('Update ' if args.apply else 'Would update ') + name)
    if args.apply:
        dest.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(src, dest)
print('No deployment, environment-secret or node_modules changes were made.')
