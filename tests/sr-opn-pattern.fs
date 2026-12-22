\ SPDX-License-Identifier: MIT
\ Self-authored FM3 + SSG tone/noise/envelope sequence; no copyrighted music.
\ Load into a vocabulary exposing OPN4-NOW, ADDRESS!, DATA!.
: REG! { value reg -- } reg OPN4-NOW @ OPN4-ADDRESS! value OPN4-NOW @ OPN4-DATA! ;
: PATCH ( -- )
 3 0 DO
  7 $B0 I + REG! $22 $A4 I + REG! $69 I 20 * + $A0 I + REG!
  4 0 DO
   1 $30 I 4 * + J + REG! 32 $40 I 4 * + J + REG!
   31 $50 I 4 * + J + REG! 0 $60 I 4 * + J + REG!
   0 $70 I 4 * + J + REG! 15 $80 I 4 * + J + REG!
  LOOP $F0 I OR $28 REG!
 LOOP
 100 0 REG! 0 1 REG! 130 2 REG! 0 3 REG! 170 4 REG! 0 5 REG!
 7 6 REG! 0 7 REG! 16 8 REG! 14 9 REG! 13 10 REG!
 10 11 REG! 0 12 REG! 10 13 REG! ;
