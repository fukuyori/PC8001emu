\ Collisions: enemy shots, bodies and items against the ship, its shots against enemies, and the lost ship.
INCLUDE examples/sigma-storm-sr/tests/lib.fs
STORM-RUN GO QUIET
: LIVE S" LIVES" V@ ;
: RENEW QUIET 12 FR 2 S" LIVES" V! 0 S-DEAD BYTE! 0 S-INV BYTE! ;
: SHOT-AT { x y -- hit } RENEW x y PUT-BULLET 10 FR LIVE 1 = ;
0 0 SHOT-AT S" a shot in the center hits" OK?
2 0 SHOT-AT S" a shot 2 dots aside hits" OK?
0 3 SHOT-AT S" a shot 3 dots below hits" OK?
5 0 SHOT-AT 0= S" a shot 5 dots aside passes" OK?
0 6 SHOT-AT 0= S" a shot 6 dots below passes" OK?
: BODY-AT { type x y -- hit } RENEW type x y PUT-FOE 5 FR LIVE 1 = ;
2 0 -8 BODY-AT S" an enemy on the ship hits it" OK?
7 3 0 BODY-AT S" a mine 3 dots aside hits it" OK?
4 20 0 BODY-AT 0= S" an enemy 20 dots aside does not" OK?
RENEW 0 0 PUT-BULLET 10 FR S-DEAD MEMORY@ 0> S" the ship is gone for a while" OK?
: BOOMING 0 S-MAXBOOM 4 * 0 DO S-BOOMS RAM + I + C@ OR LOOP ;
BOOMING 0> S" it explodes" OK? STATUS
S" .work/h-dead.png" SNAP
110 FR S-DEAD MEMORY@ 0= S" it comes back" OK? S-INV MEMORY@ 0> S" and cannot be hit at first" OK?
0 0 PUT-BULLET 10 FR LIVE 1 = S" a shot does nothing then" OK?
RENEW 1 S" POWER" V! 12 0 0 PUT-FOE 10 FR S" POWER" V@ 2 = S" a capsule raises the power" OK?
RENEW 3 S" BOMBS" V! 13 0 0 PUT-FOE 10 FR S" BOMBS" V@ 4 = S" a bomb capsule adds a bomb" OK?
RENEW S" SCORE" V@ 11 0 0 PUT-FOE 10 FR S" SCORE" V@ < S" a gem gives points" OK?
RENEW 250 S-INV BYTE! S" SCORE" V@ 7 0 -60 PUT-FOE 9 6 KEY-DOWN 24 FR KEYS-UP S" SCORE" V@ < S" a shot destroys a mine above" OK? STATUS
RENEW 0 S" LIVES" V! 0 0 PUT-BULLET 200 FR S" ENDED" V@ 1 = S" the last ship ends the game" OK? STATUS
S" .work/h-over.png" SNAP
FINISH
