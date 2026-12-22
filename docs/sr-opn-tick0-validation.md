# Sigmaのtick0修正後の受入検証

この文書はtick0/MIN版の記録。後続のMED版では残192条件も一致した。
現在の結果は[MED版の受入再検証](sr-opn-med-validation.md)を参照。

2026-12-22、tque #3470（親#3463）。Windows x64でのPC8001emu側の再検証。

## runtimeと変更範囲

Sigma側の[回答](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7934460068)と
修正`17f0f2f48694f0080de5c5c1835dc5d1fd41e00f`を読み、利用者が更新したPATH上のSigmaだけで検証した。
初回の内部生成をtick0へ移す修正が、実行体の動作にも反映されていることを最小再現で確認した。

| 対象 | 値 |
|---|---|
| 実行体 | `C:\Program Files\FORTH Sigma\sigma.exe` |
| 版 | 0.15.7（修正前と同じ版番号） |
| 修正後SHA256 | `C4C687E42E77955D1CE44B3BC1B0CFB4487B9B28FA389D3DAF4FDF1276651FCB` |
| 修正前SHA256 | `C96E5474A1D7B24999831C4380545A55150C8CFD9576BD31B564F274EA7AF3B3` |

修正コミットはソース確認の対象で、インストール実行体のビルド元コミットを証明する値ではない。
接続アダプター・固定vendorコアの時刻処理は変更せず、期限への補正も行っていない。
Sigmaのビルド、インストール変更、既定音源の切替、SR本体への接続は行っていない。

## Timer B照合

同じ`tests/sr-opn-timer-phase.fs`で、RESET後の開始tick0〜1152、prescaler6/3/2を全条件再実行した。
プリセットはreg26h=1、controlは0Ah。差の符号はSigma期限−Forth期限。

| prescaler | ケース数 | 修正前の不一致 | 修正後の不一致 | 修正後の差clock | 繰返し周期の不一致 |
|---:|---:|---:|---:|---|---:|
| 6 | 1153 | 385 | 0 | 0 | 0 |
| 3 | 1153 | 577 | 192 | -36〜+540 | 0 |
| 2 | 1153 | 1153 | 0 | 0 | 0 |

合計3459条件中の不一致は2115から192へ減った。最大絶対差は540clock（135μs）。
Sigma側の式による比較とは独立に、PC8001emuのForthアダプターそのものと照合した結果である。

最小再現のtick0/24/72/1080の期限は、それぞれ293688/293712/293688/294840でForth版と一致。
従来9件失敗していた`tests/sr-opn-native-compare.fs`の112比較は全件成功した。
ただし、この112比較のTimer B列は通常prescalerであり、prescaler3の192不一致が解消したことを意味しない。

`tests/sr-opn-native.fs`には、通常prescalerのTimer B初回期限293688と
直前293687でTimer Bフラグ解除・期限293688で設定となる検査を追加した。
`scripts/test.ps1 -NativeOpn`には厳密比較112件を追加し、修正前runtimeでは失敗する状態を保持する。
全条件の診断は差を記録する試験として残し、192件を一致へ置き換える期待値変更は行っていない。

全条件ログは`.work/sr-opn-timer-phase-tick0.log`、集計は`.work/sr-opn-timer-phase-tick0-summary.json`。
厳密比較は`.work/sr-opn-native-compare-tick0.log`。

## 回帰・実出力

PowerShellから`scripts/test.ps1 -Window -NativeOpn`を実行し、全体成功を確認した。

| 検査 | 結果 |
|---|---|
| Sigma版機能 | 54項目成功（tick0位相のTimer B期限・直前/期限時フラグを含む） |
| FIFO・イベント再開 | 4823項目成功 |
| 境界・DC減衰・所有資源 | 30項目成功 |
| Forth/native厳密比較 | 112比較すべて一致 |
| QUIT後の保持 / 保存画像の再生成 | 7 / 8項目成功 |
| 既存全体回帰 | 成功。Forth機能66、音源同値4922、画素マスク6732比較を含む |
| 初代・mkIIの実ウィンドウ | 各181/181描画、underrun0、標本破棄0 |
| ディスクメニュー | 8/8描画 |
| mkII＋描画＋独立OPN実PCM出力 | 180frame / 140572標本、underrun0、標本破棄0、描画待機成功 |
| YM2608リズムROM | 56項目成功。左右pan/6キー/RESET後保持・波形再現を含む |
| 比較PCMの再生 | Forth144000 / Sigma144000 / リズム72000frame、全3ファイルunderrun0 |

