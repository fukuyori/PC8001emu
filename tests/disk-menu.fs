\ SPDX-License-Identifier: GPL-3.0-or-later
\ Real filesystem saves and injected host events; no UI interaction required.
INCLUDE src/all.fs
INCLUDE src/host.fs
ALSO GRAPHICS ALSO Z80 ALSO PC8001 DEFINITIONS
VARIABLE CHECKS VARIABLE FAILURES
: CHECK { actual expected a n -- }
 1 CHECKS +! actual expected <> IF 1 FAILURES +! ." FAIL " a n TYPE
 ." : got " actual . ." expected " expected . CR THEN ;
CREATE MENU-FIXTURE $2B0 ALLOT
: FIXTURE ( -- )
 MENU-FIXTURE $2B0 ERASE $2B0 MENU-FIXTURE $1C + LE32!
 MENU-FIXTURE $2B0 S" .work/menu-source.d88" WRITE-BLOB ;
: MOUNT-BOTH ( -- )
 FIXTURE S" .work/menu-source.d88" 0 D88-MOUNT
 S" .work/menu-source.d88" 1 D88-MOUNT
 0 MENU-DRIVE ! 0 HOST-QUIT ! 0 HOST-LIMIT ! MENU-OPEN ;
: SET-PATH ( a n -- ) DUP MENU-PATH# ! MENU-PATH SWAP MOVE ;
: READ-BYTE { name len -- byte }
 name len $1000000 READ-BLOB { data size } data C@ data FREE THROW ;
: SAVE-TEST ( -- ) S" .work/menu-result.d88" 0 D88-SAVE ;
: FAIL-WRITE { data size name len -- }
 data 16 name len WRITE-BLOB -4691 THROW ;
: FAIL-RENAME ( a n b m -- error ) 2DROP 2DROP -4692 ;
: CHECK-TEMP-GONE ( -- )
 D88-TEMP-NAME D88-TEMP# @ FILE-STATUS NIP 0<> TRUE S" failed save removes temporary file" CHECK ;
