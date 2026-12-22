# Windows音声終了時の末尾排出の確認

2026-12-22、tque #3477。
[Sigma Issue #12の追加報告](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7940097059)を受け、
利用者が更新したPATH上のSigmaでWindowsの終了時出力を確認した。

## 更新内容と検証範囲

Sigma側の報告は、`SND-PCM-STOP` mode1でエンジンの排出を待ってからCLOSE・BYEしても、
装置へ渡し済みの末尾が切れる問題への対応である。
Windowsの修正は`d5d43fd`。waveOutの再生位置が渡した量に達するまで待ち、
さらに40ms待ってから装置を閉じる変更をソースで確認した。
Issueには他OSの修正と試験件数の訂正もあるが、今回こちらで実行したのはWindowsだけ。

実行体は`C:\Program Files\FORTH Sigma\sigma.exe`、版表示0.15.7。
SHA256は`D8891AC47ABE53FE2F3F652978DB5483A15273ED1FF54F14A4C8843C291B7AD4`で、
確認の前後とも一致した。前回MED検証の実行体とはハッシュで区別する。
Sigmaのビルド・インストールや製品ソースの変更は行っていない。

ソース`74abc78`から確認時HEAD`81b1a4c`まで、`src/ymfm`と
`src/core/words_ymfm.zig`に差分がないことを確認した。
前回成功した3459時刻条件・負荷測定は繰り返さず、終了・音声経路と基本音源回帰へ範囲を絞った。
ソースのリビジョンは参照対象であり、実行体のビルド元コミットの証明ではない。

## 追加待機なしの捕捉

前回の非ゼロ信号プローブにあった`250 MS`を、検証用コピーから削除した。
`SND-PCM-STOP` mode1 → underrun読取り → `SND-PCM-CLOSE` → 件数検査 → BYEの順で終了し、
アプリ側で排出後の固定待機は行わない。

100msの先入れ無音の後、振幅±32、先頭64標本に符号マーカーを持つ非ゼロ信号を
5秒（240000frame）送信する。先入れ込みの244800frameを全量受理したことも検査した。
既定render endpointをWASAPI loopbackで8秒捕捉し、マーカーから信号末尾までを照合した。
録音側を子プロセスの終了後も動かすことは、再生側の終了を遅らせる処理ではない。

| run | 左の一致frame | 右の一致frame | 左右残差RMS | 0値挿入 | packet欠落/異常フラグ | underrun |
|---:|---:|---:|---:|---:|---:|---:|
| 1 | 240000/240000 | 240000/240000 | 0 | 0 | 0 | 0 |
| 2 | 240000/240000 | 240000/240000 | 0 | 0 | 0 | 0 |
| 3 | 240000/240000 | 240000/240000 | 0 | 0 | 0 | 0 |

48kHz/2ch/float32の捕捉と、元のint16をfloat32へ変換した値が、最後の標本まで全件一致した。
SILENTフラグのある実在packet以外に、架空の無音は補っていない。
比較区間前の起動過渡・先入れ無音は、信号区間へ含めていない。
システム音量・mute・既定デバイスを変更するAPIは使っていない。

## 関連回帰

| 検査 | 結果 |
|---|---|
| `tests/sr-opn-native.fs` | 58項目成功 |
| `tests/sr-opn-native-fifo.fs` | 4823項目成功 |
| `tests/host.fs` | 25項目成功 |
| `tests/sr-opn-native-stream.fs` | 180frame/140572標本、underrun0、標本破棄0、描画待機成功 |

既存のホスト先入れ目標100msは維持した。これと、今回は外した「排出後250ms待機」は別の処理。
アプリ本体には今回取り除くべき同等の追加待機はなく、製品コードは変更していない。

## 結論と確認していない範囲

当環境の通常終了では、排出後の追加待機なしでも全量が出ることを3回確認した。
前の実行体を再使用しての対照捕捉は行っていないため、今回の3回だけで旧版との因果比較をしたとはしない。
STOP mode1を省いたCLOSE、Ctrl+C、異常終了、物理スピーカーやBluetooth、
他OS、長時間・高負荷条件まで検証したという意味ではない。終了待ち時間そのものも定量測定していない。

私有診断は`.work/pcm-tail-probe.fs`、`.work/wasapi-tail-1.py`〜`3.py`、
`.work/analyze-tail-captures.py`。raw捕捉とpacket情報は`.work/pcm-loopback-tail-1.bin/json`〜`3.bin/json`、
照合結果は`.work/pcm-loopback-tail-analysis.json`。
関連回帰ログは`.work/sr-opn-native-tail.log`、`.work/sr-opn-fifo-tail.log`、
`.work/host-tail.log`、`.work/sr-opn-stream-tail.log`。
raw音声やROMは外部へ投稿せず、コミット・プッシュ・パッケージ作成も行っていない。
