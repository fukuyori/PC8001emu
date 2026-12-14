\ SPDX-License-Identifier: GPL-3.0-or-later
\ Optional: sigma tests/wav-media.fs recording.wav expected.cmt
\ Compares a user-owned WAV to its reference CMT without bundling either file.
INCLUDE src/all.fs
ALSO PC8001 DEFINITIONS
VARIABLE CHECKS
: MEDIA-CHECK { flag text len -- }
 flag 0= IF ." FAIL " text len TYPE CR -4613 THROW THEN 1 CHECKS +! ;
: MEDIA-ARG ( -- a n )
 NEXT-ARG DUP 0= IF 2DROP ." Usage: sigma tests/wav-media.fs recording.wav expected.cmt" CR -4603 THROW THEN ;
: COMPARE-MEDIA { data size | count equal -- }
 TRUE TO equal
 TAPE-EVENT# @ 0 DO I TAPE-EVENT { event }
  event CELL+ @ 0= IF
   count size < IF event 2 CELLS + @ data count + C@ <> IF FALSE TO equal THEN
   ELSE FALSE TO equal THEN 1 +TO count
  THEN
 LOOP
 count size = S" decoded byte count equals reference CMT" MEDIA-CHECK
 equal S" every decoded byte equals reference CMT" MEDIA-CHECK ;
: TEST-MEDIA ( -- )
 MEDIA-ARG 2DUP WAV-FILE? S" input is a WAV file" MEDIA-CHECK TAPE-LOAD
 MEDIA-ARG TAPE-LIMIT READ-BLOB { data size }
 WAV-FRAMING-ERRORS @ 0= S" no framing errors in the reference recording" MEDIA-CHECK
 data size COMPARE-MEDIA data FREE THROW
 ." User WAV: " WAV-BYTES @ . ." bytes; " CHECKS @ . ." checks passed" CR TAPE-EJECT ;
TEST-MEDIA BYE
