# PC8001emu 引き継ぎ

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
- この継続作業では、検証後のタスクごとのcommit/pushが許可されている。
  Git状態を調べ、関連ファイルだけをコミットし、remote一致を確認してtqueへ記録する。
  タグ・リリース公開は別の明示指示を待つ。
- ROM・ゲームをGit/GitHubへ追加しない。`/roms/`、`/.work/`、`/build/`、`/dist/`はGit除外。
- リポジトリ外・外部データは利用者のアクセス規則に従う。
  このセッションでは参照の許可を受けている。別セッションへ無条件に許可を延長しない。
- 私有データを受け渡す場合はWindowsの指定共有先`C:\Users\n_fuk\Dropbox\.agent`を使う。
- 配布は既存のリリースビルド/Inno Setupスクリプトを使う。
  パッケージ作成の範囲、`-Sign`、`CODESIGN_CERT`、exe/installer/uninstaller署名の規則を守る。
  版変更の更新一覧は[チェックリスト](docs/version-update-checklist.md)にある。
- 今回は引き継ぎ文書を作成し、実装・新runtimeの作成・パッケージ作成へは進んでいない。
