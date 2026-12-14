# WAV テープの読み込み

`src/wav.fs` は、WAV の PCM 音声から PC-8001 の 1200/2400 Hz FSK を復調し、既存のテープ装置へ接続します。エミュレーターの実行処理は Forth Sigma だけで動作します。

## 使い方

`src/tape.fs` の後で `src/wav.fs` を読み込みます。`TAPE-LOAD` は `.wav` 拡張子、または RIFF/WAVE の両方の識別子を持つファイルを WAV ローダーへ渡します。CMT の途中に `WAVE` という文字列があっても WAV として扱いません。

```forth
INCLUDE src/all.fs
ALSO Z80 ALSO PC8001
600 TAPE-CMT-BAUD !
S" roms/tape/example.wav" TAPE-LOAD
```

600 bps が初期値です。1200 bps の録音では、読み込む前に `1200 TAPE-CMT-BAUD !` を指定します。WAV のサンプルレートとは別の設定です。読み込み後は BASIC の `CLOAD` またはモニターのロード操作を使用します。

今回の WAV 対応は**入力だけ**です。`TAPE-RECORD` に `.wav` を渡した場合は `-4614` を返し、既存ファイルやマウント済みイメージを変更しません。CMT を WAV の名前で保存する動作はしません。

## 入力形式と処理

- RIFF/WAVE、非圧縮 PCM（format 1）、8ビット符号なし／16ビット符号付きリトルエンディアン、モノラル／ステレオに対応します。サンプルレートは 8,000～192,000 Hz です。
- ステレオは左右を平均しません。各チャンネルを復調して有効なシリアルフレームが多い方を使い、同数なら左を選びます。片側だけに信号がある場合や、左右が逆相の場合も扱えます。
- `fmt ` と `data` の配置順序、未知の RIFF チャンク、奇数長チャンクのパディングを検査します。チャンク範囲、block align、byte rate、PCMデータのフレーム境界を確認します。複数の `fmt `／`data` チャンクは拒否します。
- 浮動小数点、圧縮音声、WAVE_FORMAT_EXTENSIBLE、RIFX、RF64 は未対応です。不正・未対応の WAV は `-4613` を返します。
- DC 成分を追跡して除き、振幅に応じたヒステリシスでゼロクロスを検出します。半周期で 1200/2400 Hz を分け、周波数切替部分の端数を丸めてビットを復元します。
- シリアルデータはスタート1ビット、データ8ビット、パリティなし、ストップ1ビット以上として読みます。通常の8N2録音も読み込めます。不正なストップや途中の無信号部分では診断数を増やしてフレームを再同期します。8N1の完全なストップで音声が終わる場合は、末尾の半周期とサンプル格子の端数を考慮します。途中のデータビットを補って新しいバイトを作る処理は行いません。
- 音声上の時刻で受信イベントを作るため、先頭の空白、キャリア、途中の無音やブロック間隔を詰めません。復調したバイトを既存の USART に渡します。アナログ波形そのものをポートへ出す方式ではないため、独自の波形直接読み取りローダーの互換性は未確認です。

## メモリと上限

WAV 全体はメモリに読み込みません。RIFF のメタデータは seek で調べ、PCM は **64 KiB** のバッファーで分割読み込みします。

最初の復調で受信イベント数を数え、2回目の復調で必要なイベント数だけを確保します。ステレオの場合はチャンネル選択のため左右それぞれを計数します。読み込み途中で失敗しても、現在のマウントは保持します。

RIFF の32ビットサイズの範囲内、音声時間90分以内、イベント数524,288以内を扱います。時間とイベント数は独立した上限なので、連続データでは90分より前にイベント上限へ達することがあります。イベント上限超過は共通テープ層の `-4610` です。イベントは1件3セル（64ビット環境で24バイト）です。音声が長いほど読み込み時間がかかりますが、音声サイズに比例する PCM バッファーの確保は行いません。

有効なバイトが1つ以上あれば、フレーミングエラーがある録音でも復調できた部分をマウントします。600/1200 bps の指定が違う場合や雑音によるデータ破損を、エラー数だけで完全に判定することはできません。`WAV-FRAMING-ERRORS` と読み込み結果を確認してください。

| 語／変数 | スタック | 内容 |
|---|---|---|
| `WAV-LOAD` | `( a n -- )` | WAV を復調してマウントする。通常は `TAPE-LOAD` から呼ぶ |
| `WAV-RATE` | `( -- address )` | WAV のサンプルレート |
| `WAV-BITS` / `WAV-CHANNELS` | `( -- address )` | PCM のビット数／チャンネル数 |
| `WAV-SELECTED-CHANNEL` | `( -- address )` | 選んだ入力チャンネル。左0／右1 |
| `WAV-BYTES` | `( -- address )` | 最後の復調で受信したバイト数 |
| `WAV-FRAMING-ERRORS` | `( -- address )` | 不正なストップを検出した回数 |

## 検証

PowerShell から実行します。Python は合成 PCM の**試験データ生成だけ**に使います。

```powershell
& D:\home\source\zig\forthz\dist\release\bin\sigma.exe tests/tape-rom.fs
python tests/generate-wav-fixtures.py
& D:\home\source\zig\forthz\dist\release\bin\sigma.exe tests/wav.fs
& D:\home\source\zig\forthz\dist\release\bin\sigma.exe tests/wav-rom.fs
```

最初の試験は利用者の N-BASIC ROM で `CSAVE` を実行します。生成スクリプトはその CMT を WAV に変換し、`tests/wav-rom.fs` が同じ ROM の `CLOAD "TEST"` で読み込みます。復元したプログラムを `RUN` し、入力文字列にはない計算結果 `24690` を画面RAMから検出します。

2026-12-14 に WAV 単体602項目、実ROMの8項目が合格しました。PCM8/16、8,000/11,025/22,050/44,100/48,000/192,000 Hz、600/1200 bps、右チャンネルのみ、逆相、DC偏り、合成雑音、速度3%増、8N1、データチャンク先行、1分超・約11.6 MBのWAV、切れたチャンク、不正パディング、未対応コーデック、CMT中の `WAVE` 文字列による誤判定防止を試験しています。

末尾に余分な音を付けない8N1録音を8,000/11,025/44,100 Hzと1200 bpsで検証しました。ストップビット途中・データビット途中で切った録音では、最後の不完全なバイトを追加せず診断数を増やすことも確認しています。また、モーターを回したまま後からテープをマウントしても、古いテープ位置で新しい受信イベントを処理しないことを単体試験とROMの `CLOAD` で確認しています。

実際のカセットから録音した WAV はまだ提供されていないため、テープ劣化、強い雑音、クリッピング、ワウ・フラッターを含む録音との互換性は未検証です。

## 参照

- [NEC PC-8001B User's Manual](https://manuals.plus/m/783461911384940c61404cb2e17f4fd088b7b5aae4d00ceefb10b22a227cf311)：カセットの600 bps、1200/2400 Hz FSK。
- [MAME pc8001.cpp](https://github.com/mamedev/mame/blob/master/src/mame/nec/pc8001.cpp)：600/1200 bps の半周期数とヒステリシス式の受信処理を照合（BSD-3-Clause）。コードの直接コピーは行っていません。
- [Microsoft: RIFF](https://learn.microsoft.com/en-us/windows/win32/xaudio2/resource-interchange-file-format--riff-) と [WAVEFORMATEX](https://learn.microsoft.com/en-us/windows/win32/api/mmeapi/ns-mmeapi-waveformatex)：RIFF チャンクと PCM フィールド。

WAV の Forth 実装と試験データ生成スクリプトは GPL-3.0-or-later です。
