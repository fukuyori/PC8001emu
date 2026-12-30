\ Nothing may stay behind on the field: takes the enemies away in the middle of the action and counts the dots left.
INCLUDE examples/sigma-storm-sr/tests/lib.fs
STORM-RUN GO
: DOTS 0 RENDER 200 0 DO 464 162 DO PIXELS J 640 * + I + C@ 0<> - 2 +LOOP LOOP ;
: EMPTY S-FOES S-MAXFOE 18 * 0 DO 0 OVER I + BYTE! LOOP DROP S-BULLETS RAM + S-MAXBUL 9 * ERASE
 S-SHOTS RAM + S-MAXSHOT 4 * ERASE S-BOOMS RAM + S-MAXBOOM 4 * ERASE 0 S-LZT BYTE! 0 S-MSGN BYTE! ;
: LEFT? { a n -- } DOTS ." with all " . EMPTY 36 FR DOTS ." left " DUP . CR 200 < a n OK? ;
: SAFE { n -- } n 4 / 0 DO 99 S-INV BYTE! 4 FR LOOP ;
: AT-WAVE { t n f -- } t 2* S" TIME" V! n S" NEXTW" V! f SAFE ;
5 2 KEY-DOWN
125 3 160 AT-WAVE S" weavers" LEFT?
313 9 130 AT-WAVE S" swoopers" LEFT?
469 15 150 AT-WAVE S" the gun ship" LEFT?
938 33 130 AT-WAVE S" the spinner" LEFT?
KEYS-UP 1438 48 220 AT-WAVE S" the carrier" LEFT?
0 S" BIG" V! 0 S" PHASE" V! 0 S" TIME" V! 60 S" NEXTW" V! 120 SAFE S" .work/c-warn.png" SNAP S" the warning" LEFT?
300 SAFE 200 S" BOSST" V! 200 SAFE S" .work/c-boss.png" SNAP S" the boss" LEFT? S" .work/c-left.png" SNAP
\ With the boss still there nothing wipes the whole field, so the lower half shows what the lists forgot.
: LOWER 0 RENDER 200 110 DO 464 162 DO PIXELS J 640 * + I + C@ 0<> - 2 +LOOP LOOP ;
\ The boss may fire a new laser meanwhile, which is no leftover: until there is none for 12 fields.
: NO-LASER BEGIN 0 S-LZT RAM + C! 12 FR S-LZT RAM + C@ WHILE REPEAT ;
: LOWER-LEFT { hp -- } S-FOES S-MAXFOE 0 DO DUP MEMORY@ 14 = IF hp 255 AND OVER 14 + BYTE! THEN 18 + LOOP DROP
 hp 8 RSHIFT S-BOSSH BYTE! 0 S-MSGN BYTE!
 5 0 DO 100 SAFE LOWER ." shown " . S-BULLETS RAM + S-MAXBUL 9 * ERASE NO-LASER
 S-LZT RAM + C@ ." new laser " . LOWER ." left " DUP . CR 100 < S" shots of the boss" OK? LOOP ;
KEYS-UP 0 S" PHASE" V! 0 S" TIME" V! 60 S" NEXTW" V! 700 SAFE 700 LOWER-LEFT 400 LOWER-LEFT 200 LOWER-LEFT
FINISH
