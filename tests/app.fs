\ SPDX-License-Identifier: GPL-3.0-or-later
TRUE CONSTANT NO-APP-START
INCLUDE pc8001.fs
ALSO Z80 ALSO PC8001 DEFINITIONS DECIMAL
VARIABLE CHECKS VARIABLE FAILURES
VARIABLE SAVED-SR-READY
: CHECK { actual expected a n -- }
 1 CHECKS +! actual expected <> IF
  1 FAILURES +! ." FAIL " a n TYPE ." : got " actual . ." expected " expected . CR
 THEN ;
CREATE TEST-ARGS 64 2* CELLS ALLOT VARIABLE TEST-ARG# VARIABLE TEST-ARG-POS
: ARG+ { a n -- }
 TEST-ARG# @ 2* CELLS TEST-ARGS + { slot } a slot ! n slot CELL+ ! 1 TEST-ARG# +! ;
: TEST-NEXT ( -- a n )
 TEST-ARG-POS @ TEST-ARG# @ >= IF 0 0 EXIT THEN
 TEST-ARGS TEST-ARG-POS @ 2* CELLS + DUP @ SWAP CELL+ @ 1 TEST-ARG-POS +! ;
' TEST-NEXT IS APP-NEXT
: FRESH-APP ( -- )
 APP-SOURCE-ROOT APP-SOURCE-ROOT# @ APP-ROOT APP-ROOT# APP-STORE
 APP-DEFAULTS 0 TEST-ARG# ! 0 TEST-ARG-POS ! ;
