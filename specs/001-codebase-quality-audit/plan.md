# Implementation Plan: コードベース品質改善

**Branch**: `001-codebase-quality-audit` | **Date**: 2026-02-15 | **Spec**: [spec.md](spec.md)
**Input**: Feature specification from `/specs/001-codebase-quality-audit/spec.md`

## Summary

MediSignVerifier のコードベースを包括的に分析し、論理矛盾（タイムスタンプ検証の条件式、証明書フォールバック検索）、Null 安全性の欠如（5箇所の検証器）、リソースリーク（XmlTextReader、イベントハンドラ）、CLI ツールの堅牢性不足、レポーターの空 catch 文、未使用コードを修正する。全修正に対するユニットテストを追加し、既存テストとの整合性を確認する。

## Technical Context

**Language/Version**: C# / .NET Standard 2.1 + .NET Framework 4.6.2
**Primary Dependencies**: BouncyCastle.NetCore 1.9.0, NLog 5.1.1, System.Text.Json 8.0.5, CommandLineParser 2.9.1
**Storage**: N/A（ファイルベースのXML入力のみ）
**Testing**: NUnit 4.0.1 + Moq 4.20.70 (net6.0, net48, net462)
**Target Platform**: Windows / Linux (.NET Standard 2.1 互換環境)
**Project Type**: ライブラリ + CLI ツール
**Performance Goals**: 既存動作のパフォーマンスを劣化させない（バグ修正のみ）
**Constraints**: 全ターゲットフレームワークでビルド・テスト成功、公開 API の破壊的変更なし
**Scale/Scope**: ライブラリ 18ファイル修正、CLI 3ファイル修正、テスト 3ファイル以上新規作成

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| 原則 | ステータス | 根拠 |
|------|-----------|------|
| I. ライブラリファースト | ✅ PASS | 検証ロジックの修正は MediSignVerifier 内、CLI 修正は EPDVerifyCmd 内で完結。公開 API の破壊的変更なし（[Obsolete] による非推奨化のみ） |
| II. パイプライン検証アーキテクチャ | ✅ PASS | IVerifier/IStructureVerifier のインターフェース契約を変更しない。Fail-Fast 原則を強化（null ガード追加）。VerifiedEvent の動作を維持 |
| III. マルチフレームワーク互換性 | ✅ PASS | 全修正は netstandard2.1 と net462 の両方で互換。using 文、null 合体演算子、string.Equals() はすべて両フレームワークで利用可能 |
| IV. 外部標準規格への実用的準拠 | ✅ PASS | タイムスタンプ検証の条件修正は RFC 3161 準拠を強化。XAdES 構造検証の null チェック追加は準拠性を損なわない |
| V. 検証とレポートの分離 | ✅ PASS | 検証器の修正は Verifiers/ 内、レポーターの修正は Reports/ 内で完結。責務の境界を越えない |
| VI. 日本語ローカライゼーション | ✅ PASS | 新規エラーメッセージは日本語で記述。XML ドキュメントコメントも日本語 |
| VII. テストとビルド品質 | ✅ PASS | 全修正にユニットテストを追加。NUnit 4 + Moq を使用。テストデータはエンベデッドリソースまたは Moq で提供 |

**GATE 結果: 全原則 PASS — Phase 0 に進行可能**

## Project Structure

### Documentation (this feature)

```text
specs/001-codebase-quality-audit/
├── plan.md              # This file
├── spec.md              # Feature specification
├── research.md          # Phase 0: 調査結果
├── data-model.md        # Phase 1: データモデル変更
├── quickstart.md        # Phase 1: 変更対象ファイル一覧
├── checklists/
│   └── requirements.md  # Spec quality checklist
└── tasks.md             # Phase 2 output (/speckit.tasks)
```

### Source Code (repository root)

```text
src/
├── MediSignVerifier/                    # ライブラリ本体
│   ├── SignatureVerifier.cs             # P2: イベントハンドラ try-finally
│   ├── ISigningCertificateValidationData.cs  # P3: [Obsolete] 付与
│   ├── ReportConfig.cs                  # P3: コメント追記
│   ├── Data/
│   │   ├── TimeStampDataExtensions.cs   # P1: null ガード追加
│   │   └── XAdES/
│   │       └── SigningCertificateValidationData.cs  # P1: SerialNumber 追加
│   ├── Verifiers/
│   │   ├── SignatureTimeStampVerifier.cs # P1: 条件式検証・修正
│   │   ├── ArchiveTimeStampVerifier.cs  # P1: 条件式検証・修正
│   │   ├── SigningCertificateVerifier.cs # P1: null チェック追加
│   │   ├── SignatureValueVerifier.cs    # P1: null チェック追加
│   │   ├── ReferenceVerifier.cs         # P1: 空参照チェック追加
│   │   └── StructureVerifiers/
│   │       ├── XmlSchemaVerifier.cs     # P2: using 文追加
│   │       └── XAdESStructureVerifier.cs # P1: null チェック追加
│   └── Reports/
│       ├── ReferenceReport.cs           # P2: 文字列比較修正
│       ├── TimeStampReport.cs           # P2: 文字列比較修正
│       └── Reporters/
│           ├── ArchiveTimeStampReporter.cs  # P2: catch 文改善
│           └── SignatureTimeStampReporter.cs # P2: catch 文改善
├── EPDVerifyCmd/                        # CLI ツール
│   ├── Options.cs                       # P2: null 安全性
│   ├── Runner.cs                        # P2: null 安全性
│   └── Program.cs                       # P2: ヘルプテキスト表示
└── MediSignVerifierTests/               # テストプロジェクト
    └── (新規テストファイル)              # P1/P3: テスト追加
```

**Structure Decision**: 既存のプロジェクト構造を維持。新規ファイルはテストプロジェクト内にのみ追加。

## Complexity Tracking

> Constitution Check は全原則 PASS のため、このセクションは該当なし。
