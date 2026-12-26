# MediaFlyout

Windows 標準の音量表示を置き換える、小さなメディアフライアウトです。

## できること

- 音量の調整とミュート
- 再生中の曲（カバー画像・タイトル・アーティスト・再生元）の表示
- 再生 / 一時停止、曲送り、シャッフル、リピート
- カバー画像クリックで再生元のウィンドウを表示
- コンパクト表示、ライト / ダークテーマ

## 使い方

[Releases](../../releases) からインストーラーをダウンロードして実行するだけです。
音量キーやメディアキーを押すと表示されます。設定と終了はトレイアイコンから。

対応環境: Windows 10 バージョン 2004 以降（x64）

## ビルド

[.NET 10 SDK](https://dotnet.microsoft.com/download) を入れて `run.bat` を実行します。
インストーラーの作成には [Inno Setup 6](https://jrsoftware.org/isinfo.php) も入れて `build-installer.bat` を実行します。

## ライセンス

[MIT License](LICENSE)

使用ライブラリ: [Windows App SDK](https://github.com/microsoft/WindowsAppSDK)、[NAudio](https://github.com/naudio/NAudio)
