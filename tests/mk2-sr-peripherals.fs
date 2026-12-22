\ SPDX-License-Identifier: GPL-3.0-or-later
\ Five machine/mode combinations, synthetic glyphs/RAM/D88 and injected host input.
INCLUDE src/all.fs
INCLUDE src/host.fs
INCLUDE src/sr-audio.fs
ALSO GRAPHICS ALSO Z80 ALSO PC8001 DEFINITIONS DECIMAL
VARIABLE CHECKS VARIABLE FAILURES VARIABLE NEXT-KEY VARIABLE FOCUS
CREATE SCANS 256 ALLOT CREATE FIXTURE $2B0 ALLOT
: CHECK { got expected a n -- }
 1 CHECKS +! got expected <> IF 1 FAILURES +! ." FAIL " a n TYPE ." got=" got . ." expected=" expected . CR THEN ;
: FAKE-KEY NEXT-KEY @ -1 NEXT-KEY ! ;
: FAKE-SCAN ( scan -- flag ) SCANS + C@ 0<> ;
: FAKE-FOCUS FOCUS @ ;
' FAKE-KEY IS HOST-KEY ' FAKE-SCAN IS HOST-SCAN? ' FAKE-FOCUS IS HOST-FOCUS?
' NO-CARRIER IS HOST-CLOSE-COUNT
: KEY ( key -- ) NEXT-KEY ! HOST-POLL ;
: SETUP { model mode -- }
 MODEL-AUDIO-CLOSE EXP-NONE EXP-MODEL ! model mode MODEL! RESET-DEVICES
 -1 NEXT-KEY ! TRUE FOCUS ! SCANS 256 ERASE
 0 HOST-PCM ! 0 HOST-CLOSES ! 0 HOST-QUIT ! 0 HOST-LIMIT !
 0 MENU-STATE ! FALSE MENU-RELEASE ! 0 KANA-LOCK ! 0 KANA-PREVIOUS !
 TRUE PCG-ENABLED ! 3 SOUND-VOICES ! ;
: TEST-PCG ( -- )
 FONT-ROM 2048 $11 FILL FONT-ROM 2048 + 2048 $22 FILL
 $A5 0 PORT! 0 1 PORT! $10 2 PORT! 0 2 PORT!
 PCG-RAM 1024 + C@ $A5 S" PCG port falling-edge write" CHECK
 $80 0 FALSE GLYPH $A5 S" written PCG glyph selected" CHECK
 K-F6 KEY PCG-ENABLED @ FALSE S" F6 disables PCG" CHECK
 $80 0 FALSE GLYPH $11 S" F6 selects ROM glyph" CHECK
 K-F6 KEY $80 0 FALSE GLYPH $A5 S" F6 restores PCG glyph" CHECK
 $30 2 PORT! 0 2 PORT! PCG-RAM 1024 + C@ $11 S" PCG port ROM-copy" CHECK
 MODEL-ID @ MODEL-SR = IF
  $33 SR-REG@ 16 OR $33 PORT!
  $A0 0 FALSE GLYPH $22 S" SR hira selection in every initial mode" CHECK
  $80 0 FALSE GLYPH $11 S" hira leaves neighboring PCG unchanged" CHECK
  $33 SR-REG@ 16 INVERT AND $33 PORT!
  $A0 0 FALSE GLYPH PCG-RAM $500 + C@ S" kana returns to PCG" CHECK
 THEN ;
