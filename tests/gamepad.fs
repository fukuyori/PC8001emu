\ SPDX-License-Identifier: GPL-3.0-or-later
INCLUDE src/all.fs
INCLUDE src/host.fs
ALSO Z80 ALSO PC8001 DEFINITIONS
VARIABLE CHECKS VARIABLE FAILURES
: CHECK { actual expected a n -- }
 1 CHECKS +! actual expected <> IF 1 FAILURES +! ." FAIL " a n TYPE
 ."  expected=" expected . ." actual=" actual . CR THEN ;
VARIABLE INPUT-MASK VARIABLE INPUT-POLLS
VARIABLE HAS-FOCUS
: MOCK-PAD ( -- mask ) 1 INPUT-POLLS +! INPUT-MASK @ ;
: MOCK-SCAN ( scan -- flag ) 4 = ;
: MOCK-KEY ( -- key ) -1 ;
: MOCK-CLOSES ( -- n ) 0 ;
: MOCK-FOCUS ( -- flag ) HAS-FOCUS @ ;
' MOCK-PAD IS PAD-INPUT ' MOCK-SCAN IS HOST-SCAN?
' MOCK-KEY IS HOST-KEY ' MOCK-CLOSES IS HOST-CLOSE-COUNT ' MOCK-FOCUS IS HOST-FOCUS?
: TEST-PAD-MASK ( -- )
 0 FALSE 0 -16383 16383 PAD-MASK 0 S" center dead zone" CHECK
 0 FALSE 0 -16384 -32768 PAD-MASK 5 36 LSHIFT S" left up diagonal" CHECK
 0 FALSE 0 32767 16384 PAD-MASK 10 36 LSHIFT S" right down diagonal" CHECK
 $80007800 FALSE 9 0 0 PAD-MASK $980007800 S" raw buttons and hat" CHECK
 $80007800 TRUE 9 0 0 PAD-MASK $980000000 S" mapped d-pad only once" CHECK
 $FFFFFFFF FALSE 15 0 0 PAD-MASK $FFFFFFFFF S" all 32 buttons and hat" CHECK ;
: TEST-PAD-KEYS ( -- )
 TRUE HAS-FOCUS ! 0 INPUT-POLLS ! 1 INPUT-MASK ! HOST-POLL
 INPUT-POLLS @ 0 S" disabled does not poll" CHECK
 TRUE PAD-ENABLED ! HOST-POLL
 9 PORT@ 255 S" empty mapping" CHECK
 78 PAD-MAP C! 6 PAD-MAP 31 + C! 8 PAD-MAP 32 + C! 2 PAD-MAP 39 + C!
 $80000001 FALSE 1 0 0 PAD-MASK INPUT-MASK ! HOST-POLL
 0 PORT@ $BF S" last button maps keypad 6" CHECK
 1 PORT@ $FE S" hat up maps keypad 8" CHECK
 2 PORT@ $FD S" simultaneous keyboard A preserved" CHECK
 9 PORT@ $BF S" first button maps space" CHECK
 FALSE HAS-FOCUS ! HOST-POLL
 9 PORT@ 255 S" focus loss releases pad" CHECK
 2 PORT@ 255 S" focus loss releases keyboard" CHECK
 TRUE HAS-FOCUS ! HOST-POLL
 9 PORT@ $BF S" focus restores held input" CHECK
 1 39 LSHIFT INPUT-MASK ! HOST-POLL
 0 PORT@ $FB S" axis down replaces previous direction" CHECK
 9 PORT@ 255 S" button release" CHECK
 0 INPUT-MASK ! HOST-POLL
 0 PORT@ 255 S" disconnect releases pad keys" CHECK
 2 PORT@ $FD S" disconnect keeps keyboard" CHECK
 65 PAD-MAP C! 66 PAD-MAP 1+ C! 81 PAD-MAP 2 + C! 80 PAD-MAP 3 + C!
 1 INPUT-MASK ! HOST-POLL 8 PORT@ $FD S" arrow up" CHECK
 2 INPUT-MASK ! HOST-POLL 8 PORT@ $FB S" arrow right" CHECK
 4 INPUT-MASK ! HOST-POLL 8 PORT@ $BD S" arrow down is shift up" CHECK
 8 INPUT-MASK ! HOST-POLL 8 PORT@ $BB S" arrow left is shift right" CHECK
 10 PORT@ 255 S" arrow codes stay out of row 10" CHECK
 0 INPUT-MASK ! HOST-POLL 8 PORT@ 255 S" arrow release frees shift" CHECK
 82 PAD-MAP C! 1 INPUT-MASK ! HOST-POLL
 10 PORT@ 255 S" invalid key ignored" CHECK
 DEPTH 0 S" stack balanced" CHECK ;
TEST-PAD-MASK TEST-PAD-KEYS CHECKS @ . ." gamepad checks, " FAILURES @ . ." failures" CR
: FINISH FAILURES @ IF -4699 THROW THEN BYE ; FINISH
