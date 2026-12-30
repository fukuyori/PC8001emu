\ The effects with what sets them off, the tune of the boss, and silence where it belongs.
INCLUDE examples/sigma-storm-sr/tests/chip.fs
STORM-RUN LISTENING GO EMPTY-STAGE
: CALM-DOWN EMPTY-STAGE 60 UNHURT 2 S" LIVES" V! 0 S-DEAD BYTE! 0 S-INV BYTE! ZERO-COUNTS ;
: HEARD { a n -- } ." tone " PEAK9 @ . ." noise " PEAK10 @ . a n OK? ;
CALM-DOWN 20 UNHURT PEAK9 @ PEAK10 @ OR 0= S" nothing without a reason" HEARD
CALM-DOWN 9 6 KEY-DOWN 12 FR KEYS-UP PEAK9 @ 0> S" a shot" HEARD
CALM-DOWN 7 0 -60 PUT-FOE 9 6 KEY-DOWN 24 FR KEYS-UP PEAK10 @ 0> S" a mine blows up" HEARD
CALM-DOWN 11 0 0 PUT-FOE 10 FR PEAK9 @ 0> S" a gem" HEARD
CALM-DOWN 12 0 0 PUT-FOE 10 FR PEAK9 @ 0> S" a capsule" HEARD
CALM-DOWN 3 S" BOMBS" V! 5 1 KEY-DOWN 12 FR KEYS-UP PEAK10 @ 14 > S" a bomb" HEARD
CALM-DOWN 100 UNHURT ZERO-COUNTS 0 0 PUT-BULLET 0 S-INV BYTE! 10 FR PEAK9 @ 0> PEAK10 @ 0> AND S" the lost ship" HEARD
200 UNHURT CHIP 9 + C@ CHIP 10 + C@ OR 0= S" all of them end" OK?
S-FXRANKT RAM + C@ S-FXRANKN RAM + C@ OR 0= S" and give way to the next" OK?
\ to the boss
0 S" BIG" V! 0 S" PHASE" V! 0 S" TIME" V! 60 S" NEXTW" V! 266 S" PTIME" V! ZERO-COUNTS 40 UNHURT
S" PHASE" V@ 1 = S" the warning" OK? PEAK9 @ 0> S" has its siren" HEARD QUIET-NOW? S" without the tune" OK?
: TO-BOSS 60 0 DO S" PHASE" V@ 2 = IF LEAVE THEN 8 UNHURT LOOP ; TO-BOSS
S-TUNE2 128 S" the boss has its tune" PLAYS
\ the end
0 S" LIVES" V! 0 S-DEAD BYTE! 0 S-INV BYTE! 0 0 PUT-BULLET
: TO-THE-END 60 0 DO S" ENDED" V@ IF LEAVE THEN 8 FR LOOP ; TO-THE-END
S" ENDED" V@ 1 = S" the last ship is lost" OK? 30 FR ZERO-COUNTS 60 FR ON# @ 0= S" and the tune stops" OK?
300 FR S-MUBASE R16@ S-TUNE1 = S-MUON RAM + C@ AND S" the title plays again" OK?
9 7 KEY-DOWN 60 FR KEYS-UP 150 FR ZERO-COUNTS 60 FR
WRITES @ 0= S" nothing is written after Esc" OK? CHIP 8 + C@ CHIP 9 + C@ OR CHIP 10 + C@ OR 0= S" and all is silent" OK?
FINISH