: TEST-SAVE ( -- )
 MOUNT-BOTH $51 0 IMAGE@ C! TRUE DRIVE-DIRTY !
 S" previous data" S" .work/menu-result.d88" WRITE-BLOB
 ['] FAIL-WRITE IS D88-WRITE-FILE
 ['] SAVE-TEST CATCH -4691 S" partial write reports error" CHECK
 DRIVE-DIRTY @ TRUE S" partial write retains dirty flag" CHECK
 S" .work/menu-result.d88" READ-BYTE [CHAR] p S" partial write preserves target" CHECK
 CHECK-TEMP-GONE
 ['] WRITE-BLOB IS D88-WRITE-FILE ['] FAIL-RENAME IS D88-RENAME-FILE
 ['] SAVE-TEST CATCH -4692 S" rename failure reports error" CHECK
 DRIVE-DIRTY @ TRUE S" rename failure retains dirty flag" CHECK
 S" .work/menu-result.d88" READ-BYTE [CHAR] p S" rename failure preserves target" CHECK
 CHECK-TEMP-GONE
 ['] RENAME-FILE IS D88-RENAME-FILE SAVE-TEST
 DRIVE-DIRTY @ 0 S" successful save clears dirty flag" CHECK
 S" .work/menu-result.d88" READ-BYTE $51 S" successful save replaces target" CHECK
 S" .work/menu-source.d88" READ-BYTE 0 S" source stays unchanged" CHECK
 0 IMAGE@ C@ $51 S" memory survives save failures" CHECK
 S" .work/ディスク 保存.d88" 0 D88-SAVE
 S" .work/ディスク 保存.d88" 1 D88-MOUNT
 1 IMAGE@ C@ $51 S" Unicode and spaces survive save and reload" CHECK ;
: TEST-MENU ( -- )
 MOUNT-BOTH TRUE DRIVE-DIRTY !
 [CHAR] E MENU-KEY MENU-STATE @ 4 S" eject asks before discarding" CHECK
 [CHAR] C MENU-KEY 0 DRIVE-READY? TRUE S" cancel eject retains media" CHECK
 DRIVE-DIRTY @ TRUE S" cancel retains changes" CHECK
 MENU-OPEN [CHAR] M MENU-KEY [CHAR] D MENU-KEY
 MENU-STATE @ 3 S" discard choice proceeds to exchange path" CHECK
 S" .work/not-a-disk.d88" SET-PATH 13 MENU-KEY
 MENU-ERROR @ 0<> TRUE S" invalid exchange reports error" CHECK
 0 DRIVE-READY? TRUE S" failed exchange preserves old disk" CHECK
 DRIVE-DIRTY @ TRUE S" failed exchange preserves dirty changes" CHECK
 S" .work/menu-source.d88" SET-PATH 13 MENU-KEY
 MENU-STATE @ 1 S" valid exchange returns to menu" CHECK
 DRIVE-DIRTY @ 0 S" exchanged disk is clean" CHECK
 [CHAR] E MENU-KEY 0 DRIVE-READY? FALSE S" clean disk ejects" CHECK
 MENU-OPEN [CHAR] M MENU-KEY S" .work/menu-source.d88" SET-PATH 13 MENU-KEY
 0 DRIVE-READY? TRUE S" empty drive can mount" CHECK
 [CHAR] S MENU-KEY S" .work/menu-result.d88" SET-PATH 13 MENU-KEY
 MENU-STATE @ 5 S" existing destination requires confirmation" CHECK
 [CHAR] N MENU-KEY MENU-STATE @ 2 S" no returns to path editing" CHECK
 13 MENU-KEY [CHAR] C MENU-KEY
 S" .work/menu-result.d88" READ-BYTE $51 S" cancel overwrite preserves destination" CHECK
 [CHAR] S MENU-KEY S" .work/menu-result.d88" SET-PATH 13 MENU-KEY [CHAR] Y MENU-KEY
 S" .work/menu-result.d88" READ-BYTE 0 S" explicit overwrite replaces destination" CHECK
 TRUE DRIVE-DIRTY ! MENU-OPEN [CHAR] E MENU-KEY [CHAR] S MENU-KEY
 S" .work/missing-menu-dir/result.d88" SET-PATH 13 MENU-KEY
 MENU-STATE @ 2 S" failed save stays in editor" CHECK
 DRIVE-DIRTY @ TRUE S" failed save prevents eject" CHECK
 0 DRIVE-READY? TRUE S" failed save retains mounted disk" CHECK
 S" .work/menu-result.d88" SET-PATH 13 MENU-KEY [CHAR] Y MENU-KEY
 0 DRIVE-READY? FALSE S" successful prompted save completes eject" CHECK ;
: TEST-QUIT ( -- )
 MOUNT-BOTH TRUE DRIVE-DIRTY ! TRUE DRIVE-DIRTY CELL+ !
 MENU-REQUEST-QUIT MENU-DRIVE @ 0 S" quit first asks drive0" CHECK
 [CHAR] D MENU-KEY MENU-DRIVE @ 1 S" quit also asks drive1" CHECK
 HOST-QUIT @ FALSE S" quit waits for both drives" CHECK
 [CHAR] C MENU-KEY HOST-QUIT @ FALSE S" cancel quit resumes" CHECK
 DRIVE-DIRTY @ TRUE S" cancel after discard choice retains drive0 changes" CHECK
 DRIVE-DIRTY CELL+ @ TRUE S" cancel quit retains drive1 changes" CHECK
 1 HOST-LIMIT ! MENU-REQUEST-QUIT 27 MENU-KEY
 HOST-LIMIT @ 0 S" cancelled timed exit does not immediately reappear" CHECK
 MENU-REQUEST-QUIT [CHAR] D MENU-KEY [CHAR] D MENU-KEY
 HOST-QUIT @ TRUE S" both discards allow exit" CHECK
 MOUNT-BOTH TRUE DRIVE-DIRTY ! MENU-REQUEST-QUIT [CHAR] S MENU-KEY
 S" .work/menu-result.d88" SET-PATH 13 MENU-KEY [CHAR] Y MENU-KEY
 HOST-QUIT @ TRUE S" save during quit completes exit" CHECK
 DRIVE-DIRTY @ 0 S" quit save clears dirty flag" CHECK ;
VARIABLE TEST-KEY VARIABLE TEST-CLOSES VARIABLE SHOWN VARIABLE TEST-CLOCK
: NEXT-TEST-KEY ( -- key ) TEST-KEY @ -1 TEST-KEY ! ;
: TEST-NOW ( -- us ) TEST-CLOCK @ ; : TEST-WAIT ( ms -- ) 1000 * TEST-CLOCK +! ;
: TEST-SHOW ( -- ) 1 SHOWN +! ; : TEST-FOCUS ( -- flag ) TRUE ;
: TEST-CLOSE-COUNT ( -- n ) TEST-CLOSES @ ;
: TEST-FULL-QUEUE ( -- frames ) HOST-PCM-GOAL ;
: TEST-HOST-MENU ( -- )
 ['] NEXT-TEST-KEY IS HOST-KEY ['] TEST-CLOSE-COUNT IS HOST-CLOSE-COUNT
 ['] TEST-NOW IS HOST-NOW ['] TEST-WAIT IS HOST-WAIT ['] TEST-SHOW IS MENU-SHOW
 ['] TEST-FOCUS IS HOST-FOCUS? ['] NO-SCAN IS HOST-SCAN?
 MOUNT-BOTH 0 MENU-STATE ! 0 HOST-CLOSES ! 0 TEST-CLOSES ! 0 HOST-FRAMES !
 K-F11 TEST-KEY ! HOST-TICK MENU-STATE @ 1 S" F11 opens menu" CHECK
 HOST-FRAMES @ 0 S" menu stops guest frames" CHECK SHOWN @ 1 S" menu is drawn" CHECK
 8 1 KEY-DOWN HOST-POLL 8 PORT@ 255 S" menu releases guest keys" CHECK
 TRUE DRIVE-DIRTY ! 0 MENU-STATE ! 1 TEST-CLOSES ! HOST-POLL
 MENU-STATE @ 4 S" window close asks about unsaved media" CHECK
 HOST-QUIT @ FALSE S" window close waits for answer" CHECK
 [CHAR] C TEST-KEY ! HOST-POLL MENU-STATE @ 0 S" close can be cancelled" CHECK
 HOST-POLL MENU-STATE @ 0 S" consumed close event does not repeat" CHECK
 K-F12 TEST-KEY ! HOST-POLL MENU-STATE @ 4 S" F12 also asks" CHECK
 [CHAR] D TEST-KEY ! HOST-POLL HOST-QUIT @ TRUE S" confirmed F12 exits" CHECK
 MOUNT-BOTH RESET-DEVICES TRUE DRIVE-DIRTY ! 0 MENU-STATE !
 0 HOST-FRAMES ! 1 HOST-LIMIT ! FALSE HOST-PAUSED ! 0 HOST-PCM ! HOST-REBASE
 ['] TEST-SHOW IS HOST-SHOW -1 TEST-KEY ! HOST-TICK
 MENU-STATE @ 4 S" frame limit also protects unsaved media" CHECK
 HOST-QUIT @ FALSE S" frame limit waits for answer" CHECK
 [CHAR] C TEST-KEY ! HOST-POLL HOST-LIMIT @ 0 S" cancelling frame limit resumes unlimited" CHECK
 MOUNT-BOTH TRUE DRIVE-DIRTY ! MENU-REQUEST-QUIT [CHAR] C TEST-KEY !
 1 HOST-PCM ! ['] TEST-SHOW IS HOST-SHOW
 \ Queue already full: re-prime must not perform any PCM write.
 ['] TEST-FULL-QUEUE IS HOST-PCM-QUEUED
 ['] HOST-POLL CATCH 0 S" menu resume re-primes existing audio" CHECK 0 HOST-PCM ! ;
: TEST-EDITOR ( -- )
 MENU-OPEN 2 MENU-PATH-START
 S" .work/" { a n } n 0 DO a I + C@ MENU-KEY LOOP
 $E3 MENU-KEY $83 MENU-KEY $AC MENU-KEY
 MENU-PATH# @ 9 S" Japanese filename bytes retained" CHECK
 8 MENU-KEY MENU-PATH# @ 6 S" backspace removes one UTF8 character" CHECK
 K-LEFT MENU-KEY MENU-PATH# @ 6 S" navigation key is not a filename character" CHECK
 MENU-PATH 4094 [CHAR] a FILL 4094 MENU-PATH# !
 $E3 MENU-KEY $83 MENU-KEY $AC MENU-KEY
 MENU-PATH# @ 4095 S" path input is bounded" CHECK
 13 MENU-KEY MENU-ERROR @ -4623 S" incomplete UTF8 cannot be submitted" CHECK
 27 MENU-KEY MENU-STATE @ 1 S" escape cancels path editor" CHECK ;
: TEST-DRAW ( -- )
 ['] TEST-SHOW IS MENU-PRESENT
 SCREEN DRAW-TO 640 400 GFX-INIT MENU-OPEN MENU-DRAW
 5 MENU-STATE ! S" .work/menu-result.d88" SET-PATH MENU-DRAW
 -4691 MENU-ERROR ! MENU-DRAW
 S" .work/disk-menu.png" SAVE-PNG
 MENU-PATH 4095 [CHAR] a FILL 4095 MENU-PATH# ! MENU-DRAW ;
TEST-SAVE TEST-MENU TEST-QUIT TEST-HOST-MENU TEST-EDITOR TEST-DRAW
0 D88-EJECT 1 D88-EJECT
DEPTH 0 S" balanced data stack" CHECK
CHECKS @ . ." disk menu checks, " FAILURES @ . ." failures" CR
FAILURES @ [IF] -4699 THROW [THEN] BYE
