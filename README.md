# NewsMetro

Windows 10 Mobile (1709 / Lumia 950) 向けの SmartNews 風 Metro ニュースリーダー UWP アプリです。

![NewsMetro フィード画面](docs/feed.jpg)

![NewsMetro ライブタイル](docs/livetile.jpg)

## 主な機能

- **マルチサイト RSS / Atom アグリゲーター（API キー不要・全 19 フィード）**
  - **トップ**: NHK 主要 / Yahoo! 主要
  - **クーポン**: クーポン・セール / コンビニお得 / グルメWatch（記事内プロモコード自動検出・ワンタップコピー対応）
  - **社会・政治**: NHK 社会 / NHK 政治 / Yahoo! 国内
  - **国際**: NHK 国際 / Yahoo! 国際
  - **経済**: NHK 経済 / Yahoo! 経済
  - **テクノロジー**: ITmedia / GIGAZINE / Publickey / Yahoo! IT
  - **エンタメ**: Yahoo! エンタメ / Yahoo! スポーツ / NHK スポーツ
  - **保存済み**: ブックマークした記事一覧
- **左右スワイプでタブ切り替え**: チャンネル移動時に上部タブバーも自動で追従スクロール。
- **全面ヒーロー画像＋文字オーバーレイ**: 一覧カードと Adaptive ライブタイル（Medium / Wide / Large）の両方で大きな写真の上に媒体名・見出しをオーバーレイ表示。
- **アプリ内記事リーダー（ブラウザー不要）**: 本文と `og:image` を自動取得し、文字サイズ調整・再読込付きでネイティブ Metro UI 上でそのまま読めます。
- **カスタム RSS / Atom 追加・検索・ブックマーク・Venetium 連携**

## 動作環境

- Windows 10 Mobile 1703 / 1709（`10.0.15063.0` 以降、ARM）
- 依存フレームワーク:
  - `Microsoft.NET.Native.Framework.1.7`
  - `Microsoft.NET.Native.Runtime.1.7`
  - `Microsoft.VCLibs.140.00`
