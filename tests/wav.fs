\ SPDX-License-Identifier: GPL-3.0-or-later
\ Generate fixtures first: python tests/generate-wav-fixtures.py
INCLUDE src/machine.fs
INCLUDE src/tape.fs
INCLUDE src/wav.fs
ALSO Z80 ALSO PC8001 DEFINITIONS
VARIABLE CHECKS
CREATE EXPECTED 87 C, 65 C, 86 C, 0 C, 255 C, 85 C, 170 C,
: ASSERT= { actual expected a n -- }
 actual expected <> IF ." FAIL: " a n TYPE ."  expected " expected . ." got " actual . CR -1 THROW THEN
 1 CHECKS +! ;
: ASSERT ( flag a n -- ) >R >R 0<> TRUE R> R> ASSERT= ;
: VERIFY-EXPECTED { expected length errors | count previous -- }
 TAPE-EVENT# @ 0 ?DO I TAPE-EVENT { p }
  p @ previous >= S" WAV events are chronological" ASSERT p @ TO previous
  p CELL+ @ 0= IF
   count length < S" no extra decoded WAV bytes" ASSERT
   p 2 CELLS + @ expected count + C@ S" decoded PCM/FSK payload byte" ASSERT=
   1 +TO count
  THEN
 LOOP count length S" expected WAV bytes recovered" ASSERT=
 WAV-BYTES @ length S" demodulator byte count" ASSERT=
 WAV-FRAMING-ERRORS @ errors S" framing diagnostics count" ASSERT= ;
: VERIFY-PAYLOAD ( -- ) EXPECTED 7 0 VERIFY-EXPECTED ;
: LOAD-CHECK ( a n -- ) TAPE-LOAD VERIFY-PAYLOAD ;
: TEST-FORMATS ( -- )
 600 TAPE-CMT-BAUD !
 S" .work/wav-8-11025.wav" LOAD-CHECK
 WAV-BITS @ 8 S" PCM8 accepted" ASSERT= WAV-RATE @ 11025 S" nonintegral carrier sample rate" ASSERT=
 S" .work/wav-8-8000.wav" LOAD-CHECK
 S" .work/wav-16-192000.wav" LOAD-CHECK
 S" .work/wav-16-44100.wav" LOAD-CHECK
 WAV-BITS @ 16 S" PCM16 accepted" ASSERT=
 1200 TAPE-CMT-BAUD ! S" .work/wav-1200-22050.wav" LOAD-CHECK
 600 TAPE-CMT-BAUD ! S" .work/wav-biased-noisy.wav" LOAD-CHECK
 S" .work/wav-stereo-right.wav" LOAD-CHECK
 WAV-SELECTED-CHANNEL @ 1 S" auto-select signal-bearing right channel" ASSERT=
 S" .work/wav-stereo-inverted.wav" LOAD-CHECK
 WAV-SELECTED-CHANNEL @ 0 S" opposite-phase stereo is not mixed to silence" ASSERT=
 S" .work/wav-speed-103.wav" LOAD-CHECK
 S" .work/wav-one-stop.wav" LOAD-CHECK
 S" .work/wav-data-first.wav" LOAD-CHECK
 S" .work/wav-large.wav" LOAD-CHECK
 WAV-FILE-SIZE @ TAPE-LIMIT > S" WAV exceeds whole-file CMT allocation limit" ASSERT
 BUILD-CAPACITY @ 64 < S" large WAV allocates decoded events only" ASSERT ;
: TEST-TIMESTAMPS { | byte-index before after -- }
 S" .work/wav-16-44100.wav" TAPE-LOAD
 TAPE-EVENT# @ 0 DO I TAPE-EVENT { p }
  p CELL+ @ 0= IF
   byte-index 2 = IF p @ TO before THEN
   byte-index 3 = IF p @ TO after THEN 1 +TO byte-index
  THEN
 LOOP after before - 2250000 2300000 WITHIN S" recorded 0.55 second gap and byte time retained" ASSERT ;
