<!--
Sync Impact Report
- Version change: N/A → 1.0.0 (initial creation)
- Added principles:
  1. ライブラリファースト (Library-First)
  2. パイプライン検証アーキテクチャ (Pipeline Verification Architecture)
  3. マルチフレームワーク互換性 (Multi-Framework Compatibility)
  4. 外部標準規格への実用的準拠 (Practical Standards Compliance)
  5. 検証とレポートの分離 (Separation of Verification and Reporting)
  6. 日本語ローカライゼーション (Japanese Localization)
  7. テストとビルド品質 (Test and Build Quality)
- Added sections:
  - Core Principles (7 principles)
  - Technology Constraints
  - Development Workflow
  - Governance
- Templates requiring updates:
  - .specify/templates/plan-template.md ⚠ pending (Constitution Check section needs project-specific gates)
  - .specify/templates/spec-template.md ✅ compatible (no changes needed)
  - .specify/templates/tasks-template.md ✅ compatible (no changes needed)
- Follow-up TODOs: None
-->
# MediSignVerifier Constitution

## Core Principles

### I. ライブラリファースト (Library-First)

MediSignVerifier は NuGet パッケージ (`SignatureVerifier`) として配布されるライブラリである。

- すべての署名検証ロジックは `MediSignVerifier` プロジェクト内に実装しなければならない (MUST)
- CLI ツール (`EPDVerifyCmd`) はライブラリの薄いラッパーとして機能し、検証ロジックを含んではならない (MUST NOT)
- 公開 API (`SignatureVerifier`, `SignedDocumentXml`, `SignatureReporter`, `SummarySignatureReportBuilder`) の破壊的変更は、バージョン番号のメジャー更新を伴わなければならない (MUST)
- ライブラリは外部依存を最小限に保ち、独立してテスト可能でなければならない (MUST)

### II. パイプライン検証アーキテクチャ (Pipeline Verification Architecture)

検証処理は `IVerifier` インターフェースによるストラテジーパターンのパイプラインとして実装する。

- 新しい検証ステップは `IVerifier` を実装しなければならない (MUST)
- 構造検証は `IStructureVerifier` を実装し、`AggregateStructureVerifier` で集約する (MUST)
- パイプラインは構造検証の失敗時に早期終了しなければならない (MUST) — Fail-Fast 原則
- 各検証器は `VerifiedEvent` を通じて進捗を通知しなければならない (MUST)
- `ISignedDocument` の実装は `CreateStructureVerifier()` ファクトリメソッドで文書型固有の構造検証器を提供する (MUST)

### III. マルチフレームワーク互換性 (Multi-Framework Compatibility)

ライブラリは `netstandard2.1` と `net462` の両方をターゲットとする。

- すべてのコードは両ターゲットフレームワークでコンパイル可能でなければならない (MUST)
- フレームワーク固有の機能は条件付きコンパイル (`Condition` 属性) で処理する (MUST)
- `netstandard2.1` は WarningLevel 5、`net462` は WarningLevel 4 を維持する (MUST)
- テストは `net6.0` と `net48` の両方で実行し、フレームワーク間の動作差異がないことを確認する (SHOULD)

### IV. 外部標準規格への実用的準拠 (Practical Standards Compliance)

日本の電子処方箋で使用される範囲の外部標準規格に準拠する。

- XAdES (BES, T, XL, A) の検証は、電子処方箋データで使用されるプロファイルに準拠する (MUST)
- RFC 3161 タイムスタンプトークンの検証は仕様に従う (MUST)
- HPKI 証明書検証はオプション機能として `VerificationConfig.HPKIValidationEnabled` で制御する (MUST)
- XSD スキーマは `Resources/` にエンベデッドリソースとして管理する (MUST)
- フルスペック実装は不要だが、サポート範囲外の入力に対して `INDETERMINATE` を返す (SHOULD)

### V. 検証とレポートの分離 (Separation of Verification and Reporting)

検証ロジックとレポート生成は厳密に分離する。

- `Verifiers/` 配下の検証器は `VerificationResult` のみを生成し、レポート形式を知らない (MUST)
- `Reports/` 配下のレポーターは検証ロジックを含まず、結果の変換のみを行う (MUST)
- 各検証器に対応する専用レポーター (`Reports/Reporters/`) が存在する (MUST)
- JSON レポートのシリアライゼーションは `Reports/Serialization/` に集約する (MUST)
- サマリーレポートは `SummarySignatureReportBuilder` の抽象ビルダーパターンで生成する (MUST)

