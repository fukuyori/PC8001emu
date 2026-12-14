\ SPDX-License-Identifier: GPL-3.0-or-later
\ Run from repo root; .work must exist. Tests use generated fixtures only.
INCLUDE src/machine.fs
INCLUDE src/tape.fs
ALSO Z80 ALSO PC8001 DEFINITIONS
VARIABLE CHECKS
: ASSERT= { actual expected a n -- }
 actual expected <> IF ." FAIL: " a n TYPE ."  expected " expected . ." got " actual . CR -1 THROW THEN
 1 CHECKS +! ;
: ASSERT ( flag a n -- ) >R >R 0<> TRUE R> R> ASSERT= ;
: INIT-UART ( -- ) $CE $21 UART-WRITE 5 $21 UART-WRITE ;
: FRESH ( -- ) TAPE-CLOSE TAPE-EJECT RESET-MACHINE TAPE-RESET 600 TAPE-CMT-BAUD ! INIT-UART ;
: TAPE-TIME ( tstates -- ) CYCLES ! UART-SYNC ;
: MOTOR! ( value -- ) DUP UART-CONTROL PORTS $30 + C! ;
: RX@ ( -- byte ) $20 UART-READ ;
: TEST-INIT ( -- )
 FRESH UART-RESET
 0 $21 UART-WRITE 0 $21 UART-WRITE 0 $21 UART-WRITE $40 $21 UART-WRITE
 UART-STATE @ 0 S" universal reset returns to mode state" ASSERT=
 INIT-UART UART-MODE @ $CE S" async 8N2 mode" ASSERT=
 UART-STATE @ 3 S" command mode" ASSERT=
 UART-STATUS@ 5 S" initial TxRDY and TxEMPTY" ASSERT=
 $4E 1200 FRAME-TSTATES 33333 S" 1200 baud 8N1 ten-bit character" ASSERT=
 $CE 600 FRAME-TSTATES 73333 S" 600 baud 8N2 eleven-bit character" ASSERT= ;
: TEST-CMT ( -- )
 FRESH S\" A\x00\xFF" S" .work/tape-input.cmt" WRITE-BLOB
 S" .work/tape-input.cmt" TAPE-LOAD 8 MOTOR!
 4073332 TAPE-TIME UART-STATUS@ 2 AND 0 S" byte not ready before serial frame ends" ASSERT=
 UART-CARRIER 0 S" carrier changes from leader to data" ASSERT=
 4073333 TAPE-TIME UART-STATUS@ 2 AND 2 S" byte arrives at eleven bits" ASSERT=
 RX@ 65 S" first CMT byte" ASSERT=
 UART-STATUS@ 2 AND 0 S" reading clears RxRDY" ASSERT=
 4219999 TAPE-TIME UART-STATUS@ 16 AND 16 S" unread byte is overrun" ASSERT=
 RX@ 255 S" most recent incoming byte replaces unread byte" ASSERT=
 $15 $21 UART-WRITE UART-STATUS@ 16 AND 0 S" error reset clears overrun" ASSERT=
 TAPE-REWIND 8 MOTOR! 10000000 TAPE-TIME
 TAPE-REWIND 0 MOTOR! TAPE-POS @ { before }
 CYCLES @ 1000000 + TAPE-TIME TAPE-POS @ before S" motor off freezes transport" ASSERT=
 TAPE-CARRIER? 4 S" rewinding restores mark carrier" ASSERT=
 8 MOTOR! CYCLES @ 4073333 + TAPE-TIME RX@ 65 S" rewind starts from first byte" ASSERT= ;
: RECORD-TWO { a n -- }
 FRESH a n TAPE-RECORD 8 MOTOR!
 $A5 $20 UART-WRITE UART-STATUS@ 5 AND 0 S" transmit busy for frame" ASSERT=
 0 $20 UART-WRITE TAPE-REC-BYTES @ 1 S" busy transmit does not add byte" ASSERT=
 73332 TAPE-TIME UART-STATUS@ 1 AND 0 S" transmit busy before frame end" ASSERT=
 73333 TAPE-TIME UART-STATUS@ 5 AND 5 S" transmit ready at frame end" ASSERT=
 $5A $20 UART-WRITE TAPE-CLOSE ;
: TEST-CMT-RECORD ( -- )
 S" .work/tape-output.cmt" RECORD-TWO
 S" .work/tape-output.cmt" 16 READ-BLOB { a n }
 n 2 S" CMT recording length" ASSERT=
 a C@ $A5 S" CMT first recorded byte" ASSERT= a 1+ C@ $5A S" CMT second recorded byte" ASSERT=
 a FREE THROW ;
: TEST-T88-ROUNDTRIP ( -- )
 S" .work/tape-output.t88" RECORD-TWO
 S" .work/tape-output.t88" TAPE-LOAD TAPE-REWIND
 8 MOTOR! CYCLES @ 73332 + TAPE-TIME UART-STATUS@ 2 AND 0 S" T88 respects initial byte timing" ASSERT=
 CYCLES @ 1+ TAPE-TIME RX@ $A5 S" T88 first recorded byte" ASSERT=
 CYCLES @ 73333 + TAPE-TIME RX@ $5A S" T88 second recorded byte" ASSERT= ;
