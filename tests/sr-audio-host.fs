\ SPDX-License-Identifier: GPL-3.0-or-later
\ Synthetic host clock and events; never opens a window or PCM device.
INCLUDE src/all.fs
INCLUDE src/host.fs
INCLUDE src/sr-audio.fs
ALSO GRAPHICS ALSO Z80 ALSO PC8001-OPN-NATIVE ALSO PC8001 DEFINITIONS DECIMAL
VARIABLE CHECKS VARIABLE FAILURES VARIABLE CLOCK-US VARIABLE NEXT-KEY
: CHECK { got expected a n -- }
 1 CHECKS +! got expected <> IF 1 FAILURES +! ." FAIL " a n TYPE ." got=" got . ." expected=" expected . CR THEN ;
: FAKE-NOW CLOCK-US @ ;
: FAKE-WAIT 1000 * CLOCK-US +! ;
: FAKE-KEY NEXT-KEY @ -1 NEXT-KEY ! ;
' FAKE-NOW IS HOST-NOW ' FAKE-WAIT IS HOST-WAIT ' FAKE-KEY IS HOST-KEY
' NOOP IS HOST-SHOW ' FALSE IS HOST-FOCUS? ' NO-CARRIER IS HOST-CLOSE-COUNT
' NO-SCAN IS HOST-SCAN?
: SETUP ( -- )
 MODEL-SR MODE-SR MODEL! RESET-DEVICES
 RAM 65536 ERASE SR-BASIC-ROM 40960 ERASE
 0 CLOCK-US ! -1 NEXT-KEY ! 0 HOST-PCM ! 0 HOST-FRAMES ! 0 HOST-LIMIT !
 FALSE HOST-PAUSED ! FALSE HOST-QUIT ! 0 HOST-CLOSES !
 0 MENU-STATE ! FALSE MENU-RELEASE ! HOST-REBASE ;
VARIABLE HELD-CYCLES VARIABLE HELD-SAMPLES
: TEST-HOST-PAUSE ( -- )
 SETUP 1000 CYCLES ! SR-AUDIO-SYNC
 SOUND-COUNT @ 12 S" pending audio before pause" CHECK
 CYCLES @ HELD-CYCLES ! SOUND-SAMPLES @ HELD-SAMPLES !
 K-F9 NEXT-KEY ! HOST-TICK
 HOST-PAUSED @ TRUE S" F9 pauses SR" CHECK
 SOUND-COUNT @ 0 S" pausing drops pending PCM" CHECK
 4 0 DO HOST-TICK LOOP
 CYCLES @ HELD-CYCLES @ S" paused CPU time frozen" CHECK
 OPN4-NOW @ HELD-CYCLES @ S" paused chip time frozen" CHECK
 SOUND-SAMPLES @ HELD-SAMPLES @ S" paused sample phase frozen" CHECK
 SOUND-COUNT @ 0 S" paused ticks do not restore old PCM" CHECK
 HOST-FRAMES @ 0 S" paused host has no guest frames" CHECK
 K-F9 NEXT-KEY ! HOST-TICK
 HOST-PAUSED @ FALSE S" F9 resumes SR" CHECK
 HOST-FRAMES @ 1 S" resumed tick executes one frame" CHECK
 CYCLES @ HELD-CYCLES @ > TRUE S" CPU advances after resume" CHECK
 OPN4-NOW @ CYCLES @ S" native time follows resumed CPU" CHECK
 SOUND-SAMPLES @ CYCLES @ 48000 4000000 */ S" resumed sample phase matches CPU" CHECK
 OPN4-SAMPLES @ SOUND-SAMPLES @ S" resumed native and legacy phases agree" CHECK
 SOUND-COUNT @ 0 S" silent host drains resumed PCM" CHECK
 CYCLES @ HELD-CYCLES ! SOUND-SAMPLES @ HELD-SAMPLES !
 K-F9 NEXT-KEY ! HOST-TICK HOST-TICK
 CYCLES @ HELD-CYCLES @ S" second pause freezes progressed CPU" CHECK
 SOUND-SAMPLES @ HELD-SAMPLES @ S" second pause retains progressed sample phase" CHECK
 K-F10 NEXT-KEY ! HOST-TICK
 HOST-PAUSED @ TRUE S" reset preserves host pause selection" CHECK
 CYCLES @ 0 S" F10 resets CPU during pause" CHECK
 OPN4-NOW @ 0 S" F10 resets chip during pause" CHECK
 SOUND-SAMPLES @ 0 S" F10 clears sample phase" CHECK
 SOUND-COUNT @ 0 S" F10 leaves no old PCM" CHECK
 OPN4-I-HANDLE @ 0<> TRUE S" reset retains active native chip" CHECK
 SR-AUDIO-CLOSE OPN4-I-HANDLE @ 0 S" close releases chip after paused reset" CHECK
 K-F10 NEXT-KEY ! HOST-TICK
 OPN4-I-HANDLE @ 0<> TRUE S" paused reset reopens closed chip" CHECK
 HOST-PCM @ 0 S" no physical PCM device used" CHECK ;
: FINISH
 SR-AUDIO-CLOSE MODEL-PC8001 MODE-N MODEL! RESET-DEVICES
 DEPTH 0 S" stack balanced" CHECK
 CHECKS @ . ." SR audio host checks, " FAILURES @ . ." failures" CR
 FAILURES @ IF -4699 THROW THEN ;
TEST-HOST-PAUSE FINISH BYE
