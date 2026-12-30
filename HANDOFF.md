# PC8001emu 引き継ぎ

## 2026-12-27　ゲームパッド設定とテープ高速読込

次は **#4053「ゲームパッド設定画面で実機ボタンの反応を確認」**。実施時期はレモンの判断待ち。
親 #1868 は完了表示だが、`tque ls -r 1868 --tree` では #4053 が残っている。
12月22日以前の「残タスク0件」は当時の記録。

### #4053 の再開手順

1. リポジトリのルートで `git status -sb` と `tque show 4053` を確認する。
   ゲームパッド対応は `194db9a` で main に反映済み。12月22日版の実行ファイルには含まれない。
2. レモンが操作できる時に、PowerShell から `sigma pc8001.fs --model 8001mk2 --no-disk` で起動する。
   BASICの起動後、F11 →「ゲームパッド設定…」を開く。ゲーム媒体は不要。
3. レモンに十字キーの上下左右とボタンを順に押してもらう。入力に合わせて選択行が移り、
   離すと押下表示が消えることを確認する。設定を変えずに終える場合は「キャンセル」→ F11を閉じてF12で終了。
4. 反応しない場合は、機器名、どの操作で反応しないか、選択行と押下表示を記録する。
   `src/gamepad.fs` の `PAD-READ`、`src/pad-ui.fs` の `PAD-SAMPLE`、`src/pad-settings.tcl` の
   `::pcpad::sample` の順に入力値を照合する。実機の結果を記録してから #4053 の完了を判断する。

### ゲームパッドの実装と検証

