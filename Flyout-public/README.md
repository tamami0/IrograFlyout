# Flyout

Windows 標準の音量表示を置き換える、小さなメディアフライアウトです（WinUI 3）。

## 機能

- 音量の表示と調整、ミュート
- 再生中の曲のカバー画像、タイトル、アーティスト、再生ソースの表示
- 再生 / 一時停止、曲送り、シャッフル、リピート
- カバー画像のクリックで再生ソースのウィンドウを前面に表示
- コンパクト表示、ライト / ダークテーマ
- 曲が変わった時の表示のオン / オフ（デフォルトはオフ）

設定はトレイアイコンから開きます。

## 動作環境

Windows 10 バージョン 2004 以降（x64）

## インストール

[Releases](../../releases) から `Flyout-Setup-x.y.z.exe` をダウンロードして実行してください。

## ビルド

[.NET 10 SDK](https://dotnet.microsoft.com/download) が必要です。

```
run.bat
```

インストーラーを作る場合は [Inno Setup 6](https://jrsoftware.org/isinfo.php) も入れて、次を実行します。

```
build-installer.bat
```

`dist` フォルダに出力されます。

## 使用ライブラリ

- [Windows App SDK](https://github.com/microsoft/WindowsAppSDK)
- [NAudio](https://github.com/naudio/NAudio)

## ライセンス

[MIT License](LICENSE)