### VI. 日本語ローカライゼーション (Japanese Localization)

ユーザー向け出力はすべて日本語で提供する。

- XML ドキュメントコメント (`///`) は日本語で記述する (MUST)
- コード内コメントは日本語で記述する (MUST)
- 検証結果のレポート出力 (JSON) のキーは日本語を使用する (MUST)
- コード識別子（クラス名、メソッド名、変数名）は英語を使用する (MUST)
- 各検証器の `Name` 定数は日本語でセマンティックな名前を持つ (MUST)
- JSON シリアライゼーション時に日本語が Unicode エスケープされないようにする (MUST)

### VII. テストとビルド品質 (Test and Build Quality)

テストの作成を推奨し、ビルド品質を維持する。

- 新機能にはユニットテストの作成を推奨する (SHOULD)。TDD（テスト先行開発）は強制しない
- テストデータはエンベデッドリソース (`Properties/Resources*.resx`) として管理し、外部ファイル依存を避ける (MUST)
- テストは NUnit 4 フレームワークを使用し、モックには Moq を使用する (MUST)
- ビルドはすべてのターゲットフレームワークで成功しなければならない (MUST)
- `dotnet build src/MediSignVerifier.sln` がエラーなしで完了すること (MUST)
- `dotnet test src/MediSignVerifier.sln` が全テストパスで完了すること (MUST)

## Technology Constraints

### 技術スタック

- **暗号操作**: BouncyCastle.NetCore を使用する (MUST)。BouncyCastle のクラスは直接変更せず、`Data/BouncyCastle/` および `Verifiers/BouncyCastle/` に拡張メソッドで適応する (MUST)
- **ログ**: NLog を使用する (MUST)
- **JSON シリアライゼーション**: System.Text.Json を使用する (MUST)
- **CLI 引数解析**: CommandLineParser を使用する (EPDVerifyCmd のみ)
- **DI コンテナ**: Microsoft.Extensions.DependencyInjection を使用する (EPDVerifyCmd のみ)

### コードスタイル

- `src/.editorconfig` の規約に従う (MUST): タブインデント (幅4)、UTF-8 with BOM
- `System` 名前空間の using ディレクティブを先頭に配置する (MUST)
- XML ドキュメント自動生成 (`GenerateDocumentationFile`) を有効に保つ (MUST)

## Development Workflow

### ビルドとテスト

- PR マージ前にすべてのターゲットフレームワークでビルドとテストが成功すること (MUST)
- Release ビルド (`-c Release`) は NuGet パッケージを自動生成する
- テストプロジェクトは `net6.0`、`net48`、`net462` の3フレームワークで実行する

### バージョニング

- `MAJOR.MINOR.PATCH` 形式に従う (MUST)
- 公開 API の破壊的変更: MAJOR バージョンを更新する (MUST)
- 新機能追加: MINOR バージョンを更新する (SHOULD)
- バグ修正・軽微な変更: PATCH バージョンを更新する (SHOULD)
- バージョンは `MediSignVerifier.csproj` の `<Version>` 要素で管理する

### CI/CD

- 将来的に CI/CD パイプラインを導入する際は、以下を自動化する (SHOULD):
  - 全ターゲットフレームワークでのビルド検証
  - 全ターゲットフレームワークでのテスト実行
  - Release ビルド時の NuGet パッケージ生成
- CI/CD 設定ファイルはリポジトリルートに配置する (SHOULD)

## Governance

- この Constitution はプロジェクトの開発規約として最優先される
- 原則の変更は、変更理由の文書化と影響範囲の評価を伴わなければならない (MUST)
- Constitution のバージョニングはセマンティックバージョニングに従う:
  - MAJOR: 原則の削除・再定義（後方互換性のない変更）
  - MINOR: 新しい原則・セクションの追加、既存原則の実質的拡張
  - PATCH: 文言の明確化、タイプ修正、非意味的な改善
- 開発ガイダンスの詳細は `CLAUDE.md` を参照する

**Version**: 1.0.0 | **Ratified**: 2026-02-15 | **Last Amended**: 2026-02-15
