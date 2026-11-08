#!/usr/bin/env python3
"""Prepare the isolated combat/HUD fixture and joystick + orbit integration checks."""
from pathlib import Path
import shutil
import prepare_radial_validation

source = Path(__file__).resolve().parent
project = Path('/private/tmp/lt-ahmed-takedown-validation')
shutil.copy2(source / 'PlayerControlsValidation.cs', project / 'Assets/Editor/PlayerControlsValidation.cs')
print('Run Unity on this fixture with -executeMethod PlayerControlsValidation.Run')
print('Result: /private/tmp/lt-ahmed-controls-result.txt')
