\ SPDX-License-Identifier: GPL-3.0-or-later
\ Real Tk widgets and event bridge, isolated profile store.
TRUE CONSTANT NO-APP-START
INCLUDE pc8001.fs
ALSO GRAPHICS ALSO EXTENSION ALSO Z80 ALSO PC8001 DEFINITIONS DECIMAL
VARIABLE CHECKS
VARIABLE TEST-ID
: TEST-DIRECTORY ( -- )
 0 MEDIA-SIZE ! S" namespace eval ::pcpad {}; set ::pcpad::directory .work/pad-ui-" MEDIA-ADD
 TEST-ID @ PAD-NUMBER MEDIA-CMD MEDIA-SIZE @ TCL ;
: EXPECT ( flag -- ) 1 CHECKS +! 0= IF ." Failed check " CHECKS @ . -4699 THROW THEN ;
: NEXT-EVENT ( -- )
 100 0 DO TCL-EVENT IF MEDIA-EVENT UNLOOP EXIT THEN 5 MS LOOP -4699 THROW ;
: OPEN-EDITOR ( -- )
 S" .media.footer.pad invoke; update" TCL NEXT-EVENT
 PAD-EDITING @ EXPECT S" winfo viewable .pad" TCL-EVAL S" 1" COMPARE 0= EXPECT ;
: SAVE-PAD ( -- )
 S" .pad.actions.save invoke" TCL NEXT-EVENT PAD-EDITING @ 0= EXPECT ;
: PAD-TEST ( -- )
 S" source -encoding utf-8 tests/pad-profiles.tcl" TCL-EVAL TYPE CR
 UTIME DROP TEST-ID ! TEST-DIRECTORY
 S" if {[file exists $::pcpad::directory]} {error {test directory exists}}" TCL
 MEDIA-INIT S" ::pcmedia::show; update" TCL
 OPEN-EDITOR
 S" .pad.edit.basic invoke; ::pcpad::sample 4 12 4 1 0 {}; update" TCL
 S" .pad.list selection" TCL-EVAL S" 2" COMPARE 0= EXPECT
 S" .pad.edit.key set Z; event generate .pad.edit.key <<ComboboxSelected>>" TCL
 SAVE-PAD
 PAD-ENABLED @ EXPECT PAD-MAP 2 + C@ 42 = EXPECT PAD-MAP 32 + C@ 8 = EXPECT
 OPEN-EDITOR
 S" .pad.edit.arrow invoke; update" TCL
 S" winfo viewable .pad.edit.arrow" TCL-EVAL S" 1" COMPARE 0= EXPECT
 S" .pad.list set 34 key" TCL-EVAL S" ↓" COMPARE 0= EXPECT
 S" .pad.list set 36 key" TCL-EVAL S" ←" COMPARE 0= EXPECT
 SAVE-PAD
 PAD-MAP 32 + C@ 65 = EXPECT PAD-MAP 33 + C@ 66 = EXPECT PAD-MAP 34 + C@ 81 = EXPECT PAD-MAP 35 + C@ 80 = EXPECT
 PAD-MAP 36 + C@ 80 = EXPECT PAD-MAP 37 + C@ 66 = EXPECT PAD-MAP 38 + C@ 65 = EXPECT PAD-MAP 39 + C@ 81 = EXPECT
 PAD-MAP C@ 78 = EXPECT PAD-MAP 2 + C@ 40 = EXPECT
 S" example" S" .work/pad-ui.cmt" WRITE-BLOB
 S" set ::pcmedia::selected .work/pad-ui.cmt" TCL S" m2" MEDIA-EVENT
 OPEN-EDITOR
 S" set ::pcpad::name {冒険 [1]}; .pad.edit.reset invoke" TCL
 S" ::pcpad::sample 1 12 4 1 0 {}; update; .pad.edit.key set RETURN; ::pcpad::assign" TCL
 SAVE-PAD PAD-MAP C@ 15 = EXPECT PAD-MAP 2 + C@ 255 = EXPECT
 OPEN-EDITOR
 S" .pad.edit.basic invoke; .pad.actions.cancel invoke" TCL NEXT-EVENT
 PAD-MAP C@ 15 = EXPECT
 OPEN-EDITOR
 S" set ::pcpad::name {別のゲーム}; .pad.edit.basic invoke" TCL SAVE-PAD
 PAD-MAP C@ 78 = EXPECT
 OPEN-EDITOR
 S" .pad.name set {冒険 [1]}; event generate .pad.name <<ComboboxSelected>>" TCL SAVE-PAD
 PAD-MAP C@ 15 = EXPECT
 S" e2" MEDIA-EVENT S" q0" MEDIA-EVENT PAD-MAP C@ 78 = EXPECT
 TCL-STOP
 S" .work/pad-ui.cmt" 2DUP APP-MOUNT-TAPE APP-TAPE APP-TAPE# APP-STORE
 TEST-DIRECTORY
 PAD-RESTORE PAD-MAP C@ 15 = EXPECT
 S" file delete -force $::pcpad::directory" TCL TAPE-EJECT ;
' PAD-TEST CATCH TCL-STOP THROW
DEPTH 0= EXPECT CHECKS @ . ." gamepad UI checks passed" CR BYE
