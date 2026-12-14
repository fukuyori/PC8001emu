\ SPDX-License-Identifier: GPL-3.0-or-later
\ Load definitions only. No ROM, media, window or audio device is opened here.
TRUE CONSTANT NO-APP-START
INCLUDE pc8001.fs
ALSO PC8001 ' APP-MAIN APP-ENTRY! PREVIOUS
