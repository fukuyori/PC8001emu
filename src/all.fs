\ SPDX-License-Identifier: GPL-3.0-or-later
\ Library entry point. Does not open a window or audio device.
INCLUDE src/machine.fs
INCLUDE src/model.fs
INCLUDE src/expansion.fs
INCLUDE src/wait.fs
INCLUDE src/rtc.fs
INCLUDE src/dma.fs
INCLUDE src/video.fs
INCLUDE src/keyboard.fs
INCLUDE src/sound.fs
INCLUDE src/tape.fs
INCLUDE src/wav.fs
INCLUDE src/disk.fs
INCLUDE src/mk2.fs
INCLUDE src/mk2-video.fs
INCLUDE src/sr.fs
INCLUDE src/sr-video.fs
INCLUDE src/sr-irq.fs
ALSO Z80 ALSO PC8001 DEFINITIONS
: RESET-PERIPHERALS ( -- ) WAIT-RESET RTC-CPU-RESET EXPANSION-RESET DMA-RESET SOUND-RESET TAPE-RESET DISK-RESET ;
' RESET-PERIPHERALS IS PERIPHERAL-RESET
: POWER-PERIPHERALS ( -- ) EXPANSION-POWER RTC-RESET ;
' RTC-SYNC IS BEFORE-RESET ' POWER-PERIPHERALS IS BEFORE-POWER
: RESET-DEVICES ( -- ) RESET-MACHINE ;
: POWER-DEVICES ( -- ) POWER ;
PREVIOUS PREVIOUS DEFINITIONS
