\ Where the time goes while the boss is firing: sigma .../load-boss.fs > log, then profile.py log
INCLUDE examples/sigma-storm-sr/tests/lib.fs
STORM-RUN GO QUIET
: SAFE { n -- } n 4 / 0 DO 99 S-INV BYTE! 4 FR LOOP ;
: HOLD 99 S-INV BYTE! ;
480 SAFE INFO S-FRAMES R16@ S-CLOCK R16@ 60 ' HOLD PROFILE
S-CLOCK R16@ SWAP - . ." periods for " S-FRAMES R16@ SWAP - . ." frames" CR
MODEL-AUDIO-CLOSE BYE
