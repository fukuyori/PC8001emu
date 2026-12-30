# 利用者媒体による検証（2026-12-14）

Windows x64 / Sigma 0.15.3で実行しました。ROM・WAV・CMT・D88は利用者が`roms`に配置したものです。
媒体のバイト列をソースや配布物へ追加していません。

## 初代Disk BASICの追検証（2026-12-22、#3512）

Sigma 0.15.7で`tests/disk-basic.fs`を再実行し、2種類の装置ROMで39項目・失敗0。
N-BASICで構文エラーになる`CLS`を、資料と実ROMで確認した`PRINT CHR$(12)`へ変更した。
マーカー表示が消えることと、大文字・小文字のエラー表示がないことを検査し、
古い入力や出力をLOAD/LIST/RUNの成功と取り違えないよう補強した。
ログは`.work/disk-basic-clear-final.log`。エミュレーター本体と元の媒体は変更していない。
以下は2026-12-14時点の検証記録。

## Disk BASICと実ディスク装置ROM

初代PC-8001用の`N-BASIC System Disk PC-8034-2W.d88`を使用し、
`disk.rom`と`mk2fr_disk.rom`の両方で27項目、失敗0でした。

- ディスクから`Two surface disk version`の初期画面が起動する。
- ファイル数に3を入力し、BASICのバナーと`Ok`を確認する。
- ゲストの`MOUNT 1`で媒体を使用可能にする。
- `10 PRINT 12345*2`を入力し、`SAVE "ROKUTEST"`でメモリ上のD88へ書き込む。
- `D88-SAVE`で`.work/disk-basic-0.d88`と`.work/disk-basic-1.d88`へ書き出す。
- 書き出した媒体から再起動し、`LOAD "ROKUTEST"`と`LIST`でプログラムを確認する。
- `RUN`の出力が`24690`となることを確認する。表示を消してから検査し、以前の入力行を結果と取り違えない。

実ROMが本体・装置のZ80、8255、FDCを通して処理した結果です。ROMやBASICコードを差し替えていません。
試験前後のSHA-256照合で元のD88が変わらないことも確認しました。

```powershell
# リポジトリのルートで実行。媒体は別途用意する。
sigma tests/disk-basic.fs 'D:\Media\N-BASIC System Disk PC-8034-2W.d88'
```

試験は両方の装置ROMとN-BASIC/font ROMを`roms/system`に要求します。
初期入力の内容はこのDisk BASIC向けで、任意のゲームD88を使う試験ではありません。
ゲスト書き込みはメモリ上にとどめ、保存する場合も`.work`へ出力します。

## 利用者WAVとCMTの一致

`roms/cacorm_wav.zip`内の`cacorm.wav`を`.work`へ展開して読み込み、
600 bpsで7,240バイトを復調しました。フレーミングエラーは0件でした。
`tests/wav-media.fs`の4項目が成功し、全バイトが`roms/cacorm.cmt`と一致しました。
復調後のバイト列とCMTのSHA-256も一致しました。

```text
2AD19199A830BED5CB21772A1EFD32BFEA1620CC211579CAA985BFF1C4F487E6
```

```powershell
sigma tests/wav-media.fs 'D:\Media\recording.wav' 'D:\Media\reference.cmt'
```

これは復調結果の照合です。この一致だけでゲームの起動や、実際のカセット録音に含まれる劣化・雑音への互換性を保証するものではありません。

## CacormのD88・CMT・WAVからの起動

利用者配置の3媒体で、ゲームのタイトル表示とSPACEによるゲーム画面への遷移を確認しました。
D88は原版ディスク装置ROMから起動します。CMT/WAVは本体ROMのモニターに`MON`、`L`を入力し、
読み込み完了後に`G8100`で起動しました。ロード後の先頭バイトとテープ全イベントの消費も検査しています。
ROM、BASIC、ゲームコードの差し替えや、ホストからRAMへ直接ロードする処理は使っていません。

