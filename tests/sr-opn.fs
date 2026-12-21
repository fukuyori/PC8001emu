\ SPDX-License-Identifier: MIT
\ Self-authored standalone 4 MHz OPN acceptance. No ROMs or host audio.
INCLUDE src/sr-opn.fs
ALSO PC8001-OPN DEFINITIONS DECIMAL
VARIABLE CHECKS VARIABLE FAILURES
: CHECK { actual expected a n -- }
 1 CHECKS +! actual expected <> IF 1 FAILURES +! ." FAIL " a n TYPE
 ." got=" actual . ." expected=" expected . CR THEN ;
: REG! { value reg -- } reg OPN4-NOW @ OPN4-ADDRESS! value OPN4-NOW @ OPN4-DATA! ;
: PATCH ( -- )
 3 0 DO
  7 $B0 I + REG! $22 $A4 I + REG! $69 I 20 * + $A0 I + REG!
  4 0 DO
   1 $30 I 4 * + J + REG! 32 $40 I 4 * + J + REG!
   31 $50 I 4 * + J + REG! 0 $60 I 4 * + J + REG!
   0 $70 I 4 * + J + REG! 15 $80 I 4 * + J + REG!
  LOOP $F0 I OR $28 REG!
 LOOP
 100 0 REG! 0 1 REG! 130 2 REG! 0 3 REG! 170 4 REG! 0 5 REG!
 7 6 REG! 0 7 REG! 16 8 REG! 14 9 REG! 13 10 REG!
 10 11 REG! 0 12 REG! 10 13 REG! ;
CREATE EXPECTED 8192 ALLOT
: TEST-SPLIT ( -- )
 OPN4-RESET PATCH 200000 OPN4-TO
 OPN4-BUFFER DUP 2400 S" 48kHz at 200000 chip clocks" CHECK 2* EXPECTED SWAP MOVE
 OPN4-RESET PATCH 1234 OPN4-TO 8333 OPN4-TO 199999 OPN4-TO 200000 OPN4-TO
 OPN4-BUFFER 2* EXPECTED OVER COMPARE 0 S" split and single PCM equal" CHECK ;
: TEST-TIMER ( -- )
 OPN4-RESET OPN4-NEXT -1 S" no timer initially" CHECK
 $FF $24 REG! 3 $25 REG! 5 $27 REG!
 OPN4-NEXT 72 S" timer A deadline in 4MHz clocks" CHECK
 71 OPN4-STATUS@ 1 AND 0 S" timer before edge" CHECK
 72 OPN4-STATUS@ 1 AND 1 S" timer edge flag" CHECK
 OPN4-IRQ? TRUE S" timer IRQ" CHECK
 $10 $27 REG! OPN4-IRQ? FALSE S" clear IRQ" CHECK
 OPN4-NEXT -1 S" timer stopped" CHECK
 OPN4-RESET 1 $26 REG! 10 $27 REG!
 OPN4-NEXT DUP 0> TRUE S" timer B scheduled" CHECK
 OPN4-STATUS@ 2 AND 2 S" timer B flag" CHECK ;
: TEST-BUS ( -- )
 OPN4-RESET 100 0 REG! 0 OPN4-STATUS@ 128 AND 128 S" busy after data write" CHECK
 192 OPN4-STATUS@ 128 AND 0 S" busy expires in chip clocks" CHECK
 0 192 OPN4-ADDRESS! 192 OPN4-DATA@ 100 S" SSG readback" CHECK
 $2F 192 OPN4-ADDRESS! $2D 192 OPN4-ADDRESS!
 1000 OPN4-TO OPN4-NOW @ 1000 S" same-time prescaler writes" CHECK ;
