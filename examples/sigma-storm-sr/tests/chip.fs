\ Shared by the sound tests: every write to the YM2203 is noted on its way.
INCLUDE examples/sigma-storm-sr/tests/lib.fs
CREATE CHIP 256 ALLOT CHIP 256 ERASE
VARIABLE CHIP-REG VARIABLE WRITES VARIABLE ON# VARIABLE OFF#
VARIABLE NOTES-OK VARIABLE NOTES-BAD VARIABLE LAST-LEAD VARIABLE GAP-MIN VARIABLE GAP-MAX VARIABLE PEAK9 VARIABLE PEAK10
\ The frequency in mHz of the twelve notes from C0, equal temperament of A4 = 440 Hz.
CREATE OCTAVE0 16352 , 17324 , 18354 , 19445 , 20602 , 21827 , 23125 , 24500 , 25957 , 27500 , 29135 , 30868 ,
: NOTE-MHZ { note -- mhz } OCTAVE0 note 12 - 12 MOD CELLS + @ note 12 - 12 / LSHIFT ;
\ What an FM channel is set to, from its block and F number: 4 MHz / 72 is the sample rate.
: CHAN-MHZ { ch | hi -- mhz } CHIP $A4 + ch + C@ TO hi
 hi 7 AND 8 LSHIFT CHIP $A0 + ch + C@ OR 1 hi 3 RSHIFT 7 AND LSHIFT * 4000000000 * 72 / 2097152 / ;
: SCORE-NOTE ( ch -- note ) S-MUPOS RAM + C@ 3 * + S-MUBASE R16@ + RAM + C@ ;
: NEAR? { a b -- f } a b - ABS 250 * b < ;
: KEY-ON { ch | note -- } 1 ON# +! ch SCORE-NOTE TO note
 note 12 108 WITHIN IF ch CHAN-MHZ note NOTE-MHZ NEAR? ELSE FALSE THEN IF 1 NOTES-OK +! ELSE 1 NOTES-BAD +! THEN ;
: NOTED { value reg -- } value CHIP reg + C! 1 WRITES +!
 reg 40 = IF value 240 AND IF value 3 AND KEY-ON ELSE 1 OFF# +! THEN THEN
 reg 9 = IF value PEAK9 @ MAX PEAK9 ! THEN reg 10 = IF value PEAK10 @ MAX PEAK10 ! THEN ;
: LISTEN { value port -- }
 port 255 AND $44 = IF value 255 AND CHIP-REG ! THEN
 port 255 AND $45 = IF value 255 AND CHIP-REG @ NOTED THEN value port SR-AUDIO-PORT! ;
: LISTENING ['] LISTEN IS MACHINE-OUT ;
: ZERO-COUNTS 0 WRITES ! 0 ON# ! 0 OFF# ! 0 NOTES-OK ! 0 NOTES-BAD ! 0 PEAK9 ! 0 PEAK10 ! ;
\ How many notes the rows of a tune from pos on have: the cells which are neither silence nor hold.
: ROW-NOTES { tune pos rows -- n } 0 rows 3 * 0 DO pos 3 * I + 384 MOD tune + RAM + C@ 12 108 WITHIN - LOOP ;
\ n fields, in steps in which the ship stays unhurt and awake.
: UNHURT ( n -- ) 4 / 0 DO 99 S-INV BYTE! 4 FR LOOP ;
\ Rows of a tune, six fields each, from wherever it is now; 128 are all of it. The edges may cut a row.
: PLAYS { tune rows a n | want -- } tune S-MUPOS RAM + C@ rows ROW-NOTES TO want
 S-MUBASE R16@ tune = a n OK? S-MUON RAM + C@ S" and is on" OK?
 ZERO-COUNTS rows 6 * UNHURT
 ." notes " ON# @ . ." of " want . ." right " NOTES-OK @ . ." wrong " NOTES-BAD @ . CR
 S-MUBASE R16@ tune = S" it went on all the time" OK?
 NOTES-BAD @ 0= S" every note is that of the score, in tune" OK? ON# @ want - ABS 4 < S" none is missing" OK? ;
\ An empty stage whose last wave never comes, for behind it the warning of the boss would sound.
: EMPTY-STAGE 59 S" NEXTW" V! 0 S" TIME" V! 0 S" PHASE" V! 0 S" PTIME" V! 0 S-MSGN BYTE!
 S-FOES RAM + S-MAXFOE 18 * ERASE S-BULLETS RAM + S-MAXBUL 9 * ERASE 0 S-INV BYTE! ;
: QUIET-NOW? ( -- f ) ZERO-COUNTS 60 UNHURT ON# @ 0= ;
