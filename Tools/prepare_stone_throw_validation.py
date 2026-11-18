#!/usr/bin/env python3
"""Prepare a disposable Unity project for stone throwing integration checks."""
from pathlib import Path
import shutil
import prepare_radial_validation

source = Path(__file__).resolve().parent
project = Path('/private/tmp/lt-ahmed-takedown-validation')
shutil.copy2(source / 'StoneThrowValidation.cs', project / 'Assets/Editor/StoneThrowValidation.cs')
print('Run Unity with -executeMethod StoneThrowValidation.Run')
print('Result: /private/tmp/lt-ahmed-stone-result.txt')
