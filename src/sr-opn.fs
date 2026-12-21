\ SSG sample arithmetic below is adapted from ymfm; retained license follows.
\ BSD 3-Clause License
\
\ Copyright (c) 2021, Aaron Giles
\ All rights reserved.
\
\ Redistribution and use in source and binary forms, with or without
\ modification, are permitted provided that the following conditions are met:
\
\ 1. Redistributions of source code must retain the above copyright notice, this
\    list of conditions and the following disclaimer.
\
\ 2. Redistributions in binary form must reproduce the above copyright notice,
\    this list of conditions and the following disclaimer in the documentation
\    and/or other materials provided with the distribution.
\
\ 3. Neither the name of the copyright holder nor the names of its
\    contributors may be used to endorse or promote products derived from
\    this software without specific prior written permission.
\
\ THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS "AS IS"
\ AND ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE
\ IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR PURPOSE ARE
\ DISCLAIMED. IN NO EVENT SHALL THE COPYRIGHT HOLDER OR CONTRIBUTORS BE LIABLE
\ FOR ANY DIRECT, INDIRECT, INCIDENTAL, SPECIAL, EXEMPLARY, OR CONSEQUENTIAL
\ DAMAGES (INCLUDING, BUT NOT LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR
\ SERVICES; LOSS OF USE, DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER
\ CAUSED AND ON ANY THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY,
\ OR TORT (INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE
\ OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
\ SPDX-License-Identifier: MIT AND BSD-3-Clause
\ 4 MHz adapter adapted from FM7emu e104ca8 src/fm-card.fs (Copyright fukuyori).
\ Core and SSG BSD notices retained; see vendor/ym2203/LICENSE-*.txt.
\ Standalone prototype: no machine I/O or host device is attached.
[UNDEFINED] PC88-OPN [IF] INCLUDE vendor/ym2203/opn.fs [THEN]
ALSO PC88-FM ALSO PC88-FM-CHIP ALSO PC88-SSG ALSO PC88-SSG-NOISE
ALSO PC88-SSG-ENVELOPE ALSO PC88-OPN ALSO PC88-OPN-TIMER ALSO PC88-OPN-PHASE
VOCABULARY PC8001-OPN
ALSO PC8001-OPN DEFINITIONS
4000000 CONSTANT OPN4-I-HZ
VARIABLE OPN4-I-PRESENT TRUE OPN4-I-PRESENT !
CREATE OPN4-I-FM /FM ALLOT CREATE OPN4-I-OPN /OPN ALLOT
CREATE OPN4-I-TIMER /OPT ALLOT CREATE OPN4-I-PHASE /OPH ALLOT
CREATE OPN4-I-TONE /SSG-TONE ALLOT CREATE OPN4-I-NOISE /SSG-NOISE ALLOT
CREATE OPN4-I-ENVELOPE /SSG-ENVELOPE ALLOT
VARIABLE OPN4-I-CLOCK VARIABLE OPN4-I-SSG-DUE VARIABLE OPN4-I-DAC
VARIABLE OPN4-I-COMMAND VARIABLE OPN4-I-DATA
VARIABLE OPN4-I-DEADLINE
VARIABLE OPN4-I-TIMER-DUE VARIABLE OPN4-I-NATIVE-DUE VARIABLE OPN4-I-SSG-CLOCKS
DEFER OPN4-I-IRQ-UPDATE ' NOOP IS OPN4-I-IRQ-UPDATE
\ Host controller integration is separate; callbacks receive chip clock and OPN.
DEFER OPN4-I-PORT-A-IN DEFER OPN4-I-PORT-B-IN
: OPN4-I-UNPRESSED ( now opn -- byte ) 2DROP $FF ;
' OPN4-I-UNPRESSED IS OPN4-I-PORT-A-IN
' OPN4-I-UNPRESSED IS OPN4-I-PORT-B-IN
: OPN4-I-IRQ? ( -- flag )
 OPN4-I-PRESENT @ IF OPN4-I-TIMER OPT-IRQ@ 0<> ELSE FALSE THEN ;
: OPN4-I-IRQ-OBSERVE ( line now timer -- ) 2DROP DROP OPN4-I-IRQ-UPDATE ;
: OPN4-I-SSG-DIVIDER ( -- clocks )
 OPN4-I-OPN OPN-PRESCALE@ CASE 6 OF 16 ENDOF 3 OF 8 ENDOF 4 SWAP ENDCASE ;
: OPN4-I-DEADLINE-UPDATE ( -- )
 OPN4-I-TIMER OPT-NEXT-DUE DUP OPN4-I-TIMER-DUE !
 DUP 0< IF DROP 9223372036854775807 ELSE
  THEN OPN4-I-DEADLINE ! ;
: OPN4-I-RESET ( -- )
 OPN4-I-FM OPN4-I-TIMER OPT-INIT OPN4-I-FM OPN4-I-OPN OPN-INIT
 OPN4-I-PHASE OPH-INIT
 OPN4-I-PHASE OPH-NEXT-NATIVE@ OPN4-I-NATIVE-DUE !
 OPN4-I-SSG-DIVIDER OPN4-I-SSG-CLOCKS !
 OPN4-I-OPN OPN>SSG + DUP OPN4-I-TONE SSG-TONE-INIT
 DUP OPN4-I-NOISE SSG-NOISE-INIT OPN4-I-ENVELOPE SSG-ENVELOPE-INIT
 ['] OPN4-I-PORT-A-IN ['] OPN4-I-PORT-B-IN OPN4-I-OPN OPN-INPUTS!
 ['] OPN4-I-IRQ-OBSERVE OPN4-I-TIMER OPT-IRQ-OBSERVER!
 0 OPN4-I-CLOCK ! 0 OPN4-I-SSG-DUE ! 0 OPN4-I-DAC !
 0 OPN4-I-COMMAND ! 0 OPN4-I-DATA ! OPN4-I-DEADLINE-UPDATE OPN4-I-IRQ-UPDATE ;
: OPN4-I-PHASE-COMMIT { at native | phase next steps -- }
 OPN4-I-PHASE TO phase
 \ The enclosing event loop has visited every native tick up to this point.
 \ Keep the current index origin, including its 32-bit wrap, when skipping grids.
 native phase OPH>TICKS + @ 9223372036854775807 = AND IF
  at phase OPH-BEFORE at phase OPH-SAMPLE DROP EXIT
 THEN
 at 4 / 1+ 4 * TO next
 next phase OPH>NEXT-GRID + @ - 4 / TO steps
 phase OPH>INDEX + DUP @ steps + $FFFFFFFF AND SWAP !
 next phase OPH>NEXT-GRID + ! at phase OPH>NOW + !
 native IF 1 phase OPH>TICKS + +! THEN ;
: OPN4-I-NEXT-NATIVE { | phase index repeat distance -- at }
 \ Owner-only path: OPN4-I-TO has checked this context at batch entry,
 \ and PHASE-COMMIT preserves its invariants. Keep the overflow guard.
 OPN4-I-PHASE TO phase
 phase OPH>INDEX + @ TO index phase OPH>SCALE + @ 3 * TO repeat
 repeat index repeat MOD - repeat MOD 4294967296 index - MIN TO distance
 distance 9223372036854775807 phase OPH>NEXT-GRID + @ - 4 / >
 IF -8840 THROW THEN
 phase OPH>NEXT-GRID + @ distance 4 * + ;
: OPN4-I-TO-INNER { target | due timer-due native-due ssg-clocks -- }
 OPN4-I-NATIVE-DUE @ TO native-due
 OPN4-I-TIMER-DUE @ TO timer-due
 OPN4-I-SSG-CLOCKS @ TO ssg-clocks
 BEGIN
  native-due OPN4-I-SSG-DUE @ MIN TO due
  timer-due 0>= IF due timer-due MIN TO due THEN
  due target <= WHILE
  due timer-due = IF
   due OPN4-I-TIMER OPT-ADVANCE OPN4-I-DEADLINE-UPDATE
   OPN4-I-TIMER-DUE @ TO timer-due
  THEN
  due native-due = IF
   due TRUE OPN4-I-PHASE-COMMIT
   OPN4-I-FM FM-CHIP-STEP OPN4-I-DAC !
   OPN4-I-NEXT-NATIVE TO native-due
   native-due OPN4-I-NATIVE-DUE !
  THEN
  due OPN4-I-SSG-DUE @ = IF
   OPN4-I-TONE SSG-TONE-CLOCK OPN4-I-NOISE SSG-NOISE-CLOCK
   OPN4-I-ENVELOPE SSG-ENVELOPE-CLOCK
   ssg-clocks OPN4-I-SSG-DUE +!
  THEN
 REPEAT
 \ Consume the remaining non-native output grid before a same-time bus write.
 \ Otherwise a new prescaler could retrospectively turn that grid into a tick.
 target FALSE OPN4-I-PHASE-COMMIT
 \ No timer is due: all due events, including CSM/IRQ callbacks, ran above.
 target OPN4-I-TIMER OPT>NOW + ! target OPN4-I-CLOCK !
 OPN4-I-TIMER OPT>STATUS + @ 3 AND OPN4-I-OPN OPN>STATUS + ! ;
: OPN4-I-TO { maincycles | target due timer-due native-due ssg-clocks -- }
 OPN4-I-PRESENT @ 0= IF EXIT THEN
 maincycles TO target
 target OPN4-I-CLOCK @ < IF OPN-TIME-ERROR THROW THEN
 \ Public component guards remain unchanged; this owner checks once per batch.
 OPN4-I-PHASE OPH-CHECK DROP target OPN4-I-PHASE OPH-TIME-CHECK
 OPN4-I-TIMER OPT-MUTABLE DROP
 target OPN4-I-TIMER OPT>NOW + @ < IF OPT-TIME-ERROR THROW THEN
 OPN4-I-OPN OPN-CHECK DROP
 target OPN4-I-TO-INNER ;
: OPN4-I-NEXT ( -- maincycles )
 OPN4-I-PRESENT @ IF OPN4-I-DEADLINE @ ELSE 9223372036854775807 THEN ;
: OPN4-I-FM-SAMPLE ( -- signed16 ) OPN4-I-PRESENT @ IF OPN4-I-DAC @ ELSE 0 THEN ;
: OPN4-I-SSG-SAMPLE-INNER { | noise-bit envelope-level regs mixer volume total -- sum3 }
 OPN4-I-TONE SSG>REGS + @ TO regs
 \ Fixed zero volume is silent regardless of the running tone/noise counters.
 \ Include bit4 so envelope-controlled channels always take the normal path.
 regs 8 + C@ regs 9 + C@ OR regs 10 + C@ OR 31 AND 0= IF 0 EXIT THEN
 OPN4-I-NOISE SSG-NOISE-BIT@ TO noise-bit
 OPN4-I-ENVELOPE SSG-ENVELOPE-VOLUME TO envelope-level
 \ This owner has three known channels and validated contexts. Avoid repeated
 \ public SSG-OUTPUT argument checks for each channel; preserve its arithmetic.
 regs 7 + C@ TO mixer 0 TO total
 3 0 DO
  mixer I RSHIFT 1 AND OPN4-I-TONE SSG>STATES + I CELLS + @ OR
  mixer I 3 + RSHIFT 1 AND noise-bit OR AND IF
   regs I 8 + + C@ TO volume
   volume 16 AND IF envelope-level ELSE volume 15 AND 2* DUP IF 1 OR THEN THEN
   CELLS SSG-AMPLITUDES + @ total + TO total
  THEN
 LOOP total ;
: OPN4-I-SSG-SAMPLE ( -- sum3 )
 OPN4-I-PRESENT @ 0= IF 0 EXIT THEN
 OPN4-I-OPN OPN-CHECK DROP OPN4-I-TONE SSG-CHECK DROP OPN4-I-SSG-SAMPLE-INNER ;
: OPN4-I-RENDER-SAMPLE ( -- sum3 signed16 )
 \ Internal renderer path immediately after OPN4-I-TO; component APIs keep
 \ their own guards. Keep one presence check in case an IRQ observer toggled it.
 OPN4-I-PRESENT @ IF OPN4-I-SSG-SAMPLE-INNER OPN4-I-DAC @ ELSE 0 0 THEN ;
: OPN4-I-SAMPLE ( -- raw ) OPN4-I-FM-SAMPLE OPN4-I-SSG-SAMPLE + ;
: OPN4-I-REGISTER! { value | reg now deadline -- }
 OPN4-I-OPN OPN-ADDRESS@ TO reg OPN4-I-CLOCK @ TO now
 reg 36 40 WITHIN IF
  now OPN4-I-OPN OPN-DATA-DEADLINE TO deadline
  value reg now OPN4-I-PHASE OPH-TICKS@ OPN4-I-TIMER OPT-WRITE
  OPN4-I-DEADLINE-UPDATE
  now deadline OPN4-I-OPN OPN-DATA-FINISH
 ELSE value now OPN4-I-OPN OPN-DATA! THEN
 reg 13 = IF OPN4-I-ENVELOPE SSG-ENVELOPE-RETRIGGER THEN
 OPN4-I-TIMER OPT-STATUS@ OPN4-I-OPN OPN-STATUS-FLAGS! ;
: OPN4-I-CONTROL! { command | now scale -- }
 command 15 AND DUP OPN4-I-COMMAND ! OPN4-I-CLOCK @ TO now
 CASE
  2 OF OPN4-I-DATA @ OPN4-I-REGISTER! ENDOF
  3 OF OPN4-I-OPN OPN-PRESCALE@ TO scale
   OPN4-I-DATA @ now OPN4-I-OPN OPN-ADDRESS!
   scale OPN4-I-OPN OPN-PRESCALE@ <> IF
    OPN4-I-OPN OPN-PRESCALE@ now OPN4-I-TIMER OPT-SCALE!
    OPN4-I-DEADLINE-UPDATE
    now OPN4-I-PHASE OPH-NOW@ =
    now OPN4-I-PHASE OPH-NEXT-SAMPLE@ 4 - = AND IF
     OPN4-I-OPN OPN-PRESCALE@ now OPN4-I-PHASE OPH-SCALE-AFTER!
    ELSE OPN4-I-OPN OPN-PRESCALE@ now OPN4-I-PHASE OPH-SCALE! THEN
    \ The upstream resampler preserves its global four-clock sample index.
    OPN4-I-PHASE OPH-NEXT-NATIVE@ OPN4-I-NATIVE-DUE !
    OPN4-I-SSG-DIVIDER OPN4-I-SSG-CLOCKS !
    now OPN4-I-SSG-CLOCKS @ / 1+ OPN4-I-SSG-CLOCKS @ * OPN4-I-SSG-DUE !
   THEN ENDOF
 ENDCASE ;

48000 CONSTANT OPN4-RATE
4096 CONSTANT OPN4-CAPACITY
CREATE OPN4-I-PCM OPN4-CAPACITY 2* ALLOT
VARIABLE OPN4-NOW VARIABLE OPN4-SAMPLES VARIABLE OPN4-DROPPED
VARIABLE OPN4-I-COUNT VARIABLE OPN4-I-DC
: OPN4-RESET ( -- )
 OPN4-I-RESET 0 OPN4-NOW ! 0 OPN4-SAMPLES ! 0 OPN4-DROPPED !
 0 OPN4-I-COUNT ! 0 OPN4-I-DC ! ;
: OPN4-I-STORE { sample -- }
 OPN4-I-COUNT @ OPN4-CAPACITY < IF
  OPN4-I-PCM OPN4-I-COUNT @ 2* + { addr }
  sample 255 AND addr C! sample 8 RSHIFT 255 AND addr 1+ C! 1 OPN4-I-COUNT +!
 ELSE 1 OPN4-DROPPED +! THEN 1 OPN4-SAMPLES +! ;
: OPN4-TO { target | count tick raw fm-sample -- }
 target OPN4-NOW @ < target 0< OR target 9223372036854775500 > OR IF OPN-TIME-ERROR THROW THEN
 OPN4-I-CLOCK @ OPN4-I-TO
 target OPN4-RATE OPN4-I-HZ */ TO count
 BEGIN OPN4-SAMPLES @ count < WHILE
  \ Exact 48kHz boundaries rounded UP to an integer chip clock. This pairs
  \ with floor(target*rate/clock) and never generates a sample behind a bus write.
  OPN4-SAMPLES @ 1+ OPN4-I-HZ OPN4-RATE */MOD SWAP IF 1+ THEN TO tick
  tick OPN4-I-TO-INNER
  \ Honor the owner's presence gate for both sources, as in FM7's renderer.
  \ The DC filter retains its state and decays toward zero while muted.
  OPN4-I-RENDER-SAMPLE TO fm-sample 3 / TO raw
  raw 16 LSHIFT OPN4-I-DC @ - 1024 / OPN4-I-DC +!
  raw OPN4-I-DC @ 16 RSHIFT - 8 / fm-sample 8 / +
  -32768 MAX 32767 MIN OPN4-I-STORE
 REPEAT
 target OPN4-I-TO-INNER target OPN4-NOW ! ;
: OPN4-ADDRESS! { value at -- }
 at OPN4-TO value OPN4-I-DATA ! 3 OPN4-I-CONTROL! ;
: OPN4-DATA! { value at -- }
 at OPN4-TO value 255 AND OPN4-I-REGISTER! ;
: OPN4-STATUS@ { at -- byte }
 at OPN4-TO at OPN4-I-OPN OPN-STATUS@ ;
: OPN4-DATA@ { at -- byte }
 at OPN4-TO at OPN4-I-OPN OPN-DATA@ ;
: OPN4-IRQ? ( -- flag ) OPN4-I-IRQ? ;
: OPN4-NEXT ( -- deadline|-1 ) OPN4-I-TIMER OPT-NEXT-DUE ;
: OPN4-BUFFER ( -- addr frames ) OPN4-I-PCM OPN4-I-COUNT @ ;
: OPN4-DROP ( -- ) 0 OPN4-I-COUNT ! ;
OPN4-RESET
PREVIOUS PREVIOUS PREVIOUS PREVIOUS PREVIOUS PREVIOUS PREVIOUS PREVIOUS PREVIOUS
DEFINITIONS
