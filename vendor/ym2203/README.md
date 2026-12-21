# Reusable YM2203 components

Imported without modification from `fukuyori/FM7emu`, revision
`e104ca867fa3ae4a60b660d937f16517084a16cf`, `src/audio/*.fs` (16 files).
The source checkout was read-only during import; the audio and license files
had no local changes. No FM-7 machine, `fm-card.fs`, ROM, or game data is included.

The components were adapted in FM7emu from `fukuyori/PC8801emu` and from ymfm
revision `7c14828549bcfc0fde5347aa32518eb25386d68b`.
Per-file copyright and license notices are retained verbatim.
The project API is MIT, copyright 2026 fukuyori; derived ymfm components are
BSD-3-Clause, copyright 2021 Aaron Giles.
See [MIT license](LICENSE-MIT.txt) and [BSD license](LICENSE-BSD-3-Clause.txt).
The original `licenses/ymfm-BSD-3-Clause.txt` reference in source headers refers
to the same text retained here as `LICENSE-BSD-3-Clause.txt`.

## Dependencies and entry point

`opn.fs` is the entry point. Its relative includes and their conditional includes
close over the 16 Forth source files in this directory, including `time.fs`.
It requires Sigma's `REQUIRE-EXTENSION`; it does not require an external DLL,
audio device, or emulator machine module. `PC88-*` vocabulary names identify
shared components and do not introduce a PC-8801 machine dependency.
Source files retain their original names and bytes so relative includes resolve
against the current included file directory.

From the PC8001emu repository root, the minimal source is:

```forth
INCLUDE vendor/ym2203/opn.fs
BYE
```

On 2026-12-21 this include-only smoke completed with exit code 0 on the
repository's Sigma 0.15.3 and installed Sigma 0.15.6. This verifies the dependency
closure and compiler compatibility; audio synthesis and timer behavior are
validated by the integration tasks before SR use.

## Source SHA-256

The source and destination SHA-256 matched for all 16 files at import.
These hashes include the original line endings.

| File | SHA-256 |
|---|---|
| fm-channel.fs | cb722284350981a9e1ed29c82baef64a55f9479cd37ecd40e0dca790de7ada53 |
| fm-chip.fs | 7512a7c76700db73bd03fd0e9df789f85d357e369661f77af47cd9e4bd9ab7ca |
| fm-envelope.fs | d447e95afb46719c1e87207f8e04bff31feb12c9a4fb1a243184b58c939801d7 |
| fm-operator.fs | 4541cbf1afc5d25ecb74357b86d69e5edeea43666990fc4fc321670137d37408 |
| fm-phase.fs | dfa0748e0f155692471272a84853cf4c7beb69b899cad8aeba18dae5d655a7e4 |
| fm-state.fs | 6af89fff5b2706da86b9617192ce5033c50adb0065e35217d30d64f1f0f42c38 |
| fm-tables.fs | edce50592f722f702692f373c41dd6a6c8e09bd298afb408f668dda1ac91295b |
| opn-io.fs | 7685eba7653b195334385f2d7265ab4be54a1bdf4a074f89b038543f97e50460 |
| opn-phase.fs | 1414a383167d0ab5fb79bcd4f28de720dbd8fbf9a4232d7b3b36ea98f3a527b2 |
| opn-timer.fs | d163cc52214b464becc0352cb10e097cd69fd3876f92246c0e4000a7833f2520 |
| opn.fs | 47195af5d81faead04398598e07bc3f4f63fdef8c972561bea40a36654b63e41 |
| ssg-envelope.fs | ca9124347bf2bf2890e19645b8ca2b36e303e3978320cff8e2af24932638e509 |
| ssg-noise.fs | fb299216513c179f4ed76b5adcaa37bf2ff6a48ae5a0a685618ae5eda2fc1134 |
| ssg-tone.fs | 455b38816d65dc8ae304b53aa27e18f3a45ac1f670faea7860a17b9ab21e2acb |
| time.fs | 89800ac8df5ba4e0e9067429b12e0ac463481a181aeab2b7f77b14a0c1a93c73 |
| timer-time.fs | 1aed98724d213f29b398c2b93725dfb45cfdc3500a7c9e0b697f8c55362ab0c8 |