CREATE BAD-PATH 256 ALLOT VARIABLE BAD-PATH#
: LOAD-BAD ( -- ) BAD-PATH BAD-PATH# @ TAPE-LOAD ;
: REJECT { a n -- }
 a BAD-PATH n MOVE n BAD-PATH# !
 TAPE-EVENTS @ { mounted }
 ['] LOAD-BAD CATCH BAD-WAV S" bad WAV rejected explicitly" ASSERT=
 TAPE-EVENTS @ mounted S" invalid WAV preserves mounted image" ASSERT= ;
: TEST-BAD ( -- )
 S" .work/wav-truncated.wav" REJECT
 S" .work/wav-bad-chunk.wav" REJECT
 S" .work/wav-float.wav" REJECT
 S" .work/wav-bad-align.wav" REJECT
 S" .work/wav-bad-data-align.wav" REJECT
 S" .work/wav-bad-pad.wav" REJECT
 S" .work/wav-silence.wav" REJECT ;
: RECORD-WAV ( -- ) S" .work/wav-output.wav" TAPE-RECORD ;
: TEST-OUTPUT ( -- )
 S" preserve" S" .work/wav-output.wav" WRITE-BLOB
 ['] RECORD-WAV CATCH -4614 S" WAV output is explicitly unsupported" ASSERT=
 S" .work/wav-output.wav" 32 READ-BLOB { a n }
 a n S" preserve" COMPARE 0 S" rejected WAV recording preserves existing file" ASSERT=
 a FREE THROW ;
: TEST-DISPATCH { | count -- }
 S" 12345678WAVEabcd" 2DUP S" .work/wav-header-like.cmt" WRITE-BLOB
 S" .work/wav-header-like.wav" WRITE-BLOB
 S" .work/wav-header-like.cmt" TAPE-LOAD
 TAPE-EVENT# @ 0 DO I TAPE-EVENT { p }
  p CELL+ @ 0= IF
   S" 12345678WAVEabcd" DROP count + C@ p 2 CELLS + @ = S" CMT WAVE marker is not a RIFF signature" ASSERT
   1 +TO count
  THEN
 LOOP count 16 S" raw CMT containing WAVE stays CMT" ASSERT=
 S" .work/wav-header-like.wav" REJECT ;
: VERIFY-MOUNT { a n -- }
 TAPE-EJECT RESET-MACHINE TAPE-RESET
 $CE $21 UART-WRITE 5 $21 UART-WRITE 8 PORTS $30 + C!
 12000000 CYCLES ! UART-SYNC 90 UART-DATA !
 a n TAPE-LOAD
 UART-STATUS @ 16 AND 0 S" mount does not overrun from old transport position" ASSERT=
 UART-DATA @ 90 S" mount does not inject any new byte before playback" ASSERT=
 TAPE-NEXT @ 0 S" new event cursor starts at zero" ASSERT=
 TAPE-POS @ 0 S" new tape position starts at zero" ASSERT=
 CYCLES @ 1+ CYCLES ! UART-SYNC
 UART-STATUS @ 2 AND 0 S" new tape does not receive before its first timestamp" ASSERT= ;
: TEST-MOUNT ( -- )
 S" AB" S" .work/wav-review-mount.cmt" WRITE-BLOB
 S" .work/wav-review-mount.cmt" VERIFY-MOUNT
 S" .work/wav-16-44100.wav" VERIFY-MOUNT ;
CREATE INTERRUPTED 87 C, 65 C, 86 C, 255 C, 85 C, 170 C,
: TEST-ENDINGS ( -- )
 600 TAPE-CMT-BAUD ! S" .work/wav-eof-8n1.wav" LOAD-CHECK
 S" .work/wav-eof-8n1-8000.wav" LOAD-CHECK
 S" .work/wav-eof-8n1-11025.wav" LOAD-CHECK
 1200 TAPE-CMT-BAUD ! S" .work/wav-eof-8n1-1200.wav" LOAD-CHECK
 600 TAPE-CMT-BAUD ! S" .work/wav-eof-cut-stop.wav" TAPE-LOAD EXPECTED 6 1 VERIFY-EXPECTED
 S" .work/wav-eof-cut-stop-8000.wav" TAPE-LOAD EXPECTED 6 1 VERIFY-EXPECTED
 S" .work/wav-eof-cut-data.wav" TAPE-LOAD EXPECTED 6 1 VERIFY-EXPECTED
 S" .work/wav-interrupted-frame.wav" TAPE-LOAD INTERRUPTED 6 1 VERIFY-EXPECTED ;
: TEST-UNSIGNED ( -- )
 S\" \xF8\xFF\xFF\xFF" DROP LE32@ $FFFFFFF8 S" LE32 chunk sizes remain unsigned" ASSERT=
 S\" \x00\x00\x00\x80" DROP LE32@ 0>= S" high-bit LE32 is nonnegative in 64-bit cells" ASSERT
 S" .work/wav-unsigned-chunk.wav" REJECT ;
: TEST-ALL ( -- )
 TEST-FORMATS TEST-TIMESTAMPS TEST-BAD TEST-OUTPUT TEST-DISPATCH
 TEST-MOUNT TEST-ENDINGS TEST-UNSIGNED
 TAPE-EJECT DEPTH 0 S" WAV test stack balanced" ASSERT=
 ." WAV: " CHECKS @ . ." checks passed" CR ;
TEST-ALL BYE
