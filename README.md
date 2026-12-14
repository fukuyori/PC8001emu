# PC8001emu

Forth Sigma で初代 PC-8001 を再現するエミュレーターです。現在開発中です。
実装対象は本体、PC-80S31、PCG-8100、本体ブザー、単音・3音サウンド、
テープ・ディスクの読み書きです。完成済みの機能と未検証の機能は分けて記録します。

## 現時点での確認

- Sigma 0.15.2 の Windows 実行ファイルで実行。
- 既存 Z80 コアの割り込み・HALT・待ち時間試験: 61項目成功。
- N-BASIC v1.10 を ROM として実行し、VRAM に起動表示と `Ok` が現れることを確認。
- ウィンドウ、入力、各周辺機器の統合は作業中です。

作業キューは tque #1868「PC-8001」です。

## ROM

リポジトリのルートから実行します。
`roms/system/n80v110.rom`（24,576バイト）と
`roms/system/font.rom`（2,048バイト）を利用者が用意してください。
`roms` は Git 対象外です。ディスク装置の ROM は別途必要です。

## コアの検証

PowerShell で実行します。Sigma のパスは環境に合わせて変更してください。

```powershell
& 'D:\home\source\zig\forthz\dist\release\bin\sigma.exe' tests/cpu.fs
& 'D:\home\source\zig\forthz\dist\release\bin\sigma.exe' tests/core.fs
```

## ライセンス

GPL-3.0-or-later。再利用した Z80 コアは MIT ライセンスです。
詳細は [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) を参照してください。
