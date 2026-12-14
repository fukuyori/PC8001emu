\ SPDX-License-Identifier: GPL-3.0-or-later
\ Shared, bounded binary file operations. Call from the repository root.
: LE16@ ( a -- u ) DUP C@ SWAP 1+ C@ 8 LSHIFT OR ;
: LE32@ ( a -- u ) DUP LE16@ SWAP 2 + LE16@ 16 LSHIFT OR ;
: LE16! ( u a -- ) 2DUP C! SWAP 8 RSHIFT SWAP 1+ C! ;
: LE32! ( u a -- ) 2DUP LE16! SWAP 16 RSHIFT SWAP 2 + LE16! ;
: OPEN-SIZE { f -- low high }
 f FILE-SIZE { low high error }
 error IF f CLOSE-FILE DROP error THROW THEN low high ;
: READ-EXACT { a n dest size -- }
 a n R/O BIN OPEN-FILE THROW { f }
 f OPEN-SIZE { actual high }
 high actual size <> OR IF f CLOSE-FILE DROP -4601 THROW THEN
 dest size f READ-FILE { got error }
 f CLOSE-FILE { closing }
 error THROW closing THROW got size <> IF -4601 THROW THEN ;
: READ-BLOB { a n maximum -- data size }
 a n R/O BIN OPEN-FILE THROW { f }
 f OPEN-SIZE { size high }
 high size maximum U> OR IF f CLOSE-FILE DROP -4602 THROW THEN
 size 1 MAX ALLOCATE DUP IF NIP f CLOSE-FILE DROP THROW THEN DROP { data }
 data size f READ-FILE { got error }
 f CLOSE-FILE { close-error }
 error close-error OR got size <> OR IF data FREE DROP -4602 THROW THEN data size ;
: WRITE-BLOB { data size a n -- }
 a n W/O BIN CREATE-FILE THROW { f }
 data size f WRITE-FILE f CLOSE-FILE SWAP THROW THROW ;
