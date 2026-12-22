# バージョン更新時の確認

アプリのバージョンの入力元はリポジトリ直下の `VERSION` です。形式は `MAJOR.MINOR.PATCH` とします。

## 更新するファイル

| ファイル | 更新内容 |
|---|---|
| `VERSION` | アプリのバージョン番号を更新する |
| `README.md`、`docs/build.md` など | アプリの具体的なバージョンを例示している箇所があれば更新する。Sigma 自体のバージョンと混同しない |

`src/app.fs` は読み込み時に `VERSION` を参照します。`scripts/build-release.ps1` と `scripts/build-installer.ps1` も同じファイルを読み、Inno Setup の `AppVersion` と出力名へ渡すため、通常は番号を別に書き換える必要はありません。

## 作り直して確認するもの

- SAVESYS の `PC8001emu.exe`。保存した辞書にアプリのバージョンが入るため、`VERSION` だけを差し替えて済ませない。
- 配布フォルダー内の `VERSION` と Forth ソース。
- Inno Setup のインストーラー。
- `PC8001emu.exe --app-version` と `sigma.exe pc8001.fs --app-version` が同じ番号を返すこと。
- `--help`、ROM なしでの使用法表示、ROM を指定した起動、必要な回帰試験。
- SR用SigmaのYM2203/ymfm APIの有無を確認し、APIがある場合のSRソース起動・保存アプリ起動と、API不足時の案内を検査する。
- 公開する生成物では `-Sign` により実行ファイル・インストーラー・アンインストーラーを署名し、タイムスタンプを確認すること。
- 署名ビルドにはSigma 0.15.3以降を使用し、ビルドに使ったruntimeの版と保存アプリの署名後の起動を確認すること。PC8001emuの版番号とは別に記録する。

Sigma 0.15.2 は単独の `--version` を保存アプリより先に処理し、Sigma の版番号を表示します。PC8001emu の番号には `--app-version` を使います。SAVESYS が作る PE の版情報は、このスクリプトでは別途生成していません。

コミット・タグ・プッシュ・公開は、利用者の指示と現在の Git の状態を確認して行います。
