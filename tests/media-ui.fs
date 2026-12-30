\ SPDX-License-Identifier: GPL-3.0-or-later
\ Real Tk and Sigma event bridge, replacing only the interactive file/confirmation dialogs.
TRUE CONSTANT NO-APP-START
INCLUDE pc8001.fs
ALSO GRAPHICS ALSO EXTENSION ALSO Z80 ALSO PC8001 DEFINITIONS DECIMAL
VARIABLE MEDIA-CHECKS
: EXPECT { flag a n -- }
 flag 0= IF ." FAIL: " a n TYPE CR -4699 THROW THEN 1 MEDIA-CHECKS +! ;
: MEDIA-NEXT ( -- )
 100 0 DO TCL-EVENT IF MEDIA-EVENT UNLOOP EXIT THEN 5 MS LOOP
 ." No Tk event" CR -4699 THROW ;
: TK-TRUE ( a n -- flag ) TCL-EVAL S" 1" COMPARE 0= ;
CREATE SAMPLE-DISK $2B0 ALLOT
: MEDIA-FIXTURES ( -- )
 SAMPLE-DISK $2B0 ERASE $2B0 SAMPLE-DISK $1C + LE32!
 SAMPLE-DISK $2B0 S" .work/選択 [abc] $1.d88" WRITE-BLOB
 S" bad" S" .work/broken-media.d88" WRITE-BLOB
 S" bytes" S" .work/試験 1.cmt" WRITE-BLOB
 S" bad" S" .work/broken-media.t88" WRITE-BLOB ;
: MOCK-DIALOGS ( -- )
 S" proc tk_getOpenFile args {set ::openArgs $args; return $::openFile}" TCL
 S" proc tk_getSaveFile args {set ::saveArgs $args; return $::saveFile}" TCL
 S" proc tk_messageBox args {return $::answer}" TCL ;
: DISK-CASES ( -- )
 S" .media.m0.choose instate disabled" TK-TRUE S" disconnected drive" EXPECT
 TRUE DISK-ENABLED ! MEDIA-REFRESH
 S" set ::openFile {.work/選択 [abc] $1.d88}; .media.m0.choose invoke" TCL MEDIA-NEXT
 0 DRIVE-READY? 1 DRIVE-READY? 0= AND S" mount drive zero" EXPECT
 S" .media.m0.path get" TCL-EVAL S" .work/選択 [abc] $1.d88" COMPARE 0= S" literal UTF-8 path" EXPECT
 S" .media.m1.choose invoke" TCL MEDIA-NEXT
 1 DRIVE-READY? S" mount drive one" EXPECT
 S" set ::openFile {}; .media.m1.choose invoke" TCL
 S" expr {!$::pcmedia::busy}" TK-TRUE 1 DRIVE-READY? AND S" cancel selection" EXPECT
 TRUE DRIVE-DIRTY ! MEDIA-REFRESH
 S" set ::answer cancel; .media.m0.eject invoke" TCL
 DRIVE-DIRTY @ 0 DRIVE-READY? AND S" cancel eject" EXPECT
 S" set ::openFile .work/broken-media.d88; set ::answer no; .media.m0.choose invoke" TCL MEDIA-NEXT
 DRIVE-DIRTY @ 0 DRIVE-READY? AND S" invalid exchange keeps unsaved disk" EXPECT
 S" expr {$::pcmedia::message ne {}}" TK-TRUE S" show error" EXPECT
 S" set ::answer yes; set ::saveFile {}; .media.m0.eject invoke" TCL
 S" expr {!$::pcmedia::busy}" TK-TRUE DRIVE-DIRTY @ AND S" cancel save keeps changes" EXPECT
 S" set ::saveFile .work/broken-media.d88/invalid.d88; .media.m0.eject invoke" TCL MEDIA-NEXT
 DRIVE-DIRTY @ 0 DRIVE-READY? AND S" save failure cancels eject" EXPECT
 S" set ::saveFile {.work/media saved.d88}; .media.m0.eject invoke" TCL MEDIA-NEXT
 0 DRIVE-READY? DRIVE-DIRTY @ 0= AND S" save before eject" EXPECT
 MEDIA-NEXT 0 DRIVE-READY? 0= 1 DRIVE-READY? AND S" eject only intended drive" EXPECT
 S" .media.m1.extra invoke" TCL MEDIA-NEXT
 S" .media.m1.path get" TCL-EVAL S" .work/media saved.d88" COMPARE 0= S" saved path refreshed" EXPECT
 TRUE DRIVE-DIRTY CELL+ ! MEDIA-REFRESH
 S" set ::answer no; .media.m1.eject invoke" TCL MEDIA-NEXT
 1 DRIVE-READY? 0= S" confirmed discard" EXPECT ;
: TAPE-CASES ( -- )
 S" .media.m2.fast invoke" TCL MEDIA-NEXT HOST-TAPE-FAST @ 0= S" disable fast read" EXPECT
 S" .media.m2.fast invoke" TCL MEDIA-NEXT HOST-TAPE-FAST @ S" enable fast read" EXPECT
 S" set ::openFile {.work/試験 1.cmt}; .media.m2.choose invoke" TCL MEDIA-NEXT
 TAPE-LOADED @ S" tape inserted" EXPECT
 S" .media.m2.path get" TCL-EVAL S" .work/試験 1.cmt" COMPARE 0= S" tape path" EXPECT
 123 TAPE-POS ! TAPE-EVENTS @ { old }
 S" set ::openFile .work/broken-media.t88; .media.m2.choose invoke" TCL MEDIA-NEXT
 TAPE-EVENTS @ old = TAPE-POS @ 123 = AND S" invalid tape preserves transport" EXPECT
 S" set ::openFile {}; .media.m2.choose invoke" TCL
 S" expr {!$::pcmedia::busy}" TK-TRUE TAPE-POS @ 123 = AND S" tape cancel" EXPECT
 S" .media.m2.extra invoke" TCL MEDIA-NEXT TAPE-POS @ 0= S" rewind" EXPECT
 S" set ::openFile .work/tape-output.t88; .media.m2.choose invoke" TCL MEDIA-NEXT
 APP-TAPE APP-TAPE# @ S" .work/tape-output.t88" COMPARE 0= S" exchange CMT for T88" EXPECT
 S" set ::openFile .work/wav-8-11025.wav; .media.m2.choose invoke" TCL MEDIA-NEXT
 APP-TAPE APP-TAPE# @ S" .work/wav-8-11025.wav" COMPARE 0= S" exchange T88 for PCM WAV" EXPECT
 S" .media.m2.eject invoke" TCL MEDIA-NEXT TAPE-LOADED @ 0= S" tape ejected" EXPECT
 S" .work/media-record.cmt" TAPE-RECORD MEDIA-REFRESH
 S" .media.m2.choose instate disabled" TK-TRUE S" recording protected" EXPECT
 TAPE-CLOSE ;
: TEST-MEDIA ( -- )
 MEDIA-FIXTURES MEDIA-INIT MOCK-DIALOGS DISK-CASES TAPE-CASES
 S" .media.footer.close invoke" TCL MEDIA-NEXT MEDIA-DONE @ S" close" EXPECT ;
' TEST-MEDIA CATCH TCL-STOP THROW
DEPTH 0= S" stack balanced" EXPECT
MEDIA-CHECKS @ . ." media checks passed" CR BYE
