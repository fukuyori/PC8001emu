\ SPDX-License-Identifier: GPL-3.0-or-later
\ Artificial guest and signals; no ROM or physical audio device.
INCLUDE src/all.fs
INCLUDE src/sr-audio.fs
ALSO AUDIO ALSO Z80 ALSO PC8001-OPN-NATIVE ALSO PC8001 DEFINITIONS DECIMAL
VARIABLE CHECKS VARIABLE FAILURES
: CHECK { got expected a n -- }
 1 CHECKS +! got expected <> IF 1 FAILURES +! ." FAIL " a n TYPE ." got=" got . ." expected=" expected . CR THEN ;
: FRESH ( -- ) MODEL-SR MODE-SR MODEL! RESET-DEVICES ;
: AT-TICK ( tick -- ) CYCLES ! SR-AUDIO-SYNC ;
: REG! ( value register -- ) $44 PORT! $45 PORT! ;
CREATE EXPECTED 4096 ALLOT VARIABLE EXPECTED-COUNT
: TEST-BOUNDARIES ( -- )
 FRESH MODEL-RUNNABLE? TRUE S" SR available with native backend" CHECK
 OPN4-I-HANDLE @ 0<> TRUE S" reset creates native chip" CHECK
 83 AT-TICK SOUND-SAMPLES @ 0 S" no sample at floor83" CHECK
 84 AT-TICK SOUND-SAMPLES @ 1 S" first sample at ceil84" CHECK
 166 AT-TICK SOUND-SAMPLES @ 1 S" second sample not early" CHECK
 167 AT-TICK SOUND-SAMPLES @ 2 S" second sample at ceil167" CHECK
 250 AT-TICK SOUND-SAMPLES @ 3 S" integral third sample" CHECK
 OPN4-SAMPLES @ SOUND-SAMPLES @ S" native and legacy counts aligned" CHECK
 SOUND-DROP 250 AT-TICK SOUND-COUNT @ 0 S" same tick cannot duplicate PCM" CHECK ;
: SIGNAL ( -- )
 100 0 REG! 0 1 REG! $3E 7 REG! 15 8 REG!
 $20 $40 PORT! $36 $0F PORT! 200 $0C PORT! 0 $0C PORT! 8 2 PORT! ;
: TEST-SPLIT ( -- )
 FRESH SIGNAL 10000 AT-TICK
 SOUND-BUFFER DUP EXPECTED-COUNT ! 2* EXPECTED SWAP MOVE
 SOUND-COUNT @ 120 S" 10000 ticks gives120 samples" CHECK
 FRESH SIGNAL 83 AT-TICK 84 AT-TICK 167 AT-TICK 2345 AT-TICK
 2345 AT-TICK 9999 AT-TICK 10000 AT-TICK
 SOUND-COUNT @ EXPECTED-COUNT @ S" split sample count" CHECK
 SOUND-BUFFER 2* EXPECTED OVER COMPARE 0 S" split mixed PCM matches single update" CHECK
 SOUND-DROPPED @ 0 S" split has no drops" CHECK
 OPN4-SAMPLES @ 120 S" native sample count" CHECK
 SOUND-DROP CYCLES @ { held } SR-AUDIO-SYNC
 CYCLES @ held S" sync does not advance guest time" CHECK
 SOUND-COUNT @ 0 S" dropping output leaves no stale PCM" CHECK ;
: TEST-CLIP ( -- )
 40000 SR-OPN-CURRENT ! -10000 SR-AUDIO-MIX 30000 S" clip only after combining sources" CHECK
 40000 SR-OPN-CURRENT ! 1000 SR-AUDIO-MIX 32767 S" positive final saturation" CHECK
 -40000 SR-OPN-CURRENT ! -1000 SR-AUDIO-MIX -32768 S" negative final saturation" CHECK
 FRESH ;
: TEST-CAPACITY ( -- )
 FRESH SIGNAL 400000 AT-TICK
 SOUND-SAMPLES @ 4800 S" full output still advances sample phase" CHECK
 OPN4-SAMPLES @ 4800 S" native remains aligned when output overflows" CHECK
 SOUND-DROPPED @ 4800 SOUND-CAPACITY - S" full output reports exact dropped samples" CHECK
 SOUND-DROP 400084 AT-TICK SOUND-COUNT @ 1 S" drain resumes at next sample without backlog" CHECK
 OPN4-SAMPLES @ SOUND-SAMPLES @ S" resumed native and legacy phases agree" CHECK ;
