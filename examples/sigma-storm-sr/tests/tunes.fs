\ The tunes of the title and the stage, note by note.
INCLUDE examples/sigma-storm-sr/tests/chip.fs
STORM-RUN LISTENING
\ The title gives way to the demonstration after ten seconds, before its tune is over.
S-TUNE1 64 S" the title has its tune" PLAYS
GO S-MUPOS RAM + C@ 8 < S" the stage begins its own" OK?
EMPTY-STAGE S-TUNE0 128 S" the stage has its tune" PLAYS
FINISH
