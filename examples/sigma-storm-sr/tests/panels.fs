\ The laser is where it hurts, and nothing on the field touches the panels beside it.
INCLUDE examples/sigma-storm-sr/tests/lib.fs
STORM-RUN GO
\ The columns next to the field, 72-79 and 232-239, never change: neither digits nor gauges reach them.
CREATE EDGE-WAS 3200 ALLOT
: DOT { x y -- a } PIXELS y 640 * + x 2* + ;
: EDGE-DOT { i -- a } i 16 MOD { k } k 8 < IF k 72 + ELSE k 224 + THEN i 16 / DOT ;
: KEEP-EDGES 0 RENDER 3200 0 DO I EDGE-DOT C@ EDGE-WAS I + C! LOOP ;
: EDGES-BAD ( -- n ) 0 RENDER 0 3200 0 DO I EDGE-DOT C@ EDGE-WAS I + C@ <> - LOOP ;
KEEP-EDGES
: SAFE { n -- } n 4 / 0 DO 99 S-INV BYTE! 4 FR LOOP ;
: STAGE59 59 S" NEXTW" V! 0 S" TIME" V! 0 S" PHASE" V! 0 S" PTIME" V! 0 S-MSGN BYTE!
 S-FOES RAM + S-MAXFOE 18 * ERASE S-BULLETS RAM + S-MAXBUL 9 * ERASE 0 S-DEAD BYTE! 2 S" LIVES" V! ;
\ A laser standing at x (48 is the left edge of the field), t steps old, from row 40 down
: PUT-LASER { x t -- } 0 S-LZV W16! x S-LZXH BYTE! 40 S-LZTOP BYTE! t S-LZT BYTE! ;
\ The dots of row 100 which are lit in at least the rows 90 to 109, so no star counts
: LIT? { x -- f } TRUE 110 90 DO x I DOT C@ 0= IF DROP FALSE THEN LOOP ;
: BEAM { | lo hi -- lo hi } 999 TO lo -1 TO hi 0 RENDER 232 80 DO I LIT? IF I lo MIN TO lo I hi MAX TO hi THEN LOOP lo hi ;
: LASER-AT { x -- } STAGE59 99 S-INV BYTE! 12 FR x 17 PUT-LASER 20 SAFE BEAM { lo hi }
 ." laser " x 32 + . ." seen " lo . hi . CR
 lo hi + 1+ 2/ x 32 + - ABS 1 > 0= S" the beam is seen where it is" OK?
 70 SAFE EDGES-BAD DUP ." edge dots changed " . CR 0= S" and the panels stay whole" OK? ;
58 LASER-AT 88 LASER-AT 124 LASER-AT 189 LASER-AT
: BURNT { dx -- f } STAGE59 0 S-INV BYTE! S-PXH MEMORY@ dx + 17 PUT-LASER 0 S-INV BYTE! 12 FR S" LIVES" V@ 2 < ;
0 BURNT S" the beam burns the ship in it" OK? 200 SAFE
14 BURNT 0= S" and not beside it" OK? 200 SAFE
\ A whole fight with the boss, looking at the panels all the time
KEYS-UP STAGE59 60 S" NEXTW" V! 266 S" PTIME" V! 400 SAFE
: BOSS-HP { hp -- } S-FOES S-MAXFOE 0 DO DUP MEMORY@ 14 = IF hp 255 AND OVER 14 + BYTE! THEN 18 + LOOP DROP hp 8 RSHIFT S-BOSSH BYTE! ;
: FIGHT { hp | bad lz -- } hp BOSS-HP 25 0 DO 16 SAFE EDGES-BAD bad MAX TO bad S-LZT RAM + C@ 0<> lz OR TO lz LOOP
 ." strength " hp . ." laser seen " lz . ." edge dots changed " bad . CR bad 0= S" the boss leaves the panels alone" OK? ;
700 FIGHT 400 FIGHT 200 FIGHT S" .work/panel.png" SNAP
FINISH