: TEST-EXPANSION ( -- )
 EXP-PC8012 EXPANSION!
 4 0 DO 1 I LSHIFT DUP 4 LSHIFT OR $E2 PORT!
  I 40 + $1234 WRITE $1234 READ I 40 + S" bank read/write in every mode" CHECK LOOP
 $F0 $E2 PORT! $5A $1234 WRITE
 4 0 DO I EXP-BANK $1234 + C@ $5A S" broadcast reaches each bank" CHECK LOOP
 3 $31 PORT! $88 $1234 WRITE
 RAM $1234 + C@ $88 S" RAM mode overrides expansion" CHECK
 1 EXP-BANK $1234 + C@ $5A S" RAM mode preserves external bank" CHECK
 RESET-DEVICES $11 $E2 PORT! $1234 READ $88 S" reset retains internal bank" CHECK
 $22 $E2 PORT! $1234 READ $5A S" reset retains external bank" CHECK
 EXP-NONE EXPANSION!
 EXP-PC8011 EXP-MODEL ! ['] RESET-DEVICES CATCH -4603 S" incompatible 8011 rejected" CHECK
 EXP-NONE EXP-MODEL ! RESET-DEVICES ;
: TEST-HOST-KEYS ( -- )
 SCANS 256 ERASE 1 SCANS 4 + C! 1 SCANS 225 + C! 1 SCANS 224 + C! 1 SCANS 226 + C!
 HOST-POLL 2 PORT@ $FD S" host A matrix" CHECK
 8 PORT@ $2F S" host Shift Ctrl Alt matrix" CHECK
 FALSE FOCUS ! HOST-POLL 2 PORT@ 255 S" focus loss releases letter" CHECK
 8 PORT@ 255 S" focus loss releases modifiers" CHECK
 TRUE FOCUS ! SCANS 256 ERASE HOST-POLL
 1 SCANS 80 + C! HOST-POLL 8 PORT@ $BB S" left emits Shift Right" CHECK
 SCANS 256 ERASE 1 SCANS 136 + C! HOST-POLL
 8 PORT@ $DF S" host kana toggles on" CHECK
 HOST-POLL 8 PORT@ $DF S" held kana does not repeat" CHECK
 SCANS 256 ERASE HOST-POLL 1 SCANS 136 + C! HOST-POLL
 8 PORT@ 255 S" host kana toggles off" CHECK
 SCANS 256 ERASE HOST-POLL
 K-F7 KEY SOUND-VOICES @ 1 S" F7 selects one PIT voice" CHECK
 K-F7 KEY SOUND-VOICES @ 3 S" F7 restores three PIT voices" CHECK ;
: TEST-MENU-RESET ( -- )
 FIXTURE $2B0 ERASE $2B0 FIXTURE $1C + LE32!
 FIXTURE $2B0 S" .work/mk2-sr-peripherals.d88" WRITE-BLOB
 S" .work/mk2-sr-peripherals.d88" 0 D88-MOUNT
 $5A 0 IMAGE@ C! TRUE DRIVE-DIRTY !
 K-F11 KEY MENU-STATE @ 1 S" F11 opens menu" CHECK
 [CHAR] E KEY MENU-STATE @ 4 S" dirty eject prompts" CHECK
 [CHAR] C KEY DRIVE-DIRTY @ TRUE S" cancel eject retains dirty" CHECK
 27 KEY
 K-F6 KEY K-F7 KEY
 K-F10 KEY 0 IMAGE@ C@ $5A S" F10 preserves disk image" CHECK
 DRIVE-DIRTY @ TRUE S" F10 preserves disk dirty state" CHECK
 PCG-ENABLED @ FALSE S" F10 retains host PCG switch" CHECK
 SOUND-VOICES @ 1 S" F10 retains host PIT voice selection" CHECK
 PCG-RAM C@ FONT-ROM C@ S" F10 refreshes PCG from font" CHECK
 K-F12 KEY HOST-QUIT @ FALSE S" dirty disk prevents immediate exit" CHECK
 MENU-STATE @ 4 S" F12 prompts for dirty disk" CHECK
 [CHAR] C KEY HOST-QUIT @ FALSE S" cancelled exit keeps running" CHECK
 DRIVE-DIRTY @ TRUE S" cancelled exit retains changes" CHECK
 K-F12 KEY [CHAR] D KEY HOST-QUIT @ TRUE S" discard permits exit" CHECK
 0 D88-EJECT 0 HOST-QUIT ! 0 MENU-STATE ! FALSE MENU-RELEASE ! ;
: RUN-CONFIG { model mode -- }
 model mode SETUP TEST-PCG TEST-EXPANSION TEST-HOST-KEYS TEST-MENU-RESET
 ." peripheral model=" model . ." mode=" mode . CR ;
: TEST-ALL ( -- )
 MODEL-MK2 MODE-N RUN-CONFIG MODEL-MK2 MODE-N80 RUN-CONFIG
 MODEL-SR MODE-N RUN-CONFIG MODEL-SR MODE-N80 RUN-CONFIG MODEL-SR MODE-SR RUN-CONFIG
 MODEL-AUDIO-CLOSE MODEL-PC8001 MODE-N MODEL! RESET-DEVICES
 DEPTH 0 S" stack balanced" CHECK
 CHECKS @ . ." mkII/SR peripheral checks, " FAILURES @ . ." failures" CR
 FAILURES @ IF -4699 THROW THEN ;
TEST-ALL BYE
