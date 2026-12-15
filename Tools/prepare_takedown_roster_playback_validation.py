#!/usr/bin/env python3
"""Prepare all eleven players, three available enemy rigs and nine takedowns."""
from pathlib import Path
import shutil
import prepare_character_scale_validation

root = Path(__file__).resolve().parent.parent
project = Path('/private/tmp/lt-ahmed-takedown-validation')
for name in ('TakedownRosterPlaybackValidation', 'TakedownPoseReview',
             'SleeperChokeReview', 'SleeperChokeAlignmentValidation'):
    shutil.copy2(root / ('Tools/' + name + '.cs'), project / ('Assets/Editor/' + name + '.cs'))
print('Run Unity -batchmode -nographics -projectPath ' + str(project) +
      ' -executeMethod TakedownRosterPlaybackValidation.Run -logFile /private/tmp/lt-ahmed-roster-playback.log')
print('Report: /private/tmp/lt-ahmed-roster-playback.txt')
