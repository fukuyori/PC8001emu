\ The end of the stage: warning, boss in its three phases, its destruction, CLEAR.
INCLUDE examples/sigma-storm-sr/tests/lib.fs
STORM-RUN GO QUIET 5 S" LIVES" V!
: SAFE { n -- } n 4 / 0 DO 99 S-INV BYTE! 4 FR LOOP ;
: BOSS-HP { n -- } S-FOES S-MAXFOE 0 DO DUP MEMORY@ 14 = IF n 255 AND OVER 14 + BYTE! THEN 18 + LOOP DROP n 8 RSHIFT S-BOSSH BYTE! ;
60 SAFE STATUS S" .work/b-warn.png" SNAP
300 SAFE S" PHASE" V@ 2 = S" the boss comes" OK? S-FOES MEMORY@ 14 = S" in the first place" OK?
120 SAFE STATUS S" .work/b-1.png" SNAP
400 BOSS-HP 140 SAFE STATUS S" .work/b-2.png" SNAP
200 BOSS-HP 130 SAFE STATUS S" .work/b-3.png" SNAP 60 SAFE S" .work/b-4.png" SNAP
S-BOSSH MEMORY@ 0= S" its last 256 points" OK?
S" SCORE" V@ 1 BOSS-HP 5 1 KEY-DOWN 12 SAFE KEYS-UP STATUS S" .work/b-5.png" SNAP
S" SCORE" V@ - -5000 <= S" a bomb finishes it for 5000" OK? S" PHASE" V@ 3 = S" the stage ends" OK?
260 SAFE S" ENDED" V@ 2 = S" it is cleared" OK? S" .work/b-6.png" SNAP
FINISH