- #4049〜#4052 は完了。Sigma 0.15.10で標準マッピングのないUSB機器1台（12ボタン、4軸、ハット1組）を検出し、静止時の入力値0を確認した。物理ボタンの押下には利用者の操作が必要。
- `sigma tests/gamepad.fs` で入力21項目、`sigma tests/pad-ui.fs` で保存28項目と実Tk画面26項目が合格。方向・ボタンの押下は模擬入力。既存のF11、キーボード、ホスト、ディスクメニュー、SR音声、アプリの関連試験も合格。
- 初期状態は全キー未割り当て。「テンキー操作を割り当て」で方向とボタン1〜4を設定できる。
  ゲーム別設定は媒体のCRC32とサイズで識別し、テープ、ドライブ1、ドライブ0、共通の順に選ぶ。
  同じ媒体で複数の設定名を保存可能。保存先は `%APPDATA%\PC8001emu\gamepads`。詳細は[キーボードとゲームパッド](docs/keyboard.md#ゲームパッド)。
- Windowsで埋め込みTclの行継続が壊れないよう、`.gitattributes` で `src/*.tcl` をLFに固定した。
  検証用の `.work/pad-check-*` と `.work/pad-ui-*` が残っている。設定の保存先とは別。

### テープ高速読込は元の作業ツリーにのみ存在

引き継ぎ作成時点で追跡済み13ファイルに変更があり、**`tests/tape-fast-rom.fs` は未追跡**。
ゲームパッドのコミットには含めていない。別の環境で再開する場合は元の作業ツリーから差分と新規試験を引き継ぐ。
`git diff` だけでは新規試験を取得できない。ROM・ゲーム・利用者設定はGitに追加しない。

- 画面起動時は高速読込が既定。F11の「高速読込（読込中は消音）」または `--tape-fast` / `--tape-realtime` で切り替える。
  テープ受信中に実時間待ちを省き、描画を抑え、音声出力を停止する。終了時に音声出力を復帰する。
- 再試験は `sigma tests/tape-rom.fs` → `python tests/generate-wav-fixtures.py` → `sigma tests/tape-fast-rom.fs` の順。最後の試験では実ウィンドウと音声デバイスを使う。
  `.work/tape-fast-final.log` ではCMT・T88・WAVの読込結果が通常時と一致。音声有効の短いCMTで1.59秒から0.30秒に短縮した。
- Mario Bros. Specialの指定T88では、CLOAD後のRUNで46,028バイトを600 baudで追加受信する。
  mkIIのN80モードで、RUN入力後からテープ終端まで等速換算約14分16秒、画面転送を省いた高速時の実測は約3分55秒。
  受信待ちそのものを省略する案は提案段階。実装の指示はまだない。

## アプリ・文書・配布統合の完了（2026-12-22、#3375）

最新: 元のSR性能試験を変更せず、Sigmaプロセスを約100ms間隔で監視した3回が
4248617/4244000/4258770us（guest4880999us）で全15項目成功。
監視範囲の他SigmaのCPU増分0、優先度Normal/CPU割当65535を維持。
過去の全未達原因は未特定として保持するが、非並行で3回実時間内という受入条件は達成した。
#3544は原因断定ではなく、同条件比較と性能ゲートの再検証として完了する。
#3545の最終配布検査458項目/195ファイル/24起動も成功。後続の機能回帰と合わせ#3540/#3375の範囲を満たした。
結果追記前の実窓付き配布検査は`.work/sr-release-validation-window.json`に保持し、
結果文書追記後の最終生成物も434項目/12起動で再照合成功（`.work/sr-release-validation.json`）。
#1868まで完了にし、配下の残タスク0件を確認した。
利用者の追加指示によるGit反映のコミットとremote一致はtque #1868/#3375へ記録する。
タグ・リリースは今回の対象に含めない。
以下の未完了の記述は、受入再検証までの経緯。

#3538（配布依存ソース・全文ライセンス）と#3539（CLI・文書）を完了。
release/Innoへvendor/ym2203の16fs/出典/MIT/BSD全文、scripts/*.fs、tests/*.py、docs/patchesを追加。
`scripts/test-release.ps1`を追加し、別cwdから全6構成のsource/saved起動を24回確認。
初回の配布検査454項目が成功。最新の生成先と結果は`.work/sr-distribution-paths.json`、
`sr-release-validation.json`を参照する。確認用の未署名生成物で、公開・実インストールは行っていない。

全体回帰はSR実ROMの実時間条件で停止。guest4880999usにwall5259853us、単独3回も
5084416/5412932/5438926usで未達。CPU区間診断ではwall4239543us/CPU4156.25msで成功したが、
元試験の再確認は5175151/5212915/4242475us（未達2/成功1）。原因は未特定。
閾値・品質・描画負荷を変更せず、#3540/#3375と親#3368は未完了のまま。
残作業は#3544（未達時と成功時の同条件比較・原因特定）と#3545（最終配布の再照合）。
検証済みの子だけを完了にして自動進捗が100%となっていたため、この2件を具体的な残作業として登録した。

後続の媒体・実窓・QUIT・保存画像は継続ログで終了0。テープ101/WAV66/ディスク217、
SR native実窓41/QUIT7/保存8+9が成功。原版システムディスク3枚のSHA最終一致。
全体回帰を中断なく通過したとは扱わない。詳細は[配布統合の検証](docs/mk2-sr-distribution-validation.md)。
Sigmaはインストール済み0.15.7（D8891AC4...）を使用。Linux/SSHアクセスは行っていない。
製品コード・版番号・署名処理は変更なし。コミット・タグ・プッシュ・リリースは行っていない。

## 選定2作品の実キー・実音声確認完了（2026-12-22、#3522/#3374）

Marioはレモンが開始/左右移動/ジャンプ/音を操作・確認し、「問題無し」と回答。
14500frame、PCM11328720、非ゼロ640881、peak1500、underrun0/drop0、終了0/stderr空。
scan44/92/94の入力を記録。最終画像はPHASE 02、スコア000600。
`.work/mario-manual-session.log`と`mario-manual-final.png`を確認済み。
Mappyもレモンが開始/左右移動/動作/音を確認し、「問題無し」と回答。
5715frame、PCM4467986、非ゼロ3548990、peak2134、underrun0/drop0、終了0/stderr空。
scan44/92/94記録。最終画像ROUND01/GAME OVER/score1350。
スクリプト`.work/mappy-manual-session.fs`、結果`.work/mappy-manual-session.log`、
終了画像`.work/mappy-manual-final.png`を確認済み。
両方のPCM統計はタイトルを含む実行全体。元媒体3件のSHA-256は最終確認でも一致。
#3522と親#3374を完了し、次は#3375（アプリ・文書・配布手順の統合）。
利用者の追加指示で、入力診断と検証文書をコミット・プッシュする。本体コード変更なし。
Git反映後のコミットとremote一致の記録はtque #3522/#3374を参照。タグ・リリースは作成しない。
以下の未完了・確認待ちの記述は、この完了までの経緯。

## 実ウィンドウの再試行（2026-12-22、#3522/#3525）

追加の入力API単独診断で、Computer UseのSpace/KP4/KP6はINKEYへ32/52/54として到達し、
フォーカスもtrue。一方、SCAN入力と対象キーの対応はtrueなのに、KEY-EVENT履歴0件、
SCAN-HELD?変化0件。F9の対照もINKEY274のみ。ゲームなしで再現し、観測間隔だけでは説明できない。
`.work/host-input-diagnostic.log`、`host-input-edges.log`へ保存。両試行終了0。
`tests/manual-host-input.fs`で実キー対照を用意した。Space/KP4/KP6を各1秒→F12で終了。
ログは`.work/manual-host-input.log`。実キーは3キーすべてで押下・解放と状態変化が成功。
文字イベント18件、履歴7件、状態変化7件（F12の終了用押下を含む）。終了0/stderr空。
自動送信だけ物理キー履歴が生じない差を特定した。本体コードは変更していない。
続けて`.work/mario-manual-session.fs`で実ゲームの手動確認を準備する。

2作品の描画ウィンドウ取得とキー送信が成功し、Computer Useアクセス拒否は解消。#3525を完了した。
ただしSpace/KP4/KP6を送信してもタイトルからの開始は確認できず、HID監査は両方とも空。
#3522は未完了。入力APIの切り分け後、実ゲームの実キー操作を確認する。
両方3600frame/PCM受理2816256/underrun0/drop0/終了0。
Marioは非ゼロ588011/peak1500、Mappyは全標本0（発音成功には含めない）。
元媒体3件のSHA前後一致。詳細は[再試行記録](docs/selected-games-validation.md#computer-useの再試行2026-12-22)。
今回のコミット・プッシュは行っていない。

## 選定2作品の機能試験（2026-12-22、#3519〜#3522）

Mario Bros. Specialは15項目、Mappyは32項目成功。Space開始、テンキー4/6の移動、
MarioのSpaceジャンプ、初期区間の進行とPCMを確認した。
タイトルPCMをプレイ区間へ混ぜない統計と、無入力の位置対照を使う。
試験は2cfada6/7292c5eへpushしてremote一致を確認。原媒体3件のSHAも前後一致。
[選定ソフト検証](docs/selected-games-validation.md)に範囲と再現手順を記録する。
実OSキーはComputer UseのFORTH Sigmaアクセス拒否で停止。#3525の有効化後に#3522を再開する。
Marioの無入力実窓PCMはunderrun0/drop0、Mappyの実窓PCMはアクセス有効化後に行う。

## Sigma Issue #12への回答（2026-12-22、#3513）

同tick処理順とS16LE既定混合比について、PC8001emu側は両方「確定してよい」と返信した。
補助リズム試験でS16LEを使う例外と、聴取了承の対象がPARTS32によるアプリ側混合である点も明記。
投稿本文を再取得して一致を確認した。[回答と契約](docs/sr-audio-machine.md#sigma共通契約の確定への回答)を参照。

## mkII/SR媒体・周辺機器検証（2026-12-22、#3374）

音源の聴取了承を受け、#3506（ディスク）、#3507（テープ/WAV）、#3508（周辺機器）を分担した。
周辺機器は5構成220項目、CMT/T88は101項目、WAVは66項目が成功。
周辺機器はe2cd904、テープ/WAVの最終補強は03029b3へcommit/pushし、各時点のorigin/main一致を確認した。
N/N80で`CLS`が構文エラーとなることをログで特定し、資料と5構成で確認した`PRINT CHR$(12)`へ修正。
既存の初代Disk BASIC試験も2b1f382で補強し、2装置ROMの39項目が成功した。
対象と手順は[媒体・周辺機器検証](docs/mk2-sr-media-validation.md)。
ディスクは5構成×2装置ROMの217項目・失敗0。10組の機種/モードと固有出力をログで照合した。
原版D88の3枚は試験前後のSHA-256が一致。試験登録と結果表を#3509で統合した。
#3510でレモンが推奨のmkII Mario Bros. Special（T88）とSR Mappy（D88）の検証を了承した。
この2本の入力・音・開始・継続動作を検証する。

## SR音源を本体へ接続（2026-12-22、#3405）

GET@/PUT@と本体統合をbd11abdでpushし、remote一致と#3372/#3413完了を記録した。
続けて#3490〜#3493と#3499へ分担し、`src/sr-audio.fs`を追加した。
`pc8001.fs`がhostの後に読み込み、native API利用可能ならSR通常起動を許可する。
`all.fs`だけの本体試験ではnativeを読み込まないため、従来のガード試験が成立する。

接続67、停止再開27、実ROM15、CLI96、保存画像9項目と全体回帰`-Window -NativeOpn`が成功。
SR実PCMは4画面モード各181/181描画・underrun0/drop0、FM/SSGを分けた追加実行も成功。
音源単独ゲスト1秒が92484/86672/85914μs、CPU/描画込みゲスト4880999μsが
4357934/4332741/4357649μs。各回drop0で技術ゲートを満たした。
実装・再現・聴取候補は[SR音源接続](docs/sr-audio-machine.md)。
#3406はレモンが自作FM/SSG音階を採用。全PCMを捕捉してFM→SSGで再生した。
両方ともunderrun/標本破棄0、最終非ゼロ標本の後に1秒以上の無音を確認。
再生用WAVと手順は[試聴記録](docs/sr-audio-audition.md)。
#3500の準備・再生と#3501のレビューを終え、レモンから「問題無し」との回答を受領した。
音量・音色・テンポと現在の混合比を採用し、#3502/#3406/#3373を完了する。
次は#3374のmkII/SR媒体・周辺機器・互換性検証。
以下のガード維持や音源接続前という記述は、その工程時点の記録。

## Git反映と次工程（2026-12-22）

利用者から「コミット、プッシュして、次に進んで」と追加指示を受けた。
音源受入・SR本体・描画の検証済み変更をGitへ反映してから、#3413へ進む。
以下の「コミット・プッシュしない」は、それぞれの作業時点の記録。

音源受入/SR本体/描画は`0eae653d35a832edabb3d493a7dbd60e5e102409`にcommitし、
origin/mainへpush後、`git ls-remote`のHEAD一致を確認した。

## SR割り込みの継続（#3413）

#3484〜#3486へ分割し、`src/sr-irq.fs`とCPUの既定NOOP応答フックを実装。
CPU76、SR割り込み84、実ROM3モード/機種切替/周期IRQの34項目が成功。
実ROMのVRTC176回/600Hz1719回の応答と割り込み中の計算も確認した。
COPYが資料上プリンタ出力だったため確認し、レモンの選択でGET@/PUT@の画像転送を採用した。
最終全体回帰`-Window -NativeOpn`は終了0。初代/mkII/SR各181/181描画・underrun0/drop0、
独立音源回帰も成功。#3484/#3485を18b57cbでpushし、remote一致を確認した。
[SR割り込み検証](docs/sr-irq-validation.md)を参照。
SR起動ガードを維持し、音源接続は#3405/#3406で対応する。
利用者の追加指示でタスクごとのcommit/push許可を受け、検証済みの割り込み対応と起動検証をGitへ反映する。
GET@/PUT@の158項目が成功し、#3486/#3413/親#3372の範囲を満たした。
PUT後にROMの演算設定が残ることをI/Oで特定し、各試験の準備でPSETを明示指定する。
製品コード/ROMの変更はない。[画像転送検証](docs/sr-transfer-validation.md)を参照。
次は#3405の音源接続。通常起動ガードは音源の機能接続がそろうまで維持する。
進捗はauto、tque更新はメインだけが担当する。

## SR描画の実装（2026-12-22、#3412）

利用者の継続指示で#3412を#3481〜#3483へ分割し、`src/sr-video.fs`を追加した。
4モード、6ページまでの表示マスク、かなCG、パレット、文字/グラフィック優先順位を実装。
単体100、80画面10240000画素の独立照合84、実ROM90項目が成功。
実ROMでSCREEN/LINE/PSET/ページ/CONSOLEを確認し、4画像も確認済み。
初回のSR実窓でunderrun4を検出。非表示字形の省略と320ページ選択整理で修正し、
文字の非表示→表示を含む実窓10項目はunderrun0で成功。
最終コードの全体回帰`-Window -NativeOpn`も終了0。初代/mkII/SR各181/181描画、
underrun0/標本破棄0、ネイティブ音源・QUIT・画像も成功。#3412と子3件を完了した。
詳細は[SR描画検証](docs/sr-video-validation.md)。SR通常起動ガードは維持。
この工程後に#3413の割り込み・機種/モード切替・GET@/PUT@等の実ROM統合へ進んだ。
OPN I/O/PLAY/聴取は#3405/#3406で対応する。
今回もコミット・タグ・プッシュは行わない。

## SR本体の実装（2026-12-22、#3411）

利用者の継続指示で音源の技術ゲート#3442/#3404を完了し、
#3411を#3478（ROM/RAM/3プレーン）/#3479（ALU）/#3480（I/O/WAIT/増設RAM/DMA）へ分割した。
`src/sr.fs`を追加し、`src/all.fs`から読み込む。
単体試験はメモリ56・ALU786523・ボード72項目が成功。
`scripts/test.ps1 -Window -NativeOpn`も終了コード0。初代/mkII各181/181描画、
underrun0/標本破棄0、ネイティブ音源回帰・QUIT・保存画像も成功。#3411と子3件を完了した。
この本体実装時点では描画#3412以降に着手していなかった。最新の描画状況は上記を参照。
[本体検証](docs/sr-board-validation.md)に範囲と再現方法を記録した。
今回もコミット・タグ・プッシュは行わない。

## 2026-12-22の再開後の更新

最新の追加確認: #3477でWindows終了時の末尾修正を確認した。
PATH上0.15.7 SHA256は`D8891AC47ABE53FE2F3F652978DB5483A15273ED1FF54F14A4C8843C291B7AD4`。
STOP mode1後の追加待機を外してCLOSE・BYEし、5秒240000frameを3回WASAPI捕捉。
全3回で左右全標本一致、末尾欠落/0値挿入/packet異常0、underrun0。
音源58/FIFO4823/host25/独立音源実PCM180frameも成功。
[末尾排出の確認](docs/audio-tail-validation.md)を参照。MED時刻処理のソース差分はないため全条件/性能は再測定していない。

最新: PATH上のMED/Windows音声更新版（SHA256 `E0BF80DD3042890724BCCF972483DEF9750F231F0D03A97939FD226704F0BAB1`）で#3474再検証を完了。
時刻全3459条件・全prescalerのCPU保存値/読取り値が一致し、残192条件も解消した。
音源58/FIFO4823/境界30/厳密112/QUIT7/画像8、既存機能回帰とMED性能条件は成功。
Windowsの80ms先渡し後に初期underrun1を再現し、#3475で`HOST-PCM-GOAL`を2400→4800へ変更。
50→100msでアプリのキュー目標が増える。調整後の初代/mkII各181/181描画、独立OPN実PCMともunderrun0/破棄0。
既定render endpointで5秒240000frameをWASAPI捕捉し、左右全標本一致・0値挿入0・packet欠落0。
生の捕捉は`.work`内のみ。音質聴取や物理スピーカー評価、長時間/高負荷保証は別。
現在の結果は[MED受入再検証](docs/sr-opn-med-validation.md)を優先する。
利用者指示で[今回の検証結果をIssue #12へ投稿](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7936999308)し、本文を再取得して確認済み。
以下のMIN版・192条件残存・回答待ち等は経緯の記録。

最新の判断: [Issue #12へMED変更の受入回答](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7935349630)を利用者指示で投稿し、再取得本文一致を確認した。
音源単独約20%増とPCM変更、tick0で計算→書込みを受け入れる。
MEDのPATH反映後に全条件/CPU影響/回帰/実出力/性能を再検証する。
以下の結果はMIN版であり、MED版や標準音源の採用完了ではない。無音区間は別件。

最新: Sigmaのtick0修正を反映したPATH上0.15.7で#3470の再検証を完了した。
runtime SHA256は`C4C687E42E77955D1CE44B3BC1B0CFB4487B9B28FA389D3DAF4FDF1276651FCB`。
prescaler6と2は各1153条件すべて一致、prescaler3は192条件（最大135μs）の差が残る。
旧112比較の9不一致は解消し、全件一致。通常prescalerの期限を固定する回帰も追加。
全体回帰・初代/mkII実窓・独立音源実PCM・リズム56項目・比較3ファイル再生も成功。
音源機能は54項目。mkII＋描画＋音源4.881秒分は約2.62〜2.64秒、標本破棄0。
FM単独1秒はForthと全標本一致。SSGの方式差・prescaler3の残件・利用者聴取評価は未解決。
現在の結果は[修正後の検証](docs/sr-opn-tick0-validation.md)を優先する。
#3471でprescaler3の差が自作Z80ゲストの保存RAM/読取り値へ現れることを確認。
通常prescaler6では対照一致。[CPU影響調査](docs/sr-opn-cpu-impact.md)に結果を記録。
実ROM起動での使用状況は、この時点ではSR本体が未統合のため調べていない。ROM静的検索だけで非使用と断定しない。
その後、prescaler3の残差は[MED版](docs/sr-opn-med-validation.md)で解消した。
利用者の指示で[prescaler3の追加対応をIssue #12へ依頼](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7934855554)し、本文を再取得して確認済み。
CPU試験とSigma単独再現を報告し、36clockごとのFM更新基準でTimer B/status/IRQを揃える対応を依頼。回答待ち。
以下の調査依頼・旧runtimeの差は経緯の記録。

利用者から実装継続、`D:\home\source\zig\forthz`とtqueへのアクセス許可を受けた。
使用runtimeは利用者指定のPATH上`C:\Program Files\FORTH Sigma\sigma.exe`のみ。
最初の0.15.7はAPI無効だったが、利用者の有効化後に必要語の存在を確認した。
Sigmaの検証用ビルド・別runtimeへの切替は行っていない。

- #3417は既存の方式判断と継続指示を反映して完了。
- #3442を#3460〜#3465へ分割。環境固定#3460、比較列#3461、接続#3462、寿命#3464は完了。
- `src/sr-opn-native.fs`を独立追加。既定音源・SR起動ガードは未変更。
- 機能53項目、FIFO/イベント再開4823項目、保存画像8項目が成功。
- #3463の厳密照合でTimer B初期期限に72clock差を検出。
  112比較中9不一致（期限・境界でのIRQ/status）。採用は保留。
- 続く#3468で開始tick0〜1152×3prescalerを照合。3459中2115条件で初回期限が異なり、
  最大絶対差1080clock（270μs）、繰返し周期の不一致0。
  [位相調査](docs/sr-opn-timer-phase.md)に一次資料・原因・採用判断の選択肢を記録。
  72clockはtick0だけの値で、一律補正はできない。利用者の仕様判断前に比較条件を緩和しない。
- 利用者の指示で[ Sigma Issue #12へ調査依頼](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7933951314)を投稿し、本文を再取得して確認済み。
  ROM不要のSigma単独再現コードと全条件の集計を添えた。Sigma側の回答待ち。
- PATH上Sigma0.15.7で`scripts/test.ps1 -Window -NativeOpn`が成功。
  初代/mkII各181/181描画、PCM underrun0、標本破棄0。
- Sigma版は既存mkII＋描画＋音源の4.881秒分を、グラフィックあり3回とも
  約2.53〜2.55秒、標本破棄0で処理。SR本体完成後の判定とは分ける。
- 詳細と再現方法は[接続試作](docs/sr-opn-native.md)。比較WAVは`.work/opn4-*.wav`。
- リズムROMは`roms/system/ym2608_adpcm_rom.bin`、8192byte、Git除外対象。
  YM2203には使わない。追加試験#3467でYM2608単独の56項目が成功。
- #3467の残存試験: 境界30/QUIT7項目成功、mkII＋描画＋独立OPN実PCM出力180frame成功。
  比較音源3ファイルの再生は全てunderrun0。リズムWAVも`.work/ym2608-rhythm.wav`へ生成。
  厳密比較は112比較中9不一致を再現。未解決のTimer B差と利用者の聴取評価が採用条件として残る。
- 今回の指示ではコミット・プッシュは行わない。下記の以前の許可を再適用しない。

以降は2026-12-21時点の記録。runtimeの版・分割前のタスク状態・再開位置は上記を優先する。

作成日: 2026-12-21 22:17 JST。引き継ぎタスク: tque #3459。

## 再開位置

初代とmkIIの回帰を維持しながら、PC-8001mkIISR対応を進めている。
mkIIのソース版は動作検証まで完了。SRは仕様表とForth音源の独立試作まで進んだ。
Forth音源を含む負荷試験が実時間に届かなかったため、Sigmaのymfm APIを使う接続試作へ進む案を整理した。

Sigma側のAPI・実装を受け入れる判断はIssue #12へ返信済み。
PC8001emu側のネイティブ接続、SR本体、標準音源への切替は次の工程で行う。
直前の依頼は「対応するタスクを検討して」、今回の依頼は「引き継ぎを作成して」。
直前に提示した6分割案は、子タスクの登録と実装開始の前の段階である。
再開の指示に応じてまずタスクを整理する。引き継ぎ作成を実装開始へ広げない。

## Gitと実行環境

- リポジトリ: `fukuyori/PC8001emu`、ブランチ `main`。
- 文書作成開始時のHEAD: `1c38872a162c84e4cdfb2097091c9da9e8704dbf`。
  `git ls-remote origin refs/heads/main`と一致し、作業ツリーはcleanだった。
- 最終コードのコミットは上記。引き継ぎ文書のコミットは`git log`とtque #3459で確認する。
- PowerShellを使う。既存の実行体・ビルド・Git状態を調べてから新たなビルドを提案する。

2026-12-21 22:17 JSTのruntime再確認:

| 対象 | 状態 |
|---|---|
| PATH上のSigma | `C:\Program Files\FORTH Sigma\sigma.exe`、0.15.6 |
| 上記の新音源API | `REQUIRE-AUDIO ALSO AUDIO`後の`[DEFINED]`で、`SND-CHIP-YM2203`、`SND-CHIP-PARTS32`、`SND-CHIP-INPUT`はすべて0 |
| Sigmaソース | `D:\home\source\zig\forthz`、VERSION 0.15.7、HEAD `b2785e509f5603822ef40067859feb7687391117` |
| Sigma作業ツリー | untracked `.zig-cache-claude/`がある。保持する |
| PC側の基準runtime | `build/installer-585fab14064d4a7883c4817ebe3f522b/release/sigma.exe`、既存試験で使用した0.15.3。ファイル存在を再確認 |

ソースの版とインストール済み実行体は異なる。新APIを使う次の試作では、
API有効の既存実行体を先に探し、必要な場合だけ検証用runtimeを別に用意する。
Sigma本体の再実装や、通常インストール済みruntimeの置換を前提にしない。

## 完了した実装

### mkII

- 機種・ROM構成、N/N80、ROM/RAMマップ、VRAMとWAIT。
- 320/640グラフィック、属性・文字との合成、内蔵/増設RAM、DMA経路。
- 実ROMの起動、PRINT、SCREEN/LINE/PSET、実ウィンドウと初代回帰。
- 詳細: [機種構成](docs/model-configuration.md)、[mkIIメモリ](docs/mk2-memory.md)、
  [mkII描画](docs/mk2-video.md)、[統合検証](docs/mk2-validation.md)。

### Forth製YM2203の流用と同値最適化

- `vendor/ym2203/`の16ファイルはFM7emu
  `e104ca867fa3ae4a60b660d937f16517084a16cf`から固定した原本。
  PC8801emu由来のMITコードとymfm由来BSD-3-Clauseコードの表示・全文ライセンスを保持。
  [出典・ハッシュ](vendor/ym2203/README.md)と[第三者表示](THIRD_PARTY_NOTICES.md)を参照。
- `src/sr-opn.fs`は4MHz・48kHz mono S16LEの独立アダプター。
  `src/all.fs`、SRのI/O、ホスト音声へは、次の本体接続工程で組み込む。
- `OPN4-*`の既存契約をSigma版接続の境界に使う案。
  RESET、時刻まで進行、ADDRESS/DATA書込み、STATUS/DATA読出し、IRQ、次期限、PCM取得/消費を持つ。
- 標本nの時刻は`ceil(n*4000000/48000)`、生成数は`floor(target*48000/4000000)`。
  同時刻のバス書込みが過去のPCMへ影響しない。
- 既存混合はFMを1/8、SSG3音を平均化してDC除去後1/8、最後にS16へ制限。
- 文字マスクのテーブル化・セル単位合成と、音源内部の繰り返し検査の削減を実施した。

主要コミット:

| コミット | 内容 |
|---|---|
| `035eef2` / `137212a` | コア固定、ライセンス、原本の改行保持 |
| `9f78fec` | 4MHzアダプターと機能試験 |
| `b81b35f` | FM/SSG成分別の処理費用 |
| `5d07993` | 文字マスク・合成の同値最適化 |
| `606155f` | 音源イベント処理の同値最適化 |
| `1c38872` | 本体込み負荷試験と全体回帰の記録 |

## 試験と性能の根拠

[音源試作](docs/sr-opn-prototype.md)、[同値音源最適化](docs/sr-opn-optimization.md)、
[描画最適化](docs/video-mask-optimization.md)、[本体込み測定](docs/sr-opn-capacity.md)を参照。

- Sigma 0.15.3/0.15.6: 音源機能66項目、全PCM・動的状態の同値4922比較が成功。
- 画素/マスク同値6732項目、既存video34・mkII video43項目が成功。
- 基準0.15.3でPowerShellから`./scripts/test.ps1 -SigmaPath <runtime> -Window`が成功。
  CPU、メモリ、媒体、CLI、実ROMを含む。
- 初代とmkIIの実ウィンドウは各181/181描画完了、PCM underrun0、標本破棄0。
- mkII実ROMのCPU・文字/グラフィックと独立Forth音源を同じrunで計測すると、
  4.881秒のゲスト時間に約6.63〜6.88秒。実時間性能の条件には届かなかった。
  SR本体の処理、画面転送、実音声出力を加える前の負荷試験である。
- 継続ログ付きの再測定では経過26.03秒にSigmaのCPU時間25.73秒。
  単発のCPU負荷表示だけを原因とせず、計算時間を削減する方針とした。
- 過去の音源25%予算は提案値であり、利用者指定の停止条件ではない。

手元のログ・資料はGit除外の`.work/`へ置いている。
`sr-opn-regression.log`、`opn4-machine-loadcheck.log`、
`opn4-machine-load-samples.csv`など。引き継ぎ時に主要ログの存在を再確認した。
根拠の要約・再現方法は上記のコミット済み文書にある。

## Sigma Issue #12の現在地

[Issue #12](https://github.com/fukuyori/ForthSigma/issues/12)は、2026-12-21 22:17 JSTの再取得でOpen、コメント7件。
ロクからの返信:

- [Sigma側の受入判断](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7910769895)
- [外部入力・成分別出力の追加への返信](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7911461586)

最新のSigma側報告:

- `4529609`: YM2203の11語、任意の静的組み込み。
- `7cc337b` / `2df5271`: 外部入力とPARTS32、計13語。
- `844db6e` / `4edf941` / `28df7ca`: YM2608とROM設定、演奏例、計15語。
- Windows/Linux/macOSの機能有効・無効試験と、YM2203/YM2608演奏例の実聴成功を報告。
- YM2203単独の約4.9秒分を46〜69msで生成したとの報告。
  PC8001emu全体や同一品質条件の測定値として転用しない。

[最新返信](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7912674085)、
[日本語手引き](https://github.com/fukuyori/ForthSigma/blob/main/docs/GRAPHICS_AND_SOUND.ja.md)、
[決定文書](https://github.com/fukuyori/ForthSigma/blob/main/docs/DECISIONS.md)を次回も再取得する。
本プロジェクトの対象はYM2203。YM2608の対応をPC-8001mkIISRの追加要件へ広げない。

### 接続に必要な契約

- ビルドは`-Dymfm=true -Daudio=true`。AUDIO語彙の`SND-CHIP-*`を使用する。
- `SND-CHIP-CREATE ( model clock-hz rate channels format -- chip ior )`。
  PC側はYM2203、4000000Hz、48000Hz、channels=1を対象とする。
- `WRITE ( value port tick chip -- ior )`、`READ ( port tick chip -- value ior )`。
  port0はaddress/status、port1はdata。内部レジスター番号をportとして渡さない。
- `INPUT ( value line tick chip -- ior )`。line0/1はPA/PB、初期値とRESET後は255。
  レジスター7の方向に従い14/15の入力読出しへ効く。同tickのINPUT/READは呼出し順。
- `RUN ( events event-count target pcm capacity chip -- events-done frames-done reached ior )`。
  イベントは32byte、LE64の`tick/opcode/port/value`。opcode0はバス書込み、1は外部入力。
- tickは非負の絶対チップ時刻。同tickはTimer A/B、内部標本・PCM、バス操作の順。
- `SND-CHIP-PARTS32`のYM2203出力は16byte/frame。
  FM、SSG A/B/Cの順のLE signed32。YM2608の12byte/frameと混同しない。
  平均化・SSGだけのDC除去・ゲインはForth側で適用できる。
- `capacity`と`frames-done`はフレーム単位。4096frameのFIFOを持ち、容量不足は再開可能。
  READ/WRITE/INPUTでFIFOが足りなければ変更せず-528。PCMを勝手に破棄しない。
- `STATE ( chip -- status irq ior )`、`DEADLINE ( chip -- deadline pending ior )`。
  既存`OPN4-NEXT`の「期限なし=-1」と、Sigmaの「pending=0」を接続層で整理する。
- nativeのfidelityはMIN、S16LEの既定混合は各出力を1/4で加算。
  既存Forth版のMAX相当の位相処理・混合との違いを、同一PCM前提にせず評価する。
- 音源はABORT/THROW/QUITを越えて残る。明示DESTROYまたはState終了で破棄。
  保存画像に音源は入らず、起動時に生成し直して保存済みハンドル変数を置き換える。

## tqueと次に登録する分割案

全体は`#1868 → #3368`。#3369、#3370、#3371は仕様・基盤・mkII工程。
#3404は音源性能試作、#3417は方式の判断、#3442はSigma版の接続・受入試験。
#3417と#3442は現在todoで、#3442は#3417に依存している。
備考に初期の判断待ち・過去のAPI語数などが残るので、次回の整理時に現在地へ揃える。
Sigma側の受入を最初からやり直す必要はなく、PC側の採用試験と区別して管理する。

直前に提示した案は、#3442を「接続・単独受入・性能ゲート」に絞り、以下へ分割するもの。
以下のA〜Fは説明用の仮番号で、子タスクの表示IDではない。

| 案 | 名前 | 前提 | 完了条件案 |
|---|---|---|---|
| A | [P] API有効runtimeの確認・契約固定 | 方針の記録 | 実行体の版・commit・機能を固定しAPIをprobeする |
| B | [P] 比較用レジスター列・期待値の整備 | 方針の記録 | FM/SSG/INPUT/timer/CSMの自作列と比較値を用意 |
| C | Sigma版YM2203アダプターの実装 | A・B | OPN4契約、PARTS32混合、時刻・IRQ・期限を接続 |
| D | [P] 時刻・状態・分割生成の照合 | C | 同時刻操作、期限、状態、微小容量再開を検査 |
| E | [P] 音源寿命・保存後再生成の検証 | C | RESET/ABORT/DESTROY/SAVESYSを検査 |
| F | 性能ゲート・初代/mkII回帰判定 | D・E | 単独と本体込みを測定し回帰を通す |

同じバックエンドでは一括/分割のPCM全byte一致を要求する。
Forth/native間は観測可能な時刻・状態と合成方式による波形差を分け、
差の理由と採用基準を記録する。品質判断が必要なら比較用PCM・ログを先に揃えてレモンへ提示する。
Fの直前提案は「3回ともゲスト時間内、標本破棄0、既存回帰成功」。
SR本体完成後の実時間判定は別に行う。性能測定は他のSigma試験と重ねない。

### 依存順と重複防止

```text
#3442の単独受入・既存本体込み性能 → #3404完了
    → [P] #3411 SRメモリ/ALU/I/O/WAIT
    → [P] #3412 SR4画面モード/CG/優先順位
        → #3413 実ROM起動・描画・本体割り込み統合
        → #3372完了
            → #3405 SR音源I/O/IRQ/本体音源混合への接続
            → #3406 実ウィンドウ・PLAY・レモンの聴取確認
            → #3374 媒体/周辺/ソフト互換性
            → #3375 アプリ/文書/配布
```

#3442へSR本体完成後の全体試験を押し込むと、#3404待ちのSR実装との順序が成立しない。
前倒しの性能試験は既存mkIIを使う負荷試験に限定し、後段は#3405/#3406へ残す。
単独音源のSAVESYS試験はE、SRアプリ全体の保存・配布は#3375と分ける。

## SR本体の実装根拠

- [採用仕様と試験条件](docs/sr-implementation-design.md)が#3410で作成済み。
- [仕様調査](docs/mk2-sr-spec.md)、[SR一次資料](docs/sr-reference-findings.md)を読む。
- NEC資料を優先し、補足はレモン承認済みのCSCP挙動モデル。
  GPLv2のCSCPソースをコピー・翻訳せず、仕様・入出力の事実から独立実装する。
- SR ROMは40KB、GVRAMは48KB、3plane、ALU/read latch、4画面モード、
  ひらがなCG、優先順位、割り込みマスクの採用表がある。初期値やモードを推測で増やさない。
- ROMは`roms/system/`。提供済みのSR ROMに対する出典上のBAD_DUMP注記は仕様調査に記録済み。
  ROMの書換え・パッチを起動不具合の解決策にしない。I/OとCPUログで切り分ける。
- `src/model.fs`のSR起動ガードは、必要な機能と試験がそろった段階で解放する。
  独立音源の合格をSR全機能の合格として扱わない。
- `.work/cscp-pc88-reference.cpp`と`.work/sr-basic-ocr.txt`は手元に存在する。
  参照リビジョンと原資料への案内はコミット済み仕様文書にある。

## 作業ルール

- 名前はロク、利用者はレモン。自然な日本語で説明する。
- 質問・検討・引き継ぎを、コード修正の指示へ拡張しない。重大な仕様判断は先に確認する。
- Queued follow-up inputsは禁止。
- 各タスク開始時に番号・名前・終了予定を知らせ、予定が変われば連絡する。
- 進捗はauto。数値を手入力しない。30分以上の見込みなら子タスクへ分ける。
- 並行可能な担当を[P]で分け、担当ファイルを明確にする。
  tque更新・完了・Git操作はメインだけが行う。
- Git操作は現在の利用者指示を優先し、コミット・タグ・プッシュは依頼内の明示指示がある場合のみ行う。
- ROM・ゲームをGit/GitHubへ追加しない。`/roms/`、`/.work/`、`/build/`、`/dist/`はGit除外。
- リポジトリ外・外部データは利用者のアクセス規則に従う。
  このセッションでは参照の許可を受けている。別セッションへ無条件に許可を延長しない。
- 私有データを受け渡す場合はWindowsの指定共有先`C:\Users\n_fuk\Dropbox\.agent`を使う。
- 配布は既存のリリースビルド/Inno Setupスクリプトを使う。
  パッケージ作成の範囲、`-Sign`、`CODESIGN_CERT`、exe/installer/uninstaller署名の規則を守る。
  版変更の更新一覧は[チェックリスト](docs/version-update-checklist.md)にある。
- 今回は引き継ぎ文書を作成し、実装・新runtimeの作成・パッケージ作成へは進んでいない。