: TEST-IO ( -- )
 FRESH 100 0 REG! $44 PORT@ 128 AND 128 S" busy at register write" CHECK
 192 AT-TICK $44 PORT@ 128 AND 0 S" busy expires on machine clock" CHECK
 0 $44 PORT! $45 PORT@ 100 S" SSG register readback" CHECK
 0 7 REG! 14 $44 PORT! $45 PORT@ 255 S" SSG PA default external input" CHECK
 15 $44 PORT! $45 PORT@ 255 S" SSG PB default external input" CHECK
 FRESH SOUND-COUNT @ 0 S" reset clears PCM" CHECK
 OPN4-NOW @ 0 S" reset restarts chip time" CHECK
 SOUND-SAMPLES @ 0 S" reset clears sample phase" CHECK
 OPN4-IRQ? FALSE S" reset clears chip IRQ" CHECK ;
: POKE ( value address -- ) RAM + C! ;
VARIABLE DEADLINE VARIABLE ACK-TIME
: RECORD-ACK CYCLES @ ACK-TIME ! SR-IRQ-ACK ;
: IRQ-FIXTURE ( -- )
 FRESH 3 $31 PORT! RAM 65536 ERASE
 $8000 R.PC ! $F000 R.SP ! $20 R.I ! 2 R.IM ! 1 IFF1 ! 1 IFF2 !
 $76 $8000 POKE $00 $2008 POKE $90 $2009 POKE
 $3E $9000 POKE $4A $9001 POKE $32 $9002 POKE $00 $9003 POKE $A0 $9004 POKE $76 $9005 POKE
 0 $E6 PORT! 5 $E4 PORT!
 $FF $26 REG! $0A $27 REG! OPN4-NEXT DEADLINE !
 0 ACK-TIME ! ['] RECORD-ACK IS INT-ACKNOWLEDGE ;
: TEST-IRQ ( -- )
 IRQ-FIXTURE DEADLINE @ 0> TRUE S" native timer deadline exists" CHECK
 DEADLINE @ 200 + MACHINE-RUN
 SR-IRQ-ACK-COUNTS 4 CELLS + @ 1 S" timer reaches controller level4" CHECK
 RAM $A000 + C@ $4A S" native timer invokes guest IM2 handler" CHECK
 ACK-TIME @ DEADLINE @ >= TRUE S" IRQ not before native deadline" CHECK
 ACK-TIME @ DEADLINE @ - 4 < TRUE S" IRQ not delayed by256T slice" CHECK
 $44 PORT@ 2 AND 2 S" timer status retained after controller acknowledge" CHECK
 $20 $27 REG! OPN4-IRQ? FALSE S" guest clears native timer flag" CHECK
 IRQ-FIXTURE $82 $33 PORT! DEADLINE @ 20 + MACHINE-RUN
 SR-IRQ-ACKS @ 0 S" sound mask prevents CPU acknowledge" CHECK
 OPN4-IRQ? TRUE S" sound mask retains chip IRQ" CHECK
 SR-IRQ-PENDING @ 16 AND 16 S" sound request retained by controller" CHECK
 $80 $33 PORT! CYCLES @ 200 + MACHINE-RUN
 RAM $A000 + C@ $4A S" unmask accepts pending sound IRQ" CHECK
 SR-IRQ-ACK-COUNTS 4 CELLS + @ 1 S" E6 timer bit does not gate sound IRQ" CHECK ;
VARIABLE STARTED-DEADLINE
: RECORD-TIMER-OUT { value port -- }
 value port SR-AUDIO-PORT!
 port 255 AND $45 = value 5 = AND IF SR-AUDIO-DEADLINE STARTED-DEADLINE ! THEN ;
CREATE START-TIMER-PROGRAM
 $3E C, $24 C, $D3 C, $44 C, $3E C, $FF C, $D3 C, $45 C,
 $3E C, $25 C, $D3 C, $44 C, $3E C, $03 C, $D3 C, $45 C,
 $3E C, $27 C, $D3 C, $44 C, $3E C, $05 C, $D3 C, $45 C,
 $FB C, $76 C,
: TEST-CPU-STARTS-TIMER ( -- )
 IRQ-FIXTURE 0 $27 REG! 0 IFF1 ! 0 IFF2 !
 START-TIMER-PROGRAM RAM $8000 + 26 MOVE
 0 STARTED-DEADLINE ! ['] RECORD-TIMER-OUT IS MACHINE-OUT
 1000 MACHINE-RUN
 STARTED-DEADLINE @ 0> TRUE S" CPU OUT starts timer during active RUN" CHECK
 STARTED-DEADLINE @ 1000 < TRUE S" new timer deadline precedes original RUN limit" CHECK
 ACK-TIME @ STARTED-DEADLINE @ >= TRUE S" dynamic timer not acknowledged early" CHECK
 ACK-TIME @ STARTED-DEADLINE @ - 4 < TRUE S" CPU OUT shortens RUN to new timer deadline" CHECK
 RAM $A000 + C@ $4A S" dynamically started timer invokes IM2 handler" CHECK
 SR-IRQ-ACK-COUNTS 4 CELLS + @ 1 S" dynamically started timer has one acknowledge" CHECK ;
: TEST-OFFSET-RESET ( -- )
 FRESH 1000 AT-TICK SR-AUDIO-RESET
 SR-AUDIO-ORIGIN @ 1000 S" audio-only reset keeps current CPU origin" CHECK
 1083 AT-TICK SOUND-SAMPLES @ 0 S" shifted first sample not early" CHECK
 1084 AT-TICK SOUND-SAMPLES @ 1 S" shifted first sample at ceil boundary" CHECK
 OPN4-NOW @ 84 S" chip clock relative to new origin" CHECK
 1250 AT-TICK SOUND-SAMPLES @ 3 S" shifted integral sample boundary" CHECK
 OPN4-SAMPLES @ 3 S" shifted native phase agrees" CHECK ;
VARIABLE FOREIGN-HANDLE
: TEST-LIFETIME ( -- )
 FRESH SR-AUDIO-CLOSE OPN4-I-HANDLE @ 0 S" close clears handle" CHECK
 SR-AUDIO-CLOSE OPN4-I-HANDLE @ 0 S" repeated close safe" CHECK
 RESET-DEVICES OPN4-I-HANDLE @ 0<> TRUE S" reset reopens after close" CHECK
 SR-AUDIO-CLOSE
 SND-CHIP-YM2203 4000000 48000 1 SND-CHIP-PARTS32 SND-CHIP-CREATE THROW FOREIGN-HANDLE !
 FOREIGN-HANDLE @ OPN4-I-HANDLE ! SR-AUDIO-RESTORE
 OPN4-I-HANDLE @ 0 S" restore discards serialized handle number" CHECK
 FOREIGN-HANDLE @ SND-CHIP-TIME THROW 0 S" restore does not destroy foreign handle" CHECK
 FOREIGN-HANDLE @ SND-CHIP-DESTROY THROW
 RESET-DEVICES
 MODEL-MK2 MODE-N80 MODEL! RESET-DEVICES
 OPN4-I-HANDLE @ 0 S" switching model closes SR chip" CHECK
 83 CYCLES ! SOUND-TICK SOUND-SAMPLES @ 1 S" mkII floor sample timing restored" CHECK
 ACTION-OF SOUND-SAMPLE-MIX ['] NOOP = TRUE S" mkII mix hook restored" CHECK
 MODEL-SR MODE-SR MODEL! RESET-DEVICES
 OPN4-I-HANDLE @ 0<> TRUE S" switching back creates chip" CHECK ;
: RUN-TESTS TEST-BOUNDARIES TEST-SPLIT TEST-CLIP TEST-CAPACITY TEST-IO TEST-IRQ TEST-CPU-STARTS-TIMER TEST-OFFSET-RESET TEST-LIFETIME ;
: FINISH
 SR-AUDIO-CLOSE MODEL-PC8001 MODE-N MODEL! RESET-DEVICES
 DEPTH 0 S" stack balanced" CHECK
 CHECKS @ . ." SR audio machine checks, " FAILURES @ . ." failures" CR
 FAILURES @ IF -4699 THROW THEN ;
RUN-TESTS FINISH BYE