: BAD-TIME ( -- ) OPN4-NOW @ 1- OPN4-TO ;
: TEST-ERROR ( -- )
 OPN4-RESET 1000 OPN4-TO
 ['] BAD-TIME CATCH -9011 S" backward time throws" CHECK
 OPN4-NOW @ 1000 S" time error preserves time" CHECK
 OPN4-SAMPLES @ 12 S" time error preserves sample count" CHECK ;
: TEST-BOUNDARY ( -- )
 OPN4-RESET 83 OPN4-TO OPN4-SAMPLES @ 0 S" first sample not before fractional deadline" CHECK
 0 83 OPN4-ADDRESS! 100 83 OPN4-DATA!
 84 OPN4-TO OPN4-SAMPLES @ 1 S" first sample at ceil 4000000/48000" CHECK
 1000 OPN4-TO OPN4-SAMPLES @ 12 S" exact integral sample deadline" CHECK
 OPN4-RESET 1000 OPN4-TO OPN4-BUFFER 2* EXPECTED SWAP MOVE
 8 1000 OPN4-ADDRESS! 15 1000 OPN4-DATA!
 OPN4-BUFFER 2* EXPECTED OVER COMPARE 0 S" bus write cannot change preceding PCM" CHECK ;
: TEST-ACTIVITY ( -- )
 OPN4-RESET PATCH 200000 OPN4-TO
 OPN4-BUFFER { a n } 0 { nonzero }
 n 2* 0 DO nonzero a I + C@ OR TO nonzero LOOP
 nonzero 0<> TRUE S" mixed waveform is audible data" CHECK ;
: TEST-SECOND ( -- )
 OPN4-RESET PATCH
 62 0 DO I 1+ 65080 * 4000000 MIN OPN4-TO OPN4-DROP LOOP
 OPN4-SAMPLES @ 48000 S" one second sample count" CHECK
 OPN4-DROPPED @ 0 S" frame consumption without drops" CHECK
 OPN4-RESET 4000000 OPN4-TO
 OPN4-BUFFER NIP 4096 S" buffer bound" CHECK
 OPN4-DROPPED @ 43904 S" exact overflow count" CHECK ;
TEST-SPLIT TEST-TIMER TEST-BUS TEST-ERROR TEST-BOUNDARY TEST-ACTIVITY TEST-SECOND
ALSO PC88-FM ALSO PC88-SSG-ENVELOPE ALSO PC88-OPN-PHASE
: TEST-OPERATORS ( -- )
 OPN4-RESET PATCH 200000 OPN4-TO
 3 0 DO 4 0 DO
  J I OPN4-I-FM FM-OPERATOR { op }
  op FM-OP-PHASE + @ 0> TRUE S" active FM operator advances phase" CHECK
  op FM-OP-EG-ATTEN + @ 896 <= TRUE S" FM operator audible attenuation" CHECK
 LOOP LOOP
 OPN4-I-ENVELOPE SSG-ENVELOPE-STATE@ 0<> TRUE S" SSG envelope advances" CHECK
 10 13 REG! OPN4-I-ENVELOPE SSG-ENVELOPE-STATE@ 0 S" reg13 retriggers envelope" CHECK ;
: TEST-CSM ( -- )
 OPN4-RESET 1 OPN4-TO $FF $24 REG! 3 $25 REG! $85 $27 REG!
 OPN4-NEXT 73 S" non-grid CSM timer deadline" CHECK
 73 OPN4-TO
 4 0 DO 2 I OPN4-I-FM FM-CSM-LIVE@ 1 S" CSM triggers each channel3 operator" CHECK LOOP ;
: TEST-PRESCALE ( -- )
 OPN4-RESET PATCH 72 OPN4-TO $2F 72 OPN4-ADDRESS!
 $2D 72 OPN4-ADDRESS! $2E 72 OPN4-ADDRESS!
 200000 OPN4-TO OPN4-BUFFER 2* EXPECTED SWAP MOVE
 OPN4-RESET PATCH 71 OPN4-TO 72 OPN4-TO $2F 72 OPN4-ADDRESS!
 $2D 72 OPN4-ADDRESS! $2E 72 OPN4-ADDRESS!
 83 OPN4-TO 84 OPN4-TO 999 OPN4-TO 200000 OPN4-TO
 OPN4-BUFFER 2* EXPECTED OVER COMPARE 0 S" same-time native-grid prescale split equivalence" CHECK ;
TEST-OPERATORS TEST-CSM TEST-PRESCALE
PREVIOUS PREVIOUS PREVIOUS
: TEST-PRESENCE ( -- )
 OPN4-RESET PATCH FALSE OPN4-I-PRESENT ! 1000 OPN4-TO
 OPN4-BUFFER { a n } 0 { bits }
 n 2* 0 DO bits a I + C@ OR TO bits LOOP
 bits 0 S" disabled sources produce silence from clean DC state" CHECK
 TRUE OPN4-I-PRESENT ! OPN4-RESET PATCH 200000 OPN4-TO OPN4-DROP
 OPN4-I-DC @ ABS { before }
 FALSE OPN4-I-PRESENT !
 OPN4-I-RENDER-SAMPLE 0 S" disabled FM renderer is zero" CHECK
 0 S" disabled SSG renderer is zero" CHECK
 210000 OPN4-TO
 OPN4-I-DC @ ABS before < TRUE S" disabled DC history decays rather than receiving chip signal" CHECK
 OPN4-BUFFER TO n TO a
 n 0> TRUE S" disabled stream retains sample cadence" CHECK
 0 { peak }
 n 0 DO a I 2* + DUP C@ SWAP 1+ C@ 8 LSHIFT OR
  DUP 32767 > IF 65536 - THEN ABS peak MAX TO peak LOOP
 peak before 16 RSHIFT ABS 8 / 1+ <= TRUE S" disabled PCM contains only bounded DC tail" CHECK
 TRUE OPN4-I-PRESENT ! OPN4-RESET ;
TEST-PRESENCE
DEPTH 0 S" stack balanced" CHECK
CHECKS @ . ." OPN4 checks; " FAILURES @ . ." failures" CR
: FINISH FAILURES @ IF -4699 THROW THEN ; FINISH BYE