WAVの最終イベント時刻は9,236フレーム相当でした。最初の9,000フレームの試験では読み込み途中だったため、
`tests/cacorm.fs`では媒体の最終イベント時刻から待機フレーム数を計算し、さらに600フレームの余裕を加えています。
波形の冒頭や無音を短縮して読み終えたことにする処理は行っていません。

```powershell
# リポジトリのルートで実行。媒体の展開・配置は別途必要。
sigma tests/cacorm.fs d88 'D:\Media\cacorm.d88'
sigma tests/cacorm.fs cmt 'D:\Media\cacorm.cmt'
sigma tests/cacorm.fs wav 'D:\Media\cacorm.wav'
```

試験はCacorm向けで、D88が5項目、CMTが7項目、WAVが8項目すべて成功しました。
タイトルの描画、ロードしたゲーム内のCPU実行、SPACEによる画面変化を検査し、
描画結果を`.work/cacorm-*-smoke.png`へ出力します。
開始キーはキーマトリクスから入力しています。2026年12月30日、レモンがCMT版を手動でプレイし、キーボードとゲームパッドの操作、音、継続プレイに問題がないことを確認しました。
別途、利用者の手動操作でBASICへのホストキー入力、F11メニュー、Esc復帰、F12終了を確認しました。

## ゲームの起動確認（2026-12-30）

利用者が配置した14本をSigma 0.15.10でヘッドレス実行し、保存した画面で確認しました。
キーはキーマトリクスまたは文字入力の補助機能から入力しています。音質と長時間の動作はこの確認に含みません。

| 機種 | 媒体 | ゲーム | 確認したところ |
|---|---|---|---|
| 初代 | D88 | Dungeon、I Wa Sanjutsu Nari | ゲーム開始と入力への応答 |
| 初代 | D88 | Underground Monster | 自機の移動 |
| 初代 | CMT | Galaxy Wars、Scramble | ゲーム開始 |
| mkII | D88 2枚 | Cranston Manor | 最初の場面とコマンド入力 |
| mkII | T88 | Galaxian | デモと、Sキーでの開始画面 |
| mkIISR | D88 | Dig Dug、Dragon Slayer、Eggy、Thexder | 自機の移動 |
| mkIISR（N80モード） | D88 | Nuts and Milk | 自機の移動 |
| mkIISR | D88 | Excite Bike | レース開始 |
| mkIISR | D88 2枚 | Xanadu | 最初の場面と入力への応答 |

Cranston Manorは、N80-BASICのシステムディスクで起動する時点でドライブ1にDisk 2を入れておきます。
後から入れると `Bad drive number` になります。

Thexderは当初、起動の途中で停止しました。装置側が約167 Tステートごとに1バイトを、本体の応答を待たずに送るため、
本体と装置を最大256 Tステートずつ交互に進める処理では、途中のデータを取りこぼしていました。
本体がディスク装置のポートを読み書きする直前に、装置側を同じ時刻まで進めるように修正しました。
`tests/disk.fs` に、応答を待たない64バイトの転送試験を追加しています。
修正後に、D88の11本をもう一度実行し、上の表の結果になることを確認しました。

## タスク記録の反映状況

WAVの実装・実ROM試験を#2315/#2316、拡張RAMの実装・統合試験を#2317/#2318に登録し、
結果を記録して完了にしました。拡張RAMは実ROM試験を有効にした83項目もSigma 0.15.3で成功しました。
インストール検証#2313も完了として記録済みです。

Disk BASIC検証#2314とWAV媒体照合（当時#2319）を登録した後、tqueの再照会が
`CorruptData: InvalidInput: invalid/duplicate task ID #2319`で失敗しました。
この時点で書き込みを停止しました。その後、利用者による番号修正後の再照会で復旧を確認しました。
WAV媒体照合は現在#2320で、タイトルと親を確認してから#2314とともに検証結果と完了状態を反映しました。
保存データの直接編集、削除、番号の再割り当ては行っていません。
