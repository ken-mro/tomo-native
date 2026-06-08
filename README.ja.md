# tomo-native

[English](README.md) · **日本語**

ポモドーロタイマー Web アプリ [tomo](../tomo)（React/TS）を **.NET MAUI** でネイティブ移植したものです。
おなじみのトマトのマスコット、ドリフトしないタイマー、作業／休憩のテーマ配色、アラーム音、
カスタム音アップロード、ローカル通知、デイリー統計、4 言語対応はそのままに、
**Android・iOS・Mac Catalyst** でネイティブに動作します。

Web アプリの操作感も引き継いでいます。**ドラッグで調整できるリング**（一時停止中にリングを
ダイヤルのように回す）、コンパクトな**横向きレイアウト**、そして**どこでもタップ**でのアラーム停止です。

## ステータス

- ✅ Android — ビルド・実機相当で動作確認済み（タイマー、完了／サイクル、アラーム音、通知、
  設定の永続化、ライト／ダークテーマ、言語のライブ切り替え、ドラッグ調整リング、横向きの
  レイアウト再構成、タップで止めるアラーム）。
- ✅ Mac Catalyst — ビルド・起動可能。
- ✅ iOS — ビルドし、シミュレーターで動作（縦向きは確認済み。横向きやタッチをシミュレーターで
  自動操作するには macOS のアクセシビリティ権限が必要）。

## 機能

- **ドリフトしないタイマー** — 作業／小休憩／長休憩、自動開始オプション、デイリーのポモドーロ
  カウントと長休憩サイクルのドット表示。
- **ドラッグ調整リング** — 一時停止中、リングをダイヤルのように回して時間を設定。1 周＝60 分、
  分単位にスナップ、1〜180 分の範囲。
- **横向きレイアウト** — 横長の短い画面ではカードが 2 カラムに再構成され（左にリング、右にタブ・
  バナー・操作系）、スクロールなしで収まります。
- **アラーム** — インターバル終了時にバナーが点滅。**カードのどこかをタップ**すると止まります
  （「画面をタップすると点滅が止まります」）。Web アプリと同じ挙動です。
- **サウンド** — 内蔵アラーム音 4 種、作業中のチクタク音（任意）、音量、カスタム音アップロード。
- **テーマ** — ライト／ダーク、作業＝トマト／休憩＝リーフのアクセント配色。
- **多言語** — English／日本語／中文／Español を再起動なしでライブ切り替え。

## アーキテクチャ

フレームワーク非依存のコアを持つ MVVM。タイマーロジックは UI なしで単体テストできます。

```
Tomo.Core/            net10.0 クラスライブラリ（MAUI 非依存）
  Models/             Mode, Settings, Stats, SoundOption, IntervalEnd
  Services/           IClock, ITimerTicker, IPreferencesStore,
                      ITimerEngine + TimerEngine  ← ドリフトしない状態機械
Tomo.Core.Tests/      タイマーエンジンの xUnit テスト
Tomo（アプリ）/
  Services/           PreferencesStore, ThemeService, AudioService,
                      NotificationService, AlarmCoordinator, CustomSoundStore,
                      DispatcherTimerTicker, Localization/*
  ViewModels/         MainViewModel, SettingsViewModel
  Views/              MainPage, SettingsPage, Controls/RingDrawable
  Resources/          フォント（Fredoka, Quicksand）、Raw（アラーム WAV）、Styles
```

設計のポイント:
- **ドリフトしないタイマー**（`TimerEngine`）: 残り時間は常に絶対的な終了タイムスタンプから算出し、
  積算しません。`useTimer.ts` の忠実な移植です。
- **テーマ**: `ThemeService` がリソースディクショナリの色を実行時に差し替えます（ライト／ダークの
  パレット＋作業／休憩のモード別アクセント）。Web アプリの CSS 変数差し替えのネイティブ版で、
  すべて `DynamicResource` 経由で参照します。
