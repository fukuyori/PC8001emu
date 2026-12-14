\ SPDX-License-Identifier: GPL-3.0-or-later
\ mkdir .work before running; emits a rendered ROM screen, does not open a window.
INCLUDE src/machine.fs
INCLUDE src/video.fs
REQUIRE-GRAPHICS
ALSO GRAPHICS ALSO Z80 ALSO PC8001 DEFINITIONS
POWER
: BOOT 120 0 DO FRAME LOOP ; BOOT RENDER
640 200 GFX-INIT PIXELS 640 200 PALETTE 0 0 -1 GFX-INDEXED
S" .work/boot.png" SAVE-PNG
BYE
