\ Keys: the demonstration, starting, flying to the edges, shooting, a bomb, Esc.
INCLUDE examples/sigma-storm-sr/tests/lib.fs
STORM-RUN 900 FR STATUS S" DEMO" V@ 1 = S-SHOTS S-MAXSHOT 4 ALIVE 0> AND S" the demonstration runs by itself" OK?
S" .work/p-demo.png" SNAP
9 6 KEY-DOWN 12 FR KEYS-UP 100 FR S" DEMO" V@ 1 = S" a key ends it with the title" OK?
GO S" DEMO" V@ 0= S" the space bar starts a game" OK?
2 1 KEY-DOWN 150 FR KEYS-UP S-PXH MEMORY@ 55 = S" A flies to the left edge" OK?
0 6 KEY-DOWN 200 FR KEYS-UP S-PXH MEMORY@ 193 = S" keypad 6 flies to the right edge" OK?
: BOMBED? { port bit -- f } 3 S" BOMBS" V! 0 S-DEAD BYTE! 20 FR port bit KEY-DOWN 12 FR KEYS-UP 12 FR S" BOMBS" V@ 2 = ;
\ Port 5 begins with X, Y, Z; port 2 with @, A, B.
5 0 BOMBED? S" X uses a bomb" OK? 2 2 BOMBED? S" B uses a bomb" OK? 5 1 BOMBED? 0= S" Y does not" OK?
0 4 KEY-DOWN 60 FR KEYS-UP 5 2 KEY-DOWN 200 FR KEYS-UP STATUS S" .work/p-play.png" SNAP
9 7 KEY-DOWN 30 FR KEYS-UP 120 FR $DFFF MEMORY@ 1 = S" Esc leads back to FORTH" OK?
FINISH
