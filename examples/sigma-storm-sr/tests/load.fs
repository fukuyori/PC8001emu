\ Free running with a fixed load. Included by the load-*.fs files, which set FOE#, BUL# and FIRE#.
INCLUDE examples/sigma-storm-sr/tests/lib.fs
STORM-RUN GO QUIET
\ No waiting for the pace: only the work of a frame is left.
0 S-PWAIT RAM + C! 0 S-PWAIT 1+ RAM + C! 0 S-VWAIT RAM + C! 0 S-VWAIT 1+ RAM + C!
: PUT-FOES S-MAXFOE 0 DO S-FOES I 18 * + { e }
 I FOE# < IF 1 e BYTE! 0 e 1+ BYTE! 100 e 14 + BYTE! 58 I 6 MOD 24 * + e 12 + BYTE! 3 e 17 + BYTE!
  40 I 6 / 40 * + 28 + e 5 + BYTE! 48 e 3 + BYTE! ELSE 0 e BYTE! THEN LOOP ;
: PUT-BULLETS S-MAXBUL 0 DO S-BULLETS RAM + I 9 * + { b } b 9 ERASE
 I BUL# < IF 2 b C! 56 I 8 MOD 18 * + b 2 + C! 150 I 8 / 9 * + b 6 + C! THEN LOOP ;
: SAME-LOAD 0 S" NEXTW" V! -9999 S" TIME" V! 0 S" PHASE" V! 99 S-INV BYTE! 0 S-MSGN BYTE! PUT-FOES PUT-BULLETS ;
: LOADED { n | f t k -- }
 SAME-LOAD 20 FR S-FRAMES R16@ TO f CYCLES @ TO t
 n 0 DO 2 FR SAME-LOAD LOOP
 S-FRAMES R16@ f - TO k ." foes " FOE# . ." bullets " BUL# . ." T-states a frame " CYCLES @ t - k / DUP .
 ." periods x100 " 100 * 65080 / . INFO ;
FIRE# [IF] 5 2 KEY-DOWN 40 FR [THEN]
100 LOADED 60 ' SAME-LOAD PROFILE MODEL-AUDIO-CLOSE BYE
