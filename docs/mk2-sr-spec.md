# mkII / mkIISR 仕様調査・基準動作

2026-12-21。tque #3369。工程0は完了し、工程2まで実装・検証した。
本書は参照実装で確認した動作と、実機仕様として未確定の項目を区別する。
実装の現在地と結果は [mkII統合検証](mk2-validation.md) を参照。

## 参照元

- [MAME pc8001.cpp](https://github.com/mamedev/mame/blob/602f43d94ba77208dbb80e09e78f21b98931f328/src/mame/nec/pc8001.cpp)
  （以下M）。BSD-3-Clause、Curt Coder / Angelo Salese。
- [同 pc8001.h](https://github.com/mamedev/mame/blob/602f43d94ba77208dbb80e09e78f21b98931f328/src/mame/nec/pc8001.h)。
- [CSCP pc88.cpp](https://github.com/SHARPENTIERS/Common-Source-Code-Project/blob/3ba8b6772b911e11632a9ece8a3f5acc2ac0be45/src/vm/pc8801/pc88.cpp)
  （以下C）、[VM構成](https://github.com/SHARPENTIERS/Common-Source-Code-Project/blob/3ba8b6772b911e11632a9ece8a3f5acc2ac0be45/src/vm/pc8801/pc8801.cpp)。
  既存の `THIRD_PARTY_NOTICES.md` の方針に従い、挙動の照合に限る。
  GPLv2コードのコピー・翻訳・取り込みはしない。

参照ファイルはGitHub APIで取得し、上記リビジョンに固定した。
作業用コピーは `.work/mame-pc8001-reference.cpp`、`.work/cscp-pc88-reference.cpp` 等。
NECのmkIIユーザーズマニュアルとの照合は [mkII一次資料の結果](mk2-reference-findings.md) に記録した。
SR側の追加照合は [SR資料調査](sr-reference-findings.md) へ記録する。

## ROM識別

`scripts/check-mk2-sr-roms.ps1` でサイズ、SHA-1、SHA-256を取得できる。
2026-12-21の実行では、追加6件と既存font.romの計7件がMの登録サイズ・SHA-1に一致した。
ハッシュ一致は登録データとの同一性を示し、実機での正常動作を保証しない。

| roms/system以下 | bytes | SHA-1 | Mでの分類 |
|---|---:|---|---|
| pc8001mk2/n80_2.rom | 32768 | c12d34e42021110930fed45a8af98db52136f1fb | mkII本体ROM |
| pc8001mk2/kanji1.rom | 131072 | 82e11a177af6a5091dd67f50a2f4bafda84d6556 | 漢字ROM |
| pc8001mk2sr/n80_2sr.rom | 32768 | e8db5dc5eae11da14e48656d324874e59f2e3844 | SR本体の互換用ROM |
| pc8001mk2sr/n80_3.rom | 40960 | 9bfa5009d703cd31caa734d932d2a847d74cbfa6 | SR ROM、**BAD_DUMP** |
| pc8001mk2sr/font80sr.rom | 4096 | 565dc8e5e46b1633cb434d12b4d8b3a662546b33 | SR CG、offset $0000 |
| pc8001mk2sr/fonthira.rom | 2048 | 10c5f85adcce540cbd0a11352e2c38a84c989a26 | ひらがな、offset $1000 |
| font.rom | 2048 | 84b90f69671d4b72e8f219e1fe7cd667e976cf7f | SRのfontkata.romと同一、offset $1800 |

出典: Mの `ROM_START(pc8001mk2)`、`ROM_START(pc8001mk2sr)`。
fontkata.romという名前のファイルを新たに用意する必要はない。
ロード時に既存font.romを参照する設計にできる。元ファイルの改名・改変はしていない。
漢字ROMもSRの登録と同一だが、オプション実装の要否は未決定。

`n80_3.rom` は参照元自体がBAD_DUMPである。配置ROMだけが破損していると判断する根拠はない。
ROMを補正せず、実ROM試験で問題が出た場合はCPU・メモリ・I/Oのログと併せて調べる。
BAD_DUMPの理由・影響範囲は、この調査では特定していない。

## 本体・メモリ・I/Oの差分

以下は参照実装で確認した内容であり、実機仕様の確定版ではない。

| 項目 | mkII | mkIISR | 照合箇所 |
|---|---|---|---|
| 基本構成 | Z80 4 MHz、主RAM 64 KiB | 同基本構成を継承 | M: pc8001/pc8001mk2/pc8001mk2sr |
| 基本画面時刻 | 14.318181 MHz、896×260、可視640×200 | 同基本構成を継承 | M: pc8001 |
| 下位32 KiB | $31 bit1でRAM、bit0で$6000以上のROM選択 | 加えて$33 bit7でSR ROM、$71 bit0で8 KiB窓を切替 | M: flush_low_bank、各program map。C: update_n80_read |
| SR ROM窓 | 該当なし | $0000–5FFFはROM offset0、$6000–7FFFは$71 bit0=1でoffset$6000、0でoffset$8000 | M: pc8001mk2sr_map、C: update_n80_read |
| グラフィックRAM | 16 KiB、CPU窓$8000–BFFF | 48 KiB、CPU窓$8000–BFFFで3プレーンを選択 | M: gvram_map、C: read/write_data8w |
| プレーン選択 | $5CでVRAM、$5FでRAM | $5C/$5D/$5Eで各プレーン、$5FでRAM | M: 各I/O map、C: write_io8 |
| 描画ALU | 該当なし | $33 bit6、$34/$35で制御。ALU有効条件が通常プレーン選択より優先 | M: flush_gvram_access、alu_ctrl2_w。C: update_gvram_sel |
| 表示制御 | $31、$53の表示マスク | 加えて$33のテキスト/グラフィック・画面間優先順位 | M: 各screen_update、port33_w、I/O map |
| パレット | Mには設定可能パレットなしとの注記 | $54–5B、B/R/Gの3ビットで色指定 | M: screen_update、pc8001mk2sr_io |
| フォント | 既存2 KiBフォント | 8 KiBのCG領域へ3ファイルを配置 | M: ROM定義 |
| SR音源 | 該当なし | YM2203 4 MHz、$44/$45、割込はINT4、$33 bit1にマスク | M: pc8001mk2sr、port33_w、int4_irq_w |
| 拡張RAM制御 | PC-8011/8012との機種別関係は要確認 | $E2 bit0/4の読書き制御。既存PC-8012の4バンク選択とは異なる | M: pc8001mk2sr_io、flush_low_bank |
| 本体割り込み | UART受信・VRTC・600 Hz等の制御を調査対象に含める | 加えて音源割込 | M: IRQ section、$E4/$E6、pc8001 |
| ディスク | 参照構成はPC80S31を継承、$FC–FF | 同じ構成を継承 | M: pc8001、I/O map。#3374で各モードの実ROM試験を行う |

既存の `PORT@` / `PORT!` は$30–3F、$40–4Fをまとめて扱う。
新機種では$31/$32/$33や$44/$45が別装置なので、機種別デコードを先に分離する必要がある。
現行の拡張RAMによる下位128ページの復元方式も、本体側ROM切替と競合しない構成にする。
ディスク装置は参照構成が共通でも、対応を実測したことにはならない。

## 未解決事項と次の確認

| 項目 | 確認した根拠・問題 | 次の作業 |
|---|---|---|
| SRリセット時の$31 | Mのmachine_resetは$00。Cのresetは$01 | 実機マニュアル等で値とモード依存を確認。どちらかを推測で選ばない |
| ROM下RAMへの書込み | Mの下位マップとCのupdate_n80_writeで保護・切替の扱いを照合する必要あり | RAMモードと拡張RAM読書き制御を仕様表として確定 |
| mkII表示モード・色 | M冒頭にmkII GVRAM実装のTODO、SR側にもモード選択が推測との注記あり | マニュアルの表示モードとI/Oビット表を取得し、Cと照合 |
| フォント選択 | Mはひらがな選択で診断メッセージを出す。ROM配置だけでは選択仕様を確定できない | 文字コード・モード・$33 bit4の対応を資料で確認 |
| WAITとDMA | mkIIの標準M1待ち・追加読み出し待ちはNECマニュアル12-3で確定。表示中VRAM待ちとDMA位相は別条件 | 初代の固定1T読込みモデルを流用せず、採用方針を決めて検証 |
| 音源の外部ポート | MはOPNのA/B入力を仮に$FFへ固定との注記 | キー・ジョイスティック等との接続を確認 |
| 電源投入と温リセット | 参照実装のreset値だけではRAM・VRAM・装置保持仕様は確定しない | リセット時の保持範囲と初期値を一次資料で確認 |

特に$31初期値、ROM下RAMへの書込み、表示モードとWAITには採用方針の判断が必要。
#3387でレモンが暫定参照モデルの採用を承認した。以下の方針で工程1へ進む。
GitHub以外の資料へのアクセスは、利用者からセッション内の許可を受領した。
リポジトリ内の配布用Sigmaを使用できたため、外部Sigmaの実行は不要だった。

## 採用方針（#3387で承認）

NEC資料で確定した機能を優先する。補足する動作モデルは上記リビジョンのCSCPの
観測可能な挙動を基準とし、MAMEとの差分を仕様表に明記する。
CSCPのソースをコピー・翻訳せず、Forthで独立実装する。

工程1は構成・ROMローダー・メモリ/I/O/リセットの切替基盤を対象とする。
mkII/SRの表示と装置がそろうまでは、新機種を指定して通常起動すると明示エラーにする。
ROMをロードできることと本体全体が動くことを区別する。

| 判断項目 | 採用値・方式 | 検証する工程 |
|---|---|---|
| SRリセット$31 | CSCPモデルの$01。MAMEの$00と異なることを保持 | 工程3で実ROMの起動・モード切替とI/Oログ |
| $32/$33/$71 | $32=$98、$33はSRモードで$80、それ以外$00、$71は読出しラッチ$FF（bit0=1） | 工程3のリセットとROM窓試験 |
| 下位RAMの読出し | $31 RAMモードまたは$E2読出し許可でRAM、それ以外は選択ROM | 工程2/3の全組合せ・境界試験 |
| 下位RAMの書込み | $31 RAMモードまたは$E2書込み許可でRAM、それ以外は抑止 | 工程2/3の読書き独立・保護試験 |
| mkII標準WAIT | NEC資料に従いM1に1T、追加read WAITは別設定 | 工程2のCPUサイクル試験 |
| SRタイミング | CSCPの対象モードの挙動を表として固定する。実機波形との同一性を完了条件にしない | 工程3で採用表を作成、工程4で描画・音源の実時間測定 |

ALUの演算表と音源外部ポートの値は、対象工程の実装前に同じ手順で根拠と採用値を固定する。
音源方式・外部依存、漢字オプション、検証ソフトの選定は各対象工程でレモンへ確認する。

CLIの機種指定は `--model 8001|8001mk2|8001mk2sr`、BASICモードは
`--mode n|n80|n80sr` とする。指定を省いた場合は、初代=n、mkII=n80、SR=n80sr。
従来の `--basic 101|102|110` は初代のROM版選択として維持し、
mkII/SRと明示併用した場合は引数エラーとする。

## 初代の基準試験

PowerShellから実行。今回の基準に使用したSigmaは0.15.3。

```powershell
.\scripts\check-mk2-sr-roms.ps1 | ConvertTo-Json
.\scripts\test.ps1 -SigmaPath '.\build\installer-585fab14064d4a7883c4817ebe3f522b\release\sigma.exe' -Window
```

Sigmaは `--version` の実行結果で版を確認した。リポジトリ内の既存ファイルを使用し、
新しいビルド・パッケージ作成・インストールはしていない。

- Sigma 0.15.3: 全体試験成功、プロセス終了コード0。
- CPU 74、core 19、video 34、keyboard 11、sound 70、tape 56、tape-rom 11、
  WAV 602、wav-rom 8、expansion 71、disk 1346、disk-menu 63、wait 43、
  RTC基本52/実ROM込み59、DMA 90、host 25、integration 20、app 59、disk-rom 17。
- 実ウィンドウ: 180ゲストフレーム、paint-wait成功、181/181描画完了、
  PCM underrun 0、音声標本破棄0。
- ディスクメニュー: 2ゲストフレーム、8/8描画完了、スモーク試験成功。
- ログ: `.work/mk2-sr-baseline-0153.log`。
- 先行してSigma 0.15.2でもウィンドウなしの全体試験が成功。
  ログ: `.work/mk2-sr-baseline.log`。最終基準は0.15.3とする。

この試験は初代向け。mkII/SRの起動、実機比較、音の聴取、利用者の手動キー操作を
今回実施したという意味ではない。

## 性能測定の手順

今後の測定では同一Sigma・同一ROM・同一設定を記録し、以下を別々に取得する。
計測コードと3回分の結果は [初代の基準試験と性能測定](performance-baseline.md) に記録した。

1. ヘッドレスで120フレーム起動後、300フレーム分のFRAMEとRENDERの時間を
   それぞれUTIMEで計測する。FRAMEはCPUだけでなくDMA・WAIT・各装置も含むと明記する。
2. FRAME内の音源同期時間を別計測し、総FRAME時間から重複して加算しない。
   音源バッファはホスト同様に各フレーム消費する。標本数・破棄数を併記する。
3. 無ペース制御の測定を3回行い、各回と中央値を記録する。
   実時間達成率は300×FRAME-T/4,000,000秒と実測時間で比較する。
4. 実ウィンドウでは通常のペース制御を使用し、描画完了・PCMキュー・underrun・
   標本破棄を `tests/window.fs` の方式で記録する。待ち時間を含む壁時計時間と、
   処理区間の時間を区別する。
5. 新機種では同じ初期化条件のほか、代表的なグラフィックとFM/PSG同時発音で測る。
   初代の起動画面だけの結果をSRの性能予測として使わない。