: EXPECT-BAD ( -- ) ['] APP-PARSE CATCH BAD-APP-OPTION S" reject invalid CLI option/value" CHECK ;
: TEST-DEFAULTS ( -- )
 FRESH-APP APP-PARSE
 APP-BASIC @ 110 S" default BASIC110" CHECK APP-VOICES @ 3 S" default three voices" CHECK
 APP-EXPANSION @ EXP-NONE S" default expansion none" CHECK APP-BAUD @ 600 S" default tape600" CHECK
 APP-FRAMES @ 0 S" default window unlimited" CHECK
 FRESH-APP S" --headless" ARG+ APP-PARSE APP-FRAMES @ 120 S" headless default bounded120" CHECK
 HOST-PCM @ 0 S" parser does not open audio" CHECK
 DRIVE-IMAGES @ 0 S" parser does not open disks" CHECK
 TAPE-LOADED @ 0 S" parser does not open tape" CHECK ;
: TEST-OPTIONS ( -- )
 FRESH-APP
 S" --basic" ARG+ S" 102" ARG+ S" --voices" ARG+ S" 1" ARG+
 S" --tape-baud" ARG+ S" 1200" ARG+ S" --expansion" ARG+ S" 8012" ARG+
 S" --headless" ARG+ S" --frames" ARG+ S" 7" ARG+ S" --no-audio" ARG+
 S" --rom-dir" ARG+ S" folder with spaces" ARG+ S" --tape" ARG+ S" sample.wav" ARG+
 S" --disk-rom" ARG+ S" device.rom" ARG+ S" --disk0" ARG+ S" disk0.d88" ARG+
 S" --disk1" ARG+ S" disk1.d88" ARG+ APP-PARSE
 APP-BASIC @ 102 S" basic selection" CHECK APP-VOICES @ 1 S" mono selection" CHECK
 APP-BAUD @ 1200 S" tape baud selection" CHECK APP-EXPANSION @ 2 S" expansion8012" CHECK
 APP-HEADLESS @ TRUE S" headless flag" CHECK APP-FRAMES @ 7 S" frame count" CHECK
 APP-NO-AUDIO @ TRUE S" no audio flag" CHECK
 APP-ROM-DIR APP-ROM-DIR# @ S" folder with spaces" COMPARE 0 S" path with spaces preserved" CHECK
 APP-TAPE APP-TAPE# @ S" sample.wav" COMPARE 0 S" tape path" CHECK
 APP-DISK-ROM APP-DISK-ROM# @ S" device.rom" COMPARE 0 S" device ROM path" CHECK
 APP-DISK0 APP-DISK0# @ S" disk0.d88" COMPARE 0 S" drive0 path" CHECK
 APP-DISK1 APP-DISK1# @ S" disk1.d88" COMPARE 0 S" drive1 path" CHECK
 FRESH-APP S" --expansion" ARG+ S" 8011" ARG+ S" --no-disk" ARG+ APP-PARSE
 APP-EXPANSION @ 1 S" expansion8011" CHECK APP-NO-DISK @ TRUE S" no disk flag" CHECK
 FRESH-APP S" --help" ARG+ S" --app-version" ARG+ APP-PARSE
 APP-HELP @ TRUE S" help flag" CHECK APP-VERSION-ONLY @ TRUE S" app-version flag" CHECK
 FRESH-APP S" --frames" ARG+ S" 10000000" ARG+ APP-PARSE
 APP-FRAMES @ 10000000 S" maximum frame count" CHECK ;
: TEST-RECORD-OPTION ( -- )
 FRESH-APP S" --record" ARG+ S" output with spaces.t88" ARG+ APP-PARSE
 APP-RECORD APP-RECORD# @ S" output with spaces.t88" COMPARE 0 S" recording path parsed" CHECK
 TAPE-REC-FILE @ 0 S" parser does not start recording" CHECK
 FRESH-APP APP-RECORD# @ 0 S" recording path resets between invocations" CHECK
 FRESH-APP S" --record" ARG+ EXPECT-BAD
 FRESH-APP S" --record" ARG+ S" " ARG+ EXPECT-BAD
 FRESH-APP S" --tape" ARG+ S" input.cmt" ARG+ S" --record" ARG+ S" output.t88" ARG+ EXPECT-BAD
 FRESH-APP S" --record" ARG+ S" output.t88" ARG+ S" --tape" ARG+ S" input.cmt" ARG+ EXPECT-BAD ;
: TEST-INVALID ( -- )
 FRESH-APP S" " ARG+ S" --help" ARG+ EXPECT-BAD
 APP-HELP @ FALSE S" empty argument rejects rather than consuming following help" CHECK
 FRESH-APP S" --unknown" ARG+ EXPECT-BAD
 FRESH-APP S" --frames" ARG+ EXPECT-BAD
 FRESH-APP S" --tape" ARG+ S" --headless" ARG+ EXPECT-BAD
 FRESH-APP S" --frames" ARG+ S" 0" ARG+ EXPECT-BAD
 FRESH-APP S" --frames" ARG+ S" -1" ARG+ EXPECT-BAD
 FRESH-APP S" --frames" ARG+ S" 1x" ARG+ EXPECT-BAD
 FRESH-APP S" --frames" ARG+ S" 10000001" ARG+ EXPECT-BAD
 FRESH-APP S" --basic" ARG+ S" 103" ARG+ EXPECT-BAD
 FRESH-APP S" --voices" ARG+ S" 2" ARG+ EXPECT-BAD
 FRESH-APP S" --tape-baud" ARG+ S" 300" ARG+ EXPECT-BAD
 FRESH-APP S" --expansion" ARG+ S" 8801" ARG+ EXPECT-BAD
 FRESH-APP S" --no-disk" ARG+ S" --disk0" ARG+ S" image.d88" ARG+ EXPECT-BAD
 FRESH-APP S" --no-disk" ARG+ S" --disk-rom" ARG+ S" device.rom" ARG+ EXPECT-BAD ;
CREATE TEST-PATH 8192 ALLOT VARIABLE TEST-PATH#
: TEST-PATH+ { a n -- } a TEST-PATH TEST-PATH# @ + n MOVE n TEST-PATH# +! ;
: TEST-PATHS ( -- )
 FRESH-APP
 S" a/b/pc8001.exe" APP-DIRNAME S" a/b/" COMPARE 0 S" executable directory split" CHECK
 S" pc8001.exe" APP-DIRNAME NIP 0 S" bare executable has no directory" CHECK
 0 TEST-PATH# ! S" missing-path;" TEST-PATH+ [CHAR] " TEST-PATH TEST-PATH# @ + C! 1 TEST-PATH# +!
 APP-SOURCE-ROOT APP-SOURCE-ROOT# @ TEST-PATH+
 [CHAR] " TEST-PATH TEST-PATH# @ + C! 1 TEST-PATH# +!
 S" VERSION" TEST-PATH TEST-PATH# @ [CHAR] ; APP-FIND-EXECUTABLE TRUE S" resolve bare name from quoted PATH entry" CHECK
 APP-ROOT APP-SOURCE-ROOT# @ APP-SOURCE-ROOT APP-SOURCE-ROOT# @ COMPARE 0 S" PATH lookup returns resource directory" CHECK
 0 TEST-PATH# ! TEST-PATH 5000 [CHAR] x FILL 5000 TEST-PATH# !
 S" ;" TEST-PATH+ APP-SOURCE-ROOT APP-SOURCE-ROOT# @ TEST-PATH+
 S" VERSION" TEST-PATH TEST-PATH# @ [CHAR] ; APP-FIND-EXECUTABLE TRUE S" skip overlong PATH entry and find next entry" CHECK
 FRESH-APP TEST-PATH 5000 [CHAR] z FILL TEST-PATH 5000 ARG+ EXPECT-BAD
 APP-BAD-ARG# @ 255 S" overlong argument diagnostic is bounded" CHECK
 APP-BAD-ARG C@ [CHAR] z S" overlong argument diagnostic identifies current argument" CHECK
 TEST-PATH 5000 APP-EXECUTABLE-ROOT
 APP-ROOT# @ 0 S" overlong executable name leaves root unresolved without THROW" CHECK
 FRESH-APP S" --rom-dir" ARG+ S" explicit" ARG+ APP-PARSE
 APP-ROM-DIR-EXPLICIT @ TRUE S" explicit ROM folder overrides executable lookup" CHECK ;
: TEST-MODELS ( -- )
 FRESH-APP APP-PARSE
 APP-MODEL @ MODEL-PC8001 S" default initial machine" CHECK
 APP-MODE @ MODE-N S" default N mode" CHECK
 FRESH-APP S" --model" ARG+ S" 8001mk2" ARG+ APP-PARSE
 APP-MODE @ MODE-N80 S" mkII default N80" CHECK
 FRESH-APP S" --model" ARG+ S" 8001mk2sr" ARG+ APP-PARSE
 APP-MODE @ MODE-SR S" SR default N80SR" CHECK
 FRESH-APP S" --mode" ARG+ S" n" ARG+ S" --model" ARG+ S" 8001mk2sr" ARG+ APP-PARSE
 APP-MODE @ MODE-N S" explicit mode before model" CHECK
 FRESH-APP S" --model" ARG+ S" 8001mk2" ARG+ S" --mode" ARG+ S" n" ARG+ APP-PARSE
 APP-MODE @ MODE-N S" mkII accepts N mode" CHECK
 FRESH-APP S" --model" ARG+ S" 8001mk2sr" ARG+ S" --mode" ARG+ S" n80" ARG+ APP-PARSE
 APP-MODE @ MODE-N80 S" SR accepts N80 mode" CHECK
 FRESH-APP S" --model" ARG+ S" 8001" ARG+ S" --mode" ARG+ S" n" ARG+ APP-PARSE
 APP-MODEL @ MODEL-PC8001 S" explicit initial model" CHECK
 FRESH-APP S" --mode" ARG+ S" n80" ARG+ EXPECT-BAD
 FRESH-APP S" --mode" ARG+ S" n80sr" ARG+ EXPECT-BAD
 FRESH-APP S" --model" ARG+ S" 8001mk2" ARG+ S" --mode" ARG+ S" n80sr" ARG+ EXPECT-BAD
 FRESH-APP S" --model" ARG+ S" 8001mk2" ARG+ S" --expansion" ARG+ S" 8011" ARG+ EXPECT-BAD
 FRESH-APP S" --model" ARG+ S" bad" ARG+ EXPECT-BAD
 FRESH-APP S" --mode" ARG+ S" bad" ARG+ EXPECT-BAD
 FRESH-APP S" --model" ARG+ EXPECT-BAD
 FRESH-APP S" --mode" ARG+ EXPECT-BAD
 FRESH-APP S" --basic" ARG+ S" 110" ARG+ S" --model" ARG+ S" 8001mk2" ARG+ EXPECT-BAD
 FRESH-APP S" --model" ARG+ S" 8001mk2sr" ARG+ S" --basic" ARG+ S" 101" ARG+ EXPECT-BAD
 FRESH-APP S" --model" ARG+ S" 8001mk2sr" ARG+ S" --help" ARG+ APP-PARSE
 APP-HELP @ TRUE S" SR help parses without boot" CHECK
 FRESH-APP S" --model" ARG+ S" 8001mk2" ARG+ S" --app-version" ARG+ APP-PARSE
 APP-VERSION-ONLY @ TRUE S" mkII app-version without boot" CHECK
 FRESH-APP S" --model" ARG+ S" 8001mk2sr" ARG+ APP-PARSE
 MODEL-PC8001 MODE-N MODEL!
 SR-AUDIO-READY @ SAVED-SR-READY ! FALSE SR-AUDIO-READY !
 S" preserved ROM directory" ROM-DIR!
 ['] APP-CONFIGURE CATCH -4660 S" unsupported configure rejected" CHECK
 MODEL-ID @ MODEL-PC8001 S" rejected configure preserves selected model" CHECK
 MODEL-MODE @ MODE-N S" rejected configure preserves selected mode" CHECK
 ROM-DIRECTORY ROM-DIRECTORY# @ S" preserved ROM directory" COMPARE 0 S" rejected configure preserves ROM directory" CHECK
 DRIVE-IMAGES @ 0 S" rejected configure leaves disk unopened" CHECK
 TAPE-LOADED @ 0 S" rejected configure leaves tape unloaded" CHECK
 HOST-PCM @ 0 S" rejected configure leaves PCM closed" CHECK
 TRUE DISK-CONNECTED !
 ['] APP-RUN CATCH -4660 S" unsupported run rejected before cleanup" CHECK
 MODEL-ID @ MODEL-PC8001 S" rejected run preserves selected model" CHECK
 MODEL-MODE @ MODE-N S" rejected run preserves selected mode" CHECK
 DISK-CONNECTED @ TRUE S" rejected run preserves disk connection" CHECK
 FALSE DISK-CONNECTED !
 SAVED-SR-READY @ SR-AUDIO-READY !
 SR-AUDIO-READY @ IF
  FRESH-APP S" --model" ARG+ S" 8001mk2sr" ARG+ APP-PARSE
  ['] APP-SELECT-MODEL CATCH 0 S" native-capable SR selection accepted" CHECK
  MODEL-ID @ MODEL-SR S" native-capable SR selected" CHECK
 THEN
 S" roms/system" ROM-DIR!
 MODEL-PC8001 MODE-N MODEL! ;
VARIABLE RESTORE-CALLS VARIABLE CLOSE-CALLS
: COUNT-RESTORE ( -- ) 1 RESTORE-CALLS +! ;
: COUNT-CLOSE ( -- ) 1 CLOSE-CALLS +! ;
: TEST-AUDIO-LIFECYCLE { | restore-xt close-xt -- }
 ACTION-OF MODEL-AUDIO-RESTORE TO restore-xt
 ['] COUNT-RESTORE IS MODEL-AUDIO-RESTORE 0 RESTORE-CALLS !
 FRESH-APP S" --app-version" ARG+ ['] APP-SOURCE-MAIN CATCH
 restore-xt IS MODEL-AUDIO-RESTORE
 0 S" source entry succeeds without opening audio" CHECK
 RESTORE-CALLS @ 1 S" source entry restores model audio exactly once" CHECK
 ACTION-OF MODEL-AUDIO-CLOSE TO close-xt
 ['] COUNT-CLOSE IS MODEL-AUDIO-CLOSE 0 CLOSE-CALLS !
 FRESH-APP TRUE APP-NO-DISK !
 S" .work/no-such-rom-directory" APP-ROM-DIR APP-ROM-DIR# APP-STORE
 ['] APP-RUN CATCH close-xt IS MODEL-AUDIO-CLOSE
 0<> TRUE S" failed startup reports error" CHECK
 CLOSE-CALLS @ 1 S" failed startup closes model audio exactly once" CHECK
 S" roms/system" ROM-DIR! ;
TEST-DEFAULTS TEST-OPTIONS TEST-INVALID TEST-PATHS TEST-RECORD-OPTION TEST-MODELS TEST-AUDIO-LIFECYCLE
DEPTH 0 S" application parser stack balanced" CHECK
: FINISH-APP ( -- ) CHECKS @ . ." app checks, " FAILURES @ . ." failures" CR FAILURES @ IF -4599 THROW THEN ;
FINISH-APP BYE
