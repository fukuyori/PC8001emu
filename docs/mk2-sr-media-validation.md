# mkII / SRの媒体・周辺機器検証（#3374）

2026-12-22、Windows / PATH上のSigma 0.15.7を使用。
mkIIのN/N80、SRのN/N80/N80SRの5構成を対象とする。
音源は通常のnative接続を読み込み、SR起動ガードを試験用に解除しない。
媒体への書込み先は`.work`に限定し、ROMや利用者媒体をGitへ追加しない。
使用したSigma実行体のSHA-256は
`D8891AC47ABE53FE2F3F652978DB5483A15273ED1FF54F14A4C8843C291B7AD4`。

## 再現手順と必要ファイル

```powershell
.\scripts\test.ps1 -Window -NativeOpn -Media
```

上記は統合した再現手順。今回は追加した4試験を個別に実行し、関連する既存試験を回帰した。
エミュレーター本体のコードは変更していない。

`-NativeOpn`は合成データによる周辺機器検査も実行する。
`-Media`を加えると、実ROMでCMT/T88の保存・読込、WAV読込とDisk BASICの保存・読込を実行する。
`-Media`単独は前提不足として拒否する。詳しい引数は`Get-Help .\scripts\test.ps1 -Full`で確認できる。

本体ROMは[配置仕様](mk2-sr-spec.md)に従う。追加で次を手元に用意する。

| 用途 | 配置先（リポジトリからの相対パス） |
|---|---|
| ディスク装置ROM | `roms/system/disk.rom`、`roms/system/mk2fr_disk.rom` |
| N-BASICシステム媒体 | `roms/games/BASIC/PC-8001/N-BASIC System Disk PC-8034-2W.d88` |
| N80-BASICシステム媒体 | `roms/games/BASIC/PC-8001mkII/N80-BASIC System Disk.d88` |
| N80SR-BASICシステム媒体 | `roms/games/BASIC/PC-8001mkIISR/N80SR-BASIC System Disk PC-8037SR.d88` |

## 周辺機器

`tests/mk2-sr-peripherals.fs`は5構成を反復し、220項目・失敗0。
合成FONT・RAM・D88と注入キーを使い、実ROMと音声装置を必要としない。

- PCGのポート書込み・ROMコピー・F6切替、SRのかな切替と周囲の字形保持。
- PC-8012の全4バンク、複数バンク書込み、RAM優先、温リセット後の保持。PC-8011の拒否。
- Shift/Ctrl/Alt、方向キー、KANAの押下継続、フォーカス喪失時の解放。
- F7/F10/F11/F12、変更したD88のリセット後保持、取り出し・終了の取消と破棄。

F10はPCG字形をFONTから再作成し、ホストのPCG有効/無効・PIT音数選択とD88の変更状態を保持した。
注入したホスト入力の検査であり、実際のOSキー操作を今回新たに行った結果ではない。

## 実ROMのテープ・ディスク

自作BASIC `10 PRINT 12345*2`を使う。保存後にプログラムを消し、読み戻したLISTとRUN結果24690を照合する。
各照合の前に画面を消し、以前の入力・結果表示を成功と取り違えない。
画面消去は`PRINT CHR$(12)`を使う。NEC SR BASIC資料の画面制御コードと、5構成でのマーカー消去を照合した。
最初に使った`CLS`はN/N80の4構成で構文エラーとなり、N80SRだけで動作した。
そのため、テープ・WAV・ディスクの検査を正式な消去方法へ直し、前の表示が消えることも検査へ加えた。
CMTの記録から生成するWAVも自作データだけを含む。
ディスクは原版から作業用コピーを作り、ゲスト書込みをメモリに保持して別名へ保存する。

`tests/mk2-sr-tape.fs`は5構成×CMT/T88で101項目成功。
保存時と読込時に音源PCMを消費し、標本破棄0も検査する。
ログは`.work/mk2-sr-tape-clear-final.log`。
`tests/mk2-sr-wav.fs`は同じ5構成で66項目成功。復調のフレーミングエラー0、
CLOAD/LIST/RUNと標本破棄0を確認した。ログは`.work/mk2-sr-wav-clear-final.log`。

Disk BASICは5構成に対応する3種類のシステム媒体と2種類の装置ROMを組み合わせる。
SAVE前に基準画像を保存して変更フラグを消し、SAVEによる新たな変更と直後のエラー有無を検査する。
別名保存した画像から再起動し、LOAD/LIST/RUNまで確認する。

`tests/mk2-sr-disk.fs`は全10組で217項目・失敗0、終了コード0。
`.work/mk2-sr-disk-final.log`の完了10組、各起動時の実機種/モード、固有出力0〜9を照合した。
構成番号を保持する試験側のローカル名の衝突も修正し、正しい条件選択を検査してから再実行した結果である。

| 本体 / 初期モード | CMT・T88保存/読込 | WAV読込 | Disk BASIC（2装置ROM） |
|---|---|---|---|
| mkII / N | 成功 | 成功 | 成功 |
| mkII / N80 | 成功 | 成功 | 成功 |
| SR / N | 成功 | 成功 | 成功 |
| SR / N80 | 成功 | 成功 | 成功 |
| SR / N80SR | 成功 | 成功 | 成功 |

今回のN80SRシステム媒体では`MOUNT 1`が構文エラーになるため使用せず、
Disk versionのローダーからファイル数を指定し、SAVE/LOADで確認した。他の4構成は`MOUNT 1`を使用。
原版D88の3枚は、試験前後のSHA-256が一致した。生成物と切分けログは`.work`に保持する。

共通部分の回帰として`disk` 1346、`disk-menu` 63、`keyboard` 11、`host` 25、
`mk2-expansion` 33、`sr-board` 72、`sr-video` 100項目も成功した。
同じ`CLS`を使っていた既存`disk-basic`も消去方法を補強し、初代の2装置ROMで39項目成功。
試験スクリプトのPowerShell構文、`-Media`のヘルプ表示、前提オプション不足の拒否、文書内のローカルリンクを検査した。

## ソフト互換性の対象選定

2026-12-22、レモンが#3510で推奨した2本の検証を了承した。
mkIIのMario Bros. Special（T88）とSRのMappy（D88）の機能試験と実窓検査の現在地は、
[選定ソフト検証](selected-games-validation.md)に記録した。
両作品の実キーによる開始・左右移動、Marioのジャンプ、動作・音について、
レモンから「問題無し」との回答を受領した。実PCMのunderrun/標本破棄は両方0。
元媒体3件の最終SHA-256も一致し、#3522/#3374の検証範囲を完了した。
基礎媒体試験の成功をゲームの動作保証とはしない。
