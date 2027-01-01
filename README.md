# NewsMetro

Windows 10 Mobile (1709 / Lumia 950) 向けの SmartNews 風 Metro ニュースリーダー UWP アプリです。

## 主な機能

- **マルチサイト RSS / Atom アグリゲーター（API キー不要・全 19 フィード）**
  - **トップ**: NHK 主要 / Yahoo! 主要
  - **クーポン**: クーポン・セール / コンビニお得 / グルメWatch
  - **社会・政治**: NHK 社会 / NHK 政治 / Yahoo! 国内
  - **国際**: NHK 国際 / Yahoo! 国際
  - **経済**: NHK 経済 / Yahoo! 経済
  - **テクノロジー**: ITmedia / GIGAZINE / Publickey / Yahoo! IT
  - **エンタメ**: Yahoo! エンタメ / Yahoo! スポーツ / NHK スポーツ
  - **保存済み**: ブックマークした記事一覧
- **アプリ内記事リーダー（ブラウザー不要）**: 本文と `og:image` を自動取得し、文字サイズ調整・再読込付きでネイティブ Metro UI 上でそのまま読めます。
- **サムネイル画像自動取得**: RSS に画像がない記事もバックグラウンドで `og:image` を取得してカード表示します。
- **Adaptive ライブタイル**: 画像付き記事を優先し、Medium（`peek`）/ Wide（左画像＋右見出し）/ Large（上画像＋下見出し）で最新 5 件をローテーション表示します。
- **カスタム RSS / Atom 追加・検索・ブックマーク**: 任意のフィード URL をチャンネル別に登録可能。
- **ブラウザー連携**: 必要時は Venetium（未導入時は既定ブラウザー）で元記事を開けます。

## 動作環境

- Windows 10 Mobile 1703 / 1709（`10.0.15063.0` 以降、ARM）
- 依存フレームワーク:
  - `Microsoft.NET.Native.Framework.1.7`
  - `Microsoft.NET.Native.Runtime.1.7`
  - `Microsoft.VCLibs.140.00`