検証開始・終了のruntime SHA256が一致し、途中で実行体が変わっていないことも確認した。
ログは`.work/sr-opn-native-regression-tick0.log`、`.work/sr-opn-native-stream-tick0.log`、
`.work/ym2608-rhythm-tick0.log`、`.work/opn-pcm-playback-tick0.log`。
再生成功は利用者の音質評価とは区別し、聴取評価済みとは扱わない。

## 性能の再測定

他のSigma処理と重ねず、既存と同じ単独音源・既存mkII込みの試験を実行した。

| 条件 | 計測値μs（3回） | ゲスト時間μs |
|---|---|---:|
| 音源単独1秒 | 23576 / 23161 / 22886 | 1000000 |
| mkII＋文字＋音源300frame | 2201455 / 2511457 / 2222958 | 4881001 |
| mkII＋文字・グラフィック＋音源300frame | 2639579 / 2623965 / 2620143 | 4881001 |

全回234288標本、OPN/従来音源の標本破棄0、PCMバイト和62750790で一致。
前倒し性能条件は修正後も通過した。PCMバイト和は修正前62876021と異なるが、
Sigma側が説明した生成位相の変更に伴うものとして、新旧の記録を別に保持する。
CPU動作周波数の継続ログは採取していない。
SR本体、ウィンドウ転送、実音声出力を含む完成時の性能判定とは分ける。

ログは`.work/sr-opn-native-single-tick0.log`と`.work/sr-opn-native-machine-tick0.log`。

## PCMと採用判断

FM/SSG/混合各1秒の比較PCMを、同じ自作列で修正後runtimeから再生成した。
修正前SigmaのPCM/WAVは`.work/opn4-native-before-tick0.pcm`と同名WAVに保存した。
修正後のFM単独1秒・48000標本はForth版と全byte一致した。
SSGはMIN resamplerとの方式差があるため、FM単独の一致を全音源の音質一致へ広げない。

| 区間 | Forth RMS | Sigma RMS | 差分RMS | 不一致frame | 飽和標本 |
|---|---:|---:|---:|---:|---:|
| FM | 312.666 | 312.666 | 0 | 0 | 0 |
| SSG | 339.669 | 334.252 | 513.036 | 47523 | 0 |
| 混合 | 461.012 | 458.413 | 513.036 | 47523 | 0 |

比較WAVと`.work/opn4-wave-report.json`は修正後の値へ再生成した。
修正後Sigmaの3秒PCM SHA256は`6a5a6250c332b431eb08b9cacd852fc78b7eba3be5ddbb5f27a0fa51928385bb`。

prescaler3の192条件の位相差と利用者の聴取評価が残るため、採用ゲート全体は未完了。
通常prescalerの問題が解消したことと、すべての時刻条件の一致を区別する。

追調査#3471で、自作Z80ゲストの保存RAM値とstatus読取りが変わることを確認した。
prescaler6の対照試験では一致。[CPU動作への影響](sr-opn-cpu-impact.md)を参照。
SR BASICや既存ゲームの実行確認とは区別する。

## MED変更の受入判断

2026-12-22、Sigma側のMED試作（全3459条件一致、音源単独でMIN比約20%増）の報告を受け、
PC8001emuとして[MEDへの変更を受け入れる回答](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7935349630)を投稿した。
投稿本文を再取得して一致を確認した。tick0の計算→書込み順も維持する。

性能増とPCM再変更は受け入れるが、これはSigma側の変更に対する判断であり、
PC8001emuのMED版の性能・音質・互換性や標準採用の合格ではない。
PATH上へのMED反映後に、全条件照合・CPU影響・機能・容量・寿命・全体回帰・
実出力・本体込み性能・YM2608独立リズム試験を再実行する。
ここまでの表はMIN版の測定値として保持する。無音区間の調査は別件として扱う。