- **リング**: 組み込みの `Microsoft.Maui.Graphics`（`GraphicsView`、SkiaSharp 不使用）で描画し、
  インタラクティブな**ダイヤル**も兼ねます。`MainPage.xaml.cs` がドラッグ角度を分に変換し、
  エンジンの `AdjustRemaining` を呼びます。
- **画面の向き**: `MainPage.xaml.cs` の `ApplyOrientation` がカードを縦向きとコンパクトな 2 カラムの
  横向きレイアウトの間で再構成します。判定は `DeviceDisplay.MainDisplayInfo` に基づきます。
- **オーディオ**: `Plugin.Maui.Audio` で内蔵のロイヤリティフリー WAV 4 種（元リポジトリの
  `gen-sounds.mjs` で生成）、プレビュー、チクタク音、カスタムアップロードを再生します。
- **バックグラウンド通知**: `Plugin.LocalNotification` がインターバル終了時刻に通知をスケジュール。
  バックグラウンドや画面オフでも確実に通知します。
- **多言語**: コード内の文字列テーブル（`Strings.cs`）＋ `LocalizationManager` のインデクサーと
  `{Translate}` マークアップ拡張。言語は再起動なしでライブ切り替えされます。

## ビルドと実行

.NET 10 SDK ＋ MAUI ワークロードが必要です。まず環境変数を設定します:

```bash
export DOTNET_ROOT="$HOME/.dotnet"; export PATH="$HOME/.dotnet:$PATH"
export JAVA_HOME="/opt/homebrew/opt/openjdk@17/libexec/openjdk.jdk/Contents/Home"
export ANDROID_HOME="$HOME/Library/Android/sdk"

dotnet test Tomo.Core.Tests/Tomo.Core.Tests.csproj          # 単体テストの実行

# Mac Catalyst（最速の内側ループ）:
dotnet build Tomo.csproj -t:Run -f net10.0-maccatalyst

# Android（先にエミュレーターを起動 — ウィンドウを滑らかにするためホスト GPU を使用）:
"$ANDROID_HOME/emulator/emulator" -avd maui-api36 -gpu host &
dotnet build Tomo.csproj -t:Run -f net10.0-android

# iOS（シミュレーターを起動してビルド — 下の起動メモを参照）:
dotnet build Tomo.csproj -f net10.0-ios
```

### トラブルシューティング

- **Android のデプロイが古い**: 起動時に *"No assemblies found … Fast Deployment"* で
  クラッシュする、または変更が反映されない場合は、`adb uninstall dev.tomo.app` してから
  リビルドします。APK を直接インストールせず、必ず `dotnet build -t:Run` でデプロイします。
- **エミュレーターのウィンドウがカクつく／表示が乱れる**: エミュレーターを `-gpu host`
  （ハードウェア／Metal）で起動します。ソフトウェアレンダラー（`swiftshader`）は macOS では
  壊れて見えます。アプリではなくエミュレーター側の問題です。
- **iOS の起動が `-t:Run`（mlaunch）でハングする**: `-t:Run` なしでビルドし、直接
  インストール／起動します —
  `xcrun simctl install booted <…/bin/Debug/net10.0-ios/iossimulator-*/Tomo.app>` のあと
  `xcrun simctl launch booted dev.tomo.app`。
- **クリーンビルドでの Android 起動クラッシュ**（`requires … Theme.MaterialComponents`）:
  修正は `Platforms/Android/Resources/values/styles.xml` にあります（Shell のボトムナビ
  スタイルを MaterialComponents に再ペアレントする）。削除しないでください。

## スキル

このリポジトリには Claude Code のスキル **`.claude/skills/dotnet-maui/`** が同梱されており、
MAUI の環境構築、スキャフォールディング、ビルド／実行、MVVM のベストプラクティスをカバーします。
Claude Code でリポジトリを開けば自動的に利用でき、個別インストールは不要です。プロジェクト固有の
コマンドや注意点は [`CLAUDE.md`](CLAUDE.md) にあります。

## 未移植（Web アプリから保留中）

ピクチャーインピクチャー／フローティングのミニウィンドウと、全画面アラームビュー。

## ライセンス

[MIT](LICENSE)。
