\ SPDX-License-Identifier: GPL-3.0-or-later
INCLUDE src/machine.fs
INCLUDE src/dma.fs
ALSO Z80 ALSO PC8001 DEFINITIONS DECIMAL
VARIABLE CHECKS VARIABLE FAILURES
: CHECK { actual expected a n -- }
 1 CHECKS +! actual expected <> IF
  1 FAILURES +! ." FAIL " a n TYPE ." : got " actual . ." expected " expected . CR
 THEN ;
: FRESH-DMA ( -- )
 ['] NOOP IS DMA-POLL
 BUS-RESET PORTS-RESET RAM 65536 ERASE POWER-ON
 FALSE DISPLAY-ON ! CRT-PARAMS 5 ERASE
 DMA-RESET ['] NO-DMA-DELIVER IS DMA-DELIVER ['] NO-DMA-SOURCE IS DMA-SOURCE ;
: DMA-WORD! { word reg -- }
 word 255 AND reg DMA-REGISTER! word 8 RSHIFT reg DMA-REGISTER! ;
: DMA-WORD@ ( reg -- word ) DUP DMA-REGISTER@ SWAP DMA-REGISTER@ 8 LSHIFT OR ;
: TEST-REGISTERS ( -- )
 FRESH-DMA $C4 8 DMA-REGISTER!
 $F300 4 DMA-WORD! $895F 5 DMA-WORD!
 2 DMA-ADDRESS @ $F300 S" channel2 address programmed" CHECK
 3 DMA-ADDRESS @ $F300 S" autoload mirrors address to channel3" CHECK
 3 DMA-COUNT @ $895F S" autoload mirrors count and transfer kind" CHECK
 4 DMA-WORD@ $F300 S" address little-endian reads" CHECK
 5 DMA-WORD@ $895F S" count high byte includes kind" CHECK
 $12 0 DMA-REGISTER! $04 8 DMA-REGISTER! $34 2 DMA-REGISTER!
 1 DMA-ADDRESS @ $3400 S" first-last flip shared across channels and mode writes" CHECK
 0 DMA-HIGH ! 8 DMA-REGISTER@ DROP
 DMA-HIGH @ 0 S" status read does not flip first-last" CHECK
 $12 0 DMA-REGISTER! 0 DMA-REGISTER@ $00 S" read shares write flip-flop" CHECK
 0 DMA-HIGH ! $00 8 DMA-REGISTER! $1234 4 DMA-WORD!
 3 DMA-ADDRESS @ $F300 S" no mirror without autoload" CHECK
 VRAM $1234 S" address programming updates stable video base" CHECK ;
: TEST-COUNT ( -- )
 FRESH-DMA TRUE DISPLAY-ON ! $44 8 DMA-REGISTER!
 $FFFF 4 DMA-WORD! $8001 5 DMA-WORD!
 $7A RAM $FFFF + C! $5A RAM C!
 1 2 DMA-TRANSFER 1 S" first byte transferred" CHECK
 2 DMA-ADDRESS @ 0 S" address wraps at16bit" CHECK
 2 DMA-COUNT @ $8000 S" count decrements preserving kind" CHECK
 DMA-MODE @ 4 AND 4 S" channel active before terminal count" CHECK
 10 2 DMA-TRANSFER 1 S" TC-stop cuts burst after last byte" CHECK
 2 DMA-COUNT @ $BFFF S" terminal count underflows14bit" CHECK
 2 DMA-ADDRESS @ 1 S" last byte advances address" CHECK
 DMA-MODE @ 4 AND 0 S" TC-stop disables channel" CHECK
 8 DMA-REGISTER@ 4 S" terminal status set" CHECK
 8 DMA-REGISTER@ 0 S" status read clears terminal bits" CHECK
 DMA-TSTATES @ 16 S" two single-byte bursts each cost2plus6T" CHECK
 1 2 DMA-TRANSFER 0 S" disabled channel does not transfer" CHECK
 DMA-TSTATES @ 16 S" disabled channel steals no clock" CHECK
 FRESH-DMA TRUE DISPLAY-ON ! $04 8 DMA-REGISTER! $8000 5 DMA-WORD!
 3 2 DMA-TRANSFER 3 S" no TC-stop continues after terminal" CHECK
 2 DMA-COUNT @ $BFFD S" no TC-stop wraps counter" CHECK ;
CREATE DELIVERED 32 ALLOT VARIABLE DELIVERED#
: COLLECT-DMA { byte ch -- }
 ch 2 = IF byte DELIVERED DELIVERED# @ + C! 1 DELIVERED# +! THEN ;
: TEST-AUTOLOAD ( -- )
 FRESH-DMA TRUE DISPLAY-ON ! 0 DELIVERED# ! ['] COLLECT-DMA IS DMA-DELIVER
 $C4 8 DMA-REGISTER! $9000 4 DMA-WORD! $8001 5 DMA-WORD!
 $A000 6 DMA-WORD! $8002 7 DMA-WORD!
 $11 RAM $9000 + C! $22 RAM $9001 + C!
 $33 RAM $A000 + C! $44 RAM $A001 + C! $55 RAM $A002 + C!
 2 2 DMA-TRANSFER 2 S" finish first block" CHECK
 2 DMA-ADDRESS @ $9002 S" auto reload deferred until next request" CHECK
 8 DMA-REGISTER@ $14 S" terminal and update flag set" CHECK
 8 DMA-REGISTER@ $10 S" read clears TC but preserves update" CHECK
 1 2 DMA-TRANSFER 1 S" first new block byte" CHECK
 DELIVERED 2 + C@ $33 S" first byte from reloaded address" CHECK
 2 DMA-ADDRESS @ $A001 S" new block count starts at channel3 address" CHECK
 2 DMA-COUNT @ $8001 S" new block length from channel3" CHECK
 8 DMA-REGISTER@ 0 S" update clears after first byte" CHECK
 3 DMA-ADDRESS @ $A000 S" reload leaves channel3 unchanged" CHECK
 3 DMA-COUNT @ $8002 S" reload leaves channel3 count unchanged" CHECK
 2 DMA-ON? TRUE S" autoload overrides TC-stop" CHECK
 2 2 DMA-TRANSFER DROP 8 DMA-REGISTER@ $14 S" next terminal sets update again" CHECK
 $04 8 DMA-REGISTER! 8 DMA-REGISTER@ 0 S" clearing autoload clears update flag" CHECK
 DMA-AUTO-PENDING @ FALSE S" clearing autoload cancels pending update" CHECK ;
: DMA-SOURCE-TEST ( channel -- byte ) DROP $A5 ;
: TEST-MODES ( -- )
 FRESH-DMA TRUE DISPLAY-ON ! $FF 8 DMA-REGISTER!
 $1234 0 DMA-WORD! 0 1 DMA-WORD!
 1 0 DMA-TRANSFER 1 S" verify transfer on channel0" CHECK
 RAM $1234 + C@ 0 S" verify does not modify memory" CHECK
 DMA-MODE @ 1 AND 0 S" channel0 terminal stop" CHECK
 DMA-MODE @ $F0 AND $F0 S" mode option bits preserved" CHECK
 0 8 DMA-REGISTER! $02 8 DMA-REGISTER! $1234 2 DMA-WORD! $4000 3 DMA-WORD!
 ['] DMA-SOURCE-TEST IS DMA-SOURCE 1 1 DMA-TRANSFER DROP
 RAM $1234 + C@ $A5 S" DMA write uses attached device source" CHECK ;
: ROW-SCENE ( -- )
 FRESH-DMA TRUE DISPLAY-ON !
 78 CRT-PARAMS C! 19 CRT-PARAMS 1+ C! 9 CRT-PARAMS 2 + C! 19 CRT-PARAMS 4 + C!
 $C4 8 DMA-REGISTER! $F300 4 DMA-WORD! $895F 5 DMA-WORD! ;
VARIABLE STOP-AFTER
: STOP-DMA { byte ch -- }
 byte ch COLLECT-DMA DELIVERED# @ STOP-AFTER @ = IF FALSE DISPLAY-ON ! THEN ;
: TEST-BOARD ( -- )
 ROW-SCENE ['] DMA-BOARD-STEP IS DMA-POLL
 $8000 R.PC ! $1234 R.HL ! CYCLES @ { start }
 BOARD-STEP
 CYCLES @ start - 722 S" 120byte row steals722T" CHECK
 DMA-BYTES @ 120 S" row consumes120bytes" CHECK
 R.PC @ $8000 S" DMA hold does not execute CPU instructions" CHECK
 R.HL @ $1234 S" DMA hold preserves CPU registers" CHECK
 VRAM $F300 S" video base stable after live address advances" CHECK
 2 DMA-ADDRESS @ $F378 S" live DMA address advances by row" CHECK
 FALSE DISPLAY-ON ! CYCLES @ 10000 + CYCLES ! BOARD-STEP
 DMA-BYTES @ 120 S" display off suppresses later requests" CHECK
 DMA-NEXT @ CYCLES @ > TRUE S" disabled display skips past inactive requests" CHECK
 CYCLES @ { before } 120 2 DMA-TRANSFER 0 S" disabled display has no request" CHECK
 CYCLES @ before S" disabled display causes no setup hold" CHECK
 ROW-SCENE 0 DELIVERED# ! 2 STOP-AFTER ! ['] STOP-DMA IS DMA-DELIVER
 BOARD-STEP DMA-BYTES @ 2 S" demand loss stops row burst" CHECK
 DMA-TSTATES @ 14 S" partial row accounts only transferred bytes" CHECK
 ROW-SCENE FRAME-T 3 * CYCLES ! BOARD-STEP
 \ Starting3 frames late, 80 * 722 hold clocks move time far enough to
 \ service all20 rows of frame3; frame4 starts later than that resulting time.
 DMA-BYTES @ 80 120 * S" catch up includes time spent servicing earlier rows" CHECK
 DMA-NEXT @ CYCLES @ > TRUE S" catch up leaves next request in future" CHECK
 DMA-CATCHUPS @ 0 S" ordinary catch-up fits event bound" CHECK
 ROW-SCENE 1000000000 CYCLES ! BOARD-STEP
 DMA-CATCHUPS @ 1 S" large time jump has bounded catch-up" CHECK
 DMA-BURSTS @ 256 S" scheduler bounds row requests per call" CHECK
 ROW-SCENE FALSE DISPLAY-ON ! 1000000000 CYCLES ! BOARD-STEP
 DMA-CATCHUPS @ 0 S" inactive large jump needs no catch-up batches" CHECK
 DMA-NEXT @ CYCLES @ > TRUE S" inactive jump rebases next request" CHECK
 TRUE DISPLAY-ON ! BOARD-STEP DMA-BYTES @ 0 S" enabling cannot invent transfers from inactive past" CHECK ;
CREATE DMA-TEST-ROM 256 ALLOT
: TEST-PROGRAM-BUS ( -- )
 FRESH-DMA TRUE DISPLAY-ON ! 0 DELIVERED# ! ['] COLLECT-DMA IS DMA-DELIVER
 DMA-TEST-ROM 256 $A7 FILL $11 RAM $9000 + C!
 DMA-TEST-ROM $90 1 MAP-ROM
 $44 8 DMA-REGISTER! $9000 4 DMA-WORD! $8000 5 DMA-WORD!
 1 2 DMA-TRANSFER DROP
 DELIVERED C@ $A7 S" DMA read follows mapped ROM instead of RAM shadow" CHECK
 CYCLES @ 8 S" DMA programbus read adds no CPU memory timing" CHECK
 $42 8 DMA-REGISTER! $9000 2 DMA-WORD! $4000 3 DMA-WORD!
 ['] DMA-SOURCE-TEST IS DMA-SOURCE 1 1 DMA-TRANSFER DROP
 DMA-TEST-ROM C@ $A7 S" DMA cannot write protected ROM" CHECK
 RAM $9000 + C@ $11 S" protected DMA write leaves RAM shadow unchanged" CHECK
 CYCLES @ 16 S" DMA programbus write adds no CPU memory timing" CHECK
 RAM $6000 + 8192 255 FILL RAM $6000 + $60 32 MAP-ROM
 $42 8 DMA-REGISTER! $6000 2 DMA-WORD! $4000 3 DMA-WORD!
 1 1 DMA-TRANSFER DROP $6000 READ 255 S" DMA cannot write empty ROM socket" CHECK ;
: TEST-GUEST-MODES ( -- )
 ROW-SCENE $C95F 5 DMA-WORD! ['] DMA-BOARD-STEP IS DMA-POLL
 ['] FRAME CATCH 0 S" reserved guest DMA kind does not stop host FRAME" CHECK
 DMA-FAULTS @ 0> TRUE S" reserved kind records diagnostic faults" CHECK
 DMA-LAST-FAULT @ 3 S" reserved kind fault reason" CHECK
 DMA-BYTES @ 0> TRUE S" reserved kind advances transfer accounting" CHECK
 ROW-SCENE $495F 5 DMA-WORD! ['] DMA-BOARD-STEP IS DMA-POLL
 ['] FRAME CATCH 0 S" unwired guest DMA source does not stop host FRAME" CHECK
 DMA-LAST-FAULT @ 1 S" unwired source fault reason" CHECK
 RAM $F300 + C@ 0 S" unwired DMA source never fabricates a memory byte" CHECK ;
VARIABLE DMA-NESTED-READS
: DMA-READ-STATUS { byte ch -- }
 byte ch 2DROP 8 DMA-REGISTER@ DROP 1 DMA-NESTED-READS +! ;
: DMA-THROW-TEST ( byte ch -- ) 2DROP -7777 THROW ;
: TEST-REENTRANCY ( -- )
 ROW-SCENE 0 DMA-NESTED-READS ! ['] DMA-READ-STATUS IS DMA-DELIVER
 ['] DMA-BOARD-STEP IS DMA-POLL BOARD-STEP
 DMA-NESTED-READS @ 120 S" status reads inside DMA do not recursively transfer" CHECK
 DMA-BYTES @ 120 S" nested status read preserves one row transfer" CHECK
 DMA-BUSY @ FALSE S" board guard released after successful row" CHECK
 ROW-SCENE ['] DMA-THROW-TEST IS DMA-DELIVER
 ['] BOARD-STEP CATCH -7777 S" custom device callback error is reported" CHECK
 DMA-BUSY @ FALSE S" board guard released after callback THROW" CHECK
 ['] NO-DMA-DELIVER IS DMA-DELIVER ['] BOARD-STEP CATCH 0 S" DMA can run after callback error" CHECK
 DMA-BYTES @ 120 S" failed callback does not advance byte count" CHECK ;
: TEST-CRTC-ORDER ( -- )
 ROW-SCENE 0 $51 PORT!
 DMA-BYTES @ 120 S" CRTC stop first services earlier row request" CHECK
 DISPLAY-ON @ FALSE S" CRTC stop after DMA sync" CHECK
 ROW-SCENE FALSE DISPLAY-ON ! 30000 CYCLES ! $20 $51 PORT!
 DMA-BYTES @ 0 S" CRTC start cannot replay inactive requests" CHECK
 BOARD-STEP DMA-BYTES @ 0 S" next request remains in future after CRTC start" CHECK ;
TEST-REGISTERS TEST-COUNT TEST-AUTOLOAD TEST-MODES TEST-BOARD TEST-CRTC-ORDER
TEST-PROGRAM-BUS TEST-GUEST-MODES TEST-REENTRANCY
[DEFINED] DMA-ROM-TEST [IF]
INCLUDE src/keyboard.fs
INCLUDE src/video.fs
: DMA-PERIPHERALS ( -- ) DMA-RESET ; ' DMA-PERIPHERALS IS PERIPHERAL-RESET
: TEST-DMA-ROM ( -- )
 ['] DMA-BOARD-STEP IS DMA-POLL POWER 120 FRAMES-RUN
 VRAM $F300 S" ROM stable video base" CHECK
 VRAM MEMORY@ [CHAR] N S" DMA ROM boot banner" CHECK
 VRAM 360 + MEMORY@ [CHAR] O S" DMA ROM Ok prompt" CHECK
 S" PRINT 2+3" TYPE-LINE 30 FRAMES-RUN
 VRAM 602 + MEMORY@ [CHAR] 5 S" DMA ROM keyboard arithmetic" CHECK
 RENDER DMA-BYTES @ 0> TRUE S" ROM enables display DMA" CHECK ;
TEST-DMA-ROM
[THEN]
DEPTH 0 S" DMA data stack balanced" CHECK
: FINISH-DMA ( -- ) CHECKS @ . ." dma checks, " FAILURES @ . ." failures" CR FAILURES @ IF -4599 THROW THEN ;
FINISH-DMA BYE
