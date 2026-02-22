# Quickstart: コードベース品質改善

**Date**: 2026-02-15
**Feature**: 001-codebase-quality-audit

## 前提条件

- .NET SDK 6.0 以上
- .NET Framework 4.6.2 / 4.8 Developer Pack
- Visual Studio 2022 または `dotnet` CLI

## ビルドとテスト

```bash
# 全フレームワークでビルド
dotnet build src/MediSignVerifier.sln

# 全テスト実行
dotnet test src/MediSignVerifier.sln

# 特定テスト実行（例: タイムスタンプ検証テスト）
dotnet test src/MediSignVerifierTests/MediSignVerifier.Tests.csproj --filter "FullyQualifiedName~TimeStamp"
```

## 変更対象ファイル一覧

### P1: 論理矛盾修正
| ファイル | 変更内容 |
|---------|---------|
| `src/MediSignVerifier/Verifiers/SignatureTimeStampVerifier.cs` | L122 条件式の検証・修正 |
| `src/MediSignVerifier/Verifiers/ArchiveTimeStampVerifier.cs` | L104 同上 |
| `src/MediSignVerifier/Data/XAdES/SigningCertificateValidationData.cs` | L69 SerialNumber 追加 |

### P1: Null 安全性
| ファイル | 変更内容 |
|---------|---------|
| `src/MediSignVerifier/Data/TimeStampDataExtensions.cs` | L10,15,20 null ガード追加 |
| `src/MediSignVerifier/Verifiers/SigningCertificateVerifier.cs` | L166 Certificate.Value null チェック |
| `src/MediSignVerifier/Verifiers/StructureVerifiers/XAdESStructureVerifier.cs` | L149 nodeProperties null チェック |
| `src/MediSignVerifier/Verifiers/SignatureValueVerifier.cs` | L97 TargetValue null チェック |
| `src/MediSignVerifier/Verifiers/ReferenceVerifier.cs` | L85 空参照データチェック |

### P2: リソース管理
| ファイル | 変更内容 |
|---------|---------|
| `src/MediSignVerifier/Verifiers/StructureVerifiers/XmlSchemaVerifier.cs` | L50-52,74 using 文追加 |
| `src/MediSignVerifier/SignatureVerifier.cs` | L57-62 try-finally 追加 |

### P2: CLI ツール
| ファイル | 変更内容 |
|---------|---------|
| `src/EPDVerifyCmd/Options.cs` | L37-38,51 null 安全性 |
| `src/EPDVerifyCmd/Runner.cs` | L31,96 null 安全性 |
| `src/EPDVerifyCmd/Program.cs` | L67-82 ヘルプテキスト表示 |

### P2: レポーター
| ファイル | 変更内容 |
|---------|---------|
| `src/MediSignVerifier/Reports/Reporters/ArchiveTimeStampReporter.cs` | L42-50 catch 文改善 |
| `src/MediSignVerifier/Reports/Reporters/SignatureTimeStampReporter.cs` | L38-46 catch 文改善 |
| `src/MediSignVerifier/Reports/ReferenceReport.cs` | L63-70 文字列比較修正 |
| `src/MediSignVerifier/Reports/TimeStampReport.cs` | L63-70 文字列比較修正 |

### P3: 未使用コード整理
| ファイル | 変更内容 |
|---------|---------|
| `src/MediSignVerifier/ISigningCertificateValidationData.cs` | Referenced に [Obsolete] 付与 |
| `src/MediSignVerifier/ReportConfig.cs` | 将来意図のコメント追記 |

### テスト追加
| ファイル | 新規/変更 |
|---------|---------|
| `src/MediSignVerifierTests/Verifiers/SignatureTimeStampVerifierTests.cs` | 新規 |
| `src/MediSignVerifierTests/Verifiers/ArchiveTimeStampVerifierTests.cs` | 新規 |
| `src/MediSignVerifierTests/Data/TimeStampDataExtensionsTests.cs` | 新規 |