CREATE T88-FIXTURE 80 ALLOT
: MAKE-T88-FIXTURE ( -- )
 T88-FIXTURE 80 ERASE
 S\" PC-8801 Tape Image(T88)\x00" T88-FIXTURE SWAP MOVE
 \ One second of mark then ABCDEF at 1200 baud, 8N2 (44 ticks/byte).
 S\" \x03\x01\x08\x00\x00\x00\x00\x00\xC0\x12\x00\x00" T88-FIXTURE 24 + SWAP MOVE
 S\" \x01\x01\x12\x00\xC0\x12\x00\x00\x08\x01\x00\x00\x06\x00\xCC\x01ABCDEF" T88-FIXTURE 36 + SWAP MOVE
 T88-FIXTURE 62 S" .work/tape-fixture.t88" WRITE-BLOB ;
: TEST-T88-TIMELINE ( -- )
 FRESH MAKE-T88-FIXTURE S" .work/tape-fixture.t88" TAPE-LOAD $18 MOTOR!
 3999999 TAPE-TIME UART-CARRIER 4 S" T88 mark carrier lasts one second" ASSERT=
 4000000 TAPE-TIME UART-CARRIER 0 S" T88 data area starts on recorded timestamp" ASSERT=
 4036665 TAPE-TIME UART-STATUS@ 2 AND 0 S" 1200 baud frame not complete" ASSERT=
 4036666 TAPE-TIME RX@ 65 S" T88 1200 baud byte A" ASSERT=
 TAPE-PAUSE TAPE-POS @ { before }
 CYCLES @ 1000000 + TAPE-TIME TAPE-POS @ before S" pause freezes transport with motor running" ASSERT=
 TAPE-PLAY
 5 0 DO CYCLES @ 36666 + TAPE-TIME RX@ I 66 + S" T88 subsequent serial byte" ASSERT= LOOP
 UART-CARRIER 0 S" data carrier lasts to specified area end" ASSERT=
 CYCLES @ 4 + TAPE-TIME UART-CARRIER 4 S" data area end restores idle input" ASSERT= ;
: TEST-T88-UNKNOWN ( -- )
 FRESH MAKE-T88-FIXTURE
 T88-FIXTURE 24 + T88-FIXTURE 31 + 38 MOVE
 S\" \xFE\x7F\x03\x00xyz" T88-FIXTURE 24 + SWAP MOVE
 T88-FIXTURE 69 S" .work/tape-unknown.t88" WRITE-BLOB
 S" .work/tape-unknown.t88" TAPE-LOAD $18 MOTOR! 4036666 TAPE-TIME
 RX@ 65 S" unknown metadata skipped without disturbing byte timeline" ASSERT=
 S" x.T88" ENDS-T88? S" uppercase T88 suffix" ASSERT
 S" x.T88" ENDS-T88? S" mixed-case T88 suffix" ASSERT ;
: BAD-LOAD ( -- ) S" .work/tape-bad.t88" TAPE-LOAD ;
: REJECT { a n -- }
 a n S" .work/tape-bad.t88" WRITE-BLOB
 ['] BAD-LOAD CATCH BAD-TAPE S" malformed T88 rejected" ASSERT= ;
: TEST-BAD ( -- )
 S" not a T88" REJECT
 S\" PC-8801 Tape Image(T88)\x00" REJECT
 S\" PC-8801 Tape Image(T88)\x00\x01\x01\x20\x00" REJECT
 S\" PC-8801 Tape Image(T88)\x00\x00\x00\x01\x00\x00" REJECT
 S\" PC-8801 Tape Image(T88)\x00\x01\x01\x0C\x00\x00\x00\x00\x00\x00\x00\x00\x00\x02\x00\xCE\x00\x00\x00\x00\x00" REJECT
 S\" PC-8801 Tape Image(T88)\x00\x03\x01\x08\x00\xFF\xFF\xFF\xFF\xFF\xFF\xFF\xFF\x00\x00\x00\x00" REJECT
 TAPE-LOADED @ S" rejected load preserves mounted tape" ASSERT ;
CREATE PADDING 65535 ALLOT
: TEST-RECORD-EDGES ( -- )
 FRESH S" .work/tape-motor-stop.t88" TAPE-RECORD 8 MOTOR!
 65 $20 UART-WRITE 0 MOTOR! 1000000 TAPE-TIME 8 MOTOR! 66 $20 UART-WRITE
 TAPE-CLOSE S" .work/tape-motor-stop.t88" TAPE-LOAD
 TAPE-LOADED @ S" motor stop in serial frame keeps T88 reloadable" ASSERT
 TAPE-EJECT
 FRESH S" .work/tape-limit.t88" TAPE-RECORD 8 MOTOR!
 PADDING 65535 ERASE
 BEGIN TAPE-LIMIT TAPE-REC-SIZE @ - 4 - DUP 0> WHILE
  65535 MIN { count }
  $7FFE PADDING LE16! count 4 - PADDING 2 + LE16!
  PADDING count REC-WRITE
 REPEAT DROP
 100000 TAPE-TIME TAPE-CLOSE
 S" .work/tape-limit.t88" TAPE-LOAD
 TAPE-LOADED @ S" full recording retains end tag" ASSERT ;
: TEST-ALL ( -- )
 TEST-INIT TEST-CMT TEST-CMT-RECORD TEST-T88-ROUNDTRIP TEST-T88-TIMELINE TEST-T88-UNKNOWN TEST-BAD TEST-RECORD-EDGES
 TAPE-EJECT TAPE-CLOSE DEPTH 0 S" stack balanced" ASSERT=
 ." Tape: " CHECKS @ . ." checks passed" CR ;
TEST-ALL BYE
