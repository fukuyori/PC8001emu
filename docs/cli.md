# 起動とコマンドライン

PC8001emu は Forth Sigma のソース起動と、SAVESYS で保存した実行ファイルの両方に対応します。ROM は利用者が用意してください。配布物には含めません。

```powershell
# ソース起動。Sigma の実行ファイルを指定する場合
.\scripts\run.ps1 -SigmaPath D:\home\source\zig\forthz\dist\release\bin\sigma.exe --help
.\scripts\run.ps1 --basic 110 --expansion 8012

# SAVESYS で作成した実行ファイル
.\PC8001emu.exe --help
.\PC8001emu.exe --app-version
.\PC8001emu.exe --rom-dir D:\PC8001\roms --headless --frames 120 --no-disk
```

`--help` と `--app-version` は ROM の読み込みやウィンドウ作成を行いません。Sigma 0.15.2 は単独の `--version` をホスト側で処理するため、アプリのバージョンには `--app-version` を使用してください。

| オプション | 内容・既定値 |
| --- | --- |
| `--help` | ヘルプを表示 |
| `--app-version` | アプリのバージョンを表示 |
| `--headless` | ウィンドウ・音声出力を作成せず実行。フレーム数を省略すると 120 |
| `--frames N` | N フレームで終了。1〜10000000。通常の画面起動では省略すると継続実行 |
| `--rom-dir DIR` | BASIC・フォント・ディスク装置 ROM のディレクトリ |
| `--basic 101\|102\|110` | N-BASIC の版。既定は 110 |
| `--expansion none\|8011\|8012` | 拡張 RAM なし、PC-8011 32 KiB、PC-8012 128 KiB。既定は none |
| `--tape FILE` | CMT・T88・PCM WAV を読み込む |
| `--tape-baud 600\|1200` | CMT のバイト列へのタイミング付与と WAV 復調の通信速度。既定は 600 |
| `--disk-rom FILE` | PC-80S31 の 2048 バイト ROM を指定 |
| `--disk0 FILE` / `--disk1 FILE` | 各ドライブに D88 イメージをマウント |
| `--no-disk` | ディスク装置を接続しない。ディスク ROM・イメージ指定との併用はエラー |
| `--voices 1\|3` | PCG 音声のチャンネル数。既定は 3 |
| `--no-audio` | 音声出力を停止 |

値は別の引数で渡します。空白を含むパスは PowerShell の引用符で囲んでください。相対パスの基準は起動した作業ディレクトリです。ソース読み込み中だけ一時的にリポジトリへ移動し、読み込み後は元の作業ディレクトリに戻します。

ROM の既定位置は、ソース起動ではリポジトリ直下の `roms/system`、SAVESYS 起動では実行ファイルのディレクトリにある `roms/system` です。実行ファイル名だけで起動された場合は、現在のディレクトリと PATH を調べます。Windows では拡張子なしの名前に `.exe` を補う検索も行います。長すぎる PATH 要素は飛ばします。Sigma が PATH 全体を取得できない場合や、配置先を解決できない場合は `--rom-dir` が必要です。`--help` と `--app-version` はその場合も使用できます。Sigma 0.15.2 の実行環境では、3712 文字の PATH に対する `GETENV` がエラーになることを確認しました。

空文字列の引数はエラーとして扱います。その後にあるオプションを黙って無視することはありません。長すぎる引数をエラー表示する際は、先頭 255 バイトまでを表示します。

BASIC ROM は `n80v101.rom`・`n80v102.rom`・`n80v110.rom` のうち選択した版の 24576 バイト、フォントは `font.rom` の 2048 バイトが必要です。ディスク ROM の指定を省略すると、ROM ディレクトリの `disk.rom`、続いて `PC-80S31.ROM` を探します。いずれもなければディスク装置を接続せずに起動します。`--disk0`・`--disk1` を使う場合は装置 ROM が必要です。

テープの指定は媒体をマウントする操作です。BASIC の `CLOAD` やモニターの `L` など、ゲスト側の読み込み操作は別途行ってください。WAV は読み込み専用です。`--tape-baud` は録音時の通信速度と合わせてください。復調時にフレーミングエラーが検出されると件数を表示し、復調できたバイト列をマウントします。速度違い・雑音・破損をすべて検出する保証はなく、件数が 0 でも正常なデータとは限りません。

D88 へのゲストの書き込みはメモリに保持されます。この CLI は元のイメージファイルを自動保存しません。終了時に未保存の変更があれば警告して媒体を破棄します。永続化する運用は未決定です。Forth の `D88-SAVE ( path length drive -- )` は明示保存用の API として存在します。

画面起動時の操作は F6: PCG 表示切替、F7: 1/3 音声切替、F8: テープ巻き戻し、F9: 一時停止、F10: リセット、F12: 終了です。

## エントリーポイントと検証

`APP-MAIN ( -- )` は SAVESYS 用のエントリーポイントです。定義の読み込みだけでは ROM や媒体を開きません。`pc8001.fs` の読み込み前に `TRUE CONSTANT NO-APP-START` を定義すると自動起動を抑制できます。ビルド側は `APP-MAIN` を `APP-ENTRY!` へ登録します。

```powershell
& D:\home\source\zig\forthz\dist\release\bin\sigma.exe tests/app.fs
& D:\home\source\zig\forthz\dist\release\bin\sigma.exe pc8001.fs --headless --frames 3 --no-disk --no-audio
```

引数解析・既定値・不正値・引用符付き PATH 検索・空引数・長すぎる引数と PATH 要素は 52 チェックで確認しました。リポジトリ外を作業ディレクトリにしたソース起動、既定 ROM 位置での 3 フレーム実行、PowerShell ラッパーの `--help` 転送も確認済みです。SAVESYS 版では空引数の終了コード 1、長い PATH 環境での `--app-version`、明示 ROM 位置での 2 フレーム実行を確認しました。Windows の拡張子なし PATH 起動は、同じ辞書から保存した配置先表示用エントリーポイントで確認しています。これらの検証だけで、各ソフトウェアの動作や実機との完全な互換性を保証するものではありません。
