# Compressed Parameters

同期Int/Floatパラメーターを最大値に合わせて圧縮するMA Parameters

## Install

### VCC用インストーラーunitypackageによる方法（おすすめ）

https://github.com/Narazaka/CompressedIntParameters/releases/latest から `net.narazaka.vrchat.compressed-int-parameters-installer.zip` をダウンロードして解凍し、対象のプロジェクトにインポートする。

### VCCによる方法

0. https://modular-avatar.nadena.dev/ja から「ダウンロード（VCC経由）」ボタンを押してリポジトリをVCCにインストールします。
1. https://vpm.narazaka.net/ から「Add to VCC」ボタンを押してリポジトリをVCCにインストールします。
2. VCCでSettings→Packages→Installed Repositoriesの一覧中で「Narazaka VPM Listing」にチェックが付いていることを確認します。
3. アバタープロジェクトの「Manage Project」から「Compressed Int Parameters」をインストールします。

## Usage

`Compressed Parameters` をAdd Componentし、`MA Parameters` と同じように使用します。

VRChat SDK 3.10.6以降かつModular Avatar 1.19.0以降では、以下の場合にSDK標準のビット数指定で同期します（変換用のアニメーターレイヤーを生成しません）。

- Int: 最大値が2以上
- Float: 範囲が[-1,1]か[0,1]で、段階が3, 7, 15, 31, 63, 127のいずれか

それ以外の場合はboolパラメーターに分割して同期します。

## Changelog

- 1.2.0-beta.0
  - VRChat SDK 3.10.6以降かつModular Avatar 1.19.0以降で、SDK標準のビット数指定による同期に対応
  - Floatの段階の初期値を16から15に変更
- 1.1.1
  - 非アクティブなコンポーネントが処理されない問題を修正
- 1.1.0
  - float対応し、パッケージ・コンポーネント名をCompressed Parametersに変更。
- 1.1.0-beta.5
  - ParameterProviderをfloat対応に修正
- 1.1.0-beta.4
  - Smoothing機能を削除（AAPの制約上妥当な実装ができないため）
- 1.1.0-beta.3
  - (beta breaking) floatの段階をbitごと固定ではなく任意調整可能に
- 1.1.0-beta.2
  - AAPMA連携 (Smoothing) 対応
- 1.1.0-beta.1
  - ">=MA 1.13.0"
- 1.1.0-beta.0
  - float対応
- 1.0.0
  - `CompressedParameterConfig.From(ParameterConfig parameter, int maxValue)` APIを追加
- 0.1.5
  - Changelogを追加
- 0.1.4
  - Avatar Menu Creator for MA と同じオブジェクトに付けた時に正しく動作しない問題を修正
- 0.1.3
  - IsLocalパラメーターが元から無い場合にエラーになる問題を修正
- 0.1.2
  - Avatar Optimizer対応
  - リモートで不要な動作をしないように
- 0.1.1
  - Plugin名を指定
- 0.1.0
  - リリース

## License

[Zlib License](LICENSE.txt)
