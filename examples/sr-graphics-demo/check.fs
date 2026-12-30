\ SPDX-License-Identifier: GPL-3.0-or-later
\ CLOAD demo.cmt in the real ROM, then check that scene 1-4 draws, moves and ends with Q.
\ sigma examples/sr-graphics-demo/check.fs TAPE.cmt SCENE PICTURE.png
INCLUDE examples/sr-graphics-demo/support.fs
REQUIRE-GRAPHICS ALSO GRAPHICS
VARIABLE LAST-SUM VARIABLE SCENE
: PIXEL-SUM ( -- n ) RENDER 0 128000 0 DO 31 * PIXELS I + C@ + $FFFFFFFF AND LOOP ;
: MOVING ( -- )
 PIXEL-SUM LAST-SUM ! 0 60 0 DO 1 FRAMES-RUN PIXEL-SUM DUP LAST-SUM @ <> IF SWAP 1+ SWAP THEN LAST-SUM ! LOOP
 DUP ." changed frames in 60: " . CR 3 > S" scene is animated" ASSERT ;
: SNAPSHOT { path n -- }
 RENDER 640 200 GFX-INIT PIXELS 640 200 PALETTE 0 0 -1 GFX-INDEXED path n SAVE-PNG ;
: LOAD-END ( -- )
 \ CLOAD discards the rest of its line; the motor stopping marks the end.
 6000 0 DO 1 FRAMES-RUN TAPE-MOTOR? 0= IF UNLOOP EXIT THEN LOOP FALSE S" CLOAD finished" ASSERT ;
: HOLD-KEY ( c -- ) ASCII-KEY DROP KEYS-UP KEY-DOWN ;
: IN-SCENE? ( scene -- flag )
 CASE
  2 OF S" ANY KEY" SCREEN-HAS? 0= ENDOF
  3 OF $31 SR-REG@ $1C AND $0C = ENDOF
  4 OF $31 SR-REG@ $1C AND $18 = ENDOF
  FALSE SWAP
 ENDCASE ;
: GO-SCENE { scene -- }
 \ The demo polls INKEY$ between drawing steps, so hold SPACE until the scene changes.
 32 HOLD-KEY
 900 0 DO 1 FRAMES-RUN scene IN-SCENE? IF KEYS-UP 20 FRAMES-RUN UNLOOP EXIT THEN LOOP
 FALSE S" SPACE moves to the next scene" ASSERT ;
: DISPLAY-STATE ( -- n ) 0 $5C $53 DO 8 * I SR-REG@ + LOOP ;
: WAIT-ANIMATION ( -- )
 \ Page ($53) and palette ($54-5B) registers stay fixed until drawing has finished.
 DISPLAY-STATE 3600 0 DO 1 FRAMES-RUN DUP DISPLAY-STATE <> IF DROP 30 FRAMES-RUN UNLOOP EXIT THEN LOOP
 DROP FALSE S" animation starts" ASSERT ;
VARIABLE PCM-PEAK
: MEASURE-PCM ( -- )
 SR-AUDIO-SYNC SOUND-BUFFER { data count }
 count 0 ?DO data I 2* + LE16@ DUP 32767 > IF 65536 - THEN ABS PCM-PEAK @ MAX PCM-PEAK ! LOOP
 SOUND-DROP ;
VARIABLE LAST-REGISTER VARIABLE LAST-NOTE VARIABLE MAX-GAP VARIABLE NOTES
: NOTE-ON ( -- )
 NOTES @ IF CYCLES @ LAST-NOTE @ - MAX-GAP @ MAX MAX-GAP ! THEN
 CYCLES @ LAST-NOTE ! 1 NOTES +! ;
: TRACK-OUT { value port -- }
 port 255 AND TO port
 port $44 = IF value LAST-REGISTER ! THEN
 port $45 = IF
  LAST-REGISTER @ $28 = value $F0 AND 0<> AND IF NOTE-ON THEN
  LAST-REGISTER @ 8 11 WITHIN value 31 AND 0<> AND IF NOTE-ON THEN
 THEN value port SR-AUDIO-PORT! ;
: CHECK-MUSIC ( -- )
 \ The arpeggio plays eighth notes at T112: 268 ms. A late bar makes a longer gap.
 ." notes=" NOTES @ . ." longest gap ms=" MAX-GAP @ 4000 / . CR
 ." PCM peak=" PCM-PEAK @ . CR
 PCM-PEAK @ 1 32767 WITHIN S" sound is present and not clipped" ASSERT
 NOTES @ 50 > S" music plays" ASSERT
 MAX-GAP @ 4000 / 450 < S" music has no break" ASSERT ;
: CHECK-SILENCE ( -- )
 NOTES @ 180 FRAMES-RUN NOTES @ = S" Q stops the music" ASSERT ;
: NEXT-BY-ITSELF ( -- )
 \ Without a key the scene must time out; scene 4 returns to scene 1.
 FALSE 3000 0 DO 1 FRAMES-RUN
  SCENE @ 4 = IF S" ANY KEY" SCREEN-HAS? ELSE SCENE @ 1+ IN-SCENE? THEN
  IF DROP TRUE LEAVE THEN LOOP
 S" scene advances by itself" ASSERT ;
: CHECK-SCENE ( -- )
 BOOT-SR NEXT-ARG TAPE-LOAD
 S\" CLOAD \"SRDEMO\"" TYPE-LINE S" Found:SRDEMO" 600 WAIT-TEXT
 LOAD-END 30 FRAMES-RUN NO-ERROR TAPE-EJECT
 NEXT-ARG EVALUATE SCENE ! SCENE @ 1 5 WITHIN S" scene is 1-4" ASSERT
 ['] TRACK-OUT IS MACHINE-OUT ['] MEASURE-PCM IS SOUND-SYNC
 S" RUN" TYPE-LINE S" ANY KEY" 1500 WAIT-TEXT
 SCENE @ 1+ 2 ?DO I GO-SCENE LOOP
 WAIT-ANIMATION NO-ERROR NEXT-ARG SNAPSHOT MOVING
 NEXT-BY-ITSELF NO-ERROR CHECK-MUSIC
 [CHAR] q HOLD-KEY S" SEE YOU AGAIN!" 600 WAIT-TEXT KEYS-UP NO-ERROR CHECK-SILENCE
 MODEL-AUDIO-CLOSE DEPTH 0= S" stack balanced" ASSERT
 ." Scene " SCENE @ . ." passed" CR ;
CHECK-SCENE BYE
