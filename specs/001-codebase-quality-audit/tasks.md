# Tasks: コードベース品質改善

**Input**: Design documents from `/specs/001-codebase-quality-audit/`
**Prerequisites**: plan.md, spec.md, research.md, data-model.md, quickstart.md

**Tests**: テスト追加は FR-016 (MUST), FR-017 (MUST), FR-018〜FR-020 (SHOULD) で要求されている。各ユーザーストーリーの修正に対応するテストタスクを含む。

**Organization**: タスクはユーザーストーリー単位で構成し、独立して実装・テスト可能。

## Format: `[ID] [P?] [Story] Description`

- **[P]**: 他タスクと並列実行可能（異なるファイル、依存関係なし）
- **[Story]**: 所属ユーザーストーリー (US1〜US6)
- 各タスクに正確なファイルパスを含む

## Phase 1: Setup

**Purpose**: 現状の確認とベースラインの確立

- [x] T001 全フレームワークでビルドが成功することを確認: `dotnet build src/MediSignVerifier.sln`
- [x] T002 全既存テストがパスすることを確認: `dotnet test src/MediSignVerifier.sln`

---

## Phase 2: Foundational (前提作業)

**Purpose**: ユーザーストーリー実装の前提となる共通作業

該当なし。既存プロジェクト構造を維持し、新規ファイルはテストプロジェクト内にのみ追加するため、共通のインフラ作業は不要。

**Checkpoint**: Phase 1 のビルド・テスト成功を確認後、各ユーザーストーリーの実装に着手可能。

---

## Phase 3: User Story 1 - タイムスタンプ検証の論理矛盾修正 (Priority: P1) 🎯 MVP

**Goal**: SignatureTimeStampVerifier と ArchiveTimeStampVerifier の Token/MessageImprint 成功判定ロジックを検証・修正し、証明書フォールバック検索に SerialNumber 一致条件を追加する。

**Independent Test**: 4パターン（Tokenエラーのみ / MessageImprintエラーのみ / 両方 / なし）で正しい検証結果が返ることを確認する。

### テスト (US1)

- [x] T003 [US1] SignatureTimeStampVerifier の Token/MessageImprint 判定を検証する4パターンのユニットテストを作成: `src/MediSignVerifierTests/Verifiers/SignatureTimeStampVerifierTests.TokenMessageImprint.cs` (新規)
- [x] T004 [US1] ArchiveTimeStampVerifier の Token/MessageImprint 判定を検証する4パターンのユニットテストを作成: `src/MediSignVerifierTests/Verifiers/ArchiveTimeStampVerifierTests.TokenMessageImprint.cs` (新規)

### 実装 (US1)

- [x] T005 [US1] SignatureTimeStampVerifier の L122 条件式を検証し、テスト結果に基づき可読性向上リファクタリング実施（ロジックは正しかった）: `src/MediSignVerifier/Verifiers/SignatureTimeStampVerifier.cs`
- [x] T006 [US1] ArchiveTimeStampVerifier の L104 条件式を同様に検証・可読性向上リファクタリング実施: `src/MediSignVerifier/Verifiers/ArchiveTimeStampVerifier.cs`
- [x] T007 [US1] SigningCertificateValidationData のフォールバック検索 (L69) に SerialNumber 一致条件を追加。一致なしの場合は null を返す: `src/MediSignVerifier/Data/XAdES/SigningCertificateValidationData.cs`
- [x] T008 [US1] ビルドとテストを実行し US1 の全修正が正しいことを確認: `dotnet test src/MediSignVerifier.sln`

**Checkpoint**: タイムスタンプ検証の4パターンが正しく判定され、証明書フォールバック検索が SerialNumber も検証する。

---

## Phase 4: User Story 2 - Null参照による実行時エラーの防止 (Priority: P1)

**Goal**: 5箇所の検証器とデータ拡張メソッドに null ガード句を追加し、NullReferenceException を防止する。

**Independent Test**: null/空データを各検証器に入力し、例外ではなく適切なステータスが返ることを確認する。

### テスト (US2)

- [x] T009 [US2] TimeStampDataExtensions の null 入力テストを作成（IsEqualsTimeStampHash, IsEqualsMessageDigest, IsEqualsCertificateHash の3メソッド × null パターン）: `src/MediSignVerifierTests/Data/TimeStampDataExtensionsTests.cs` (新規)

### 実装 (US2)

- [x] T010 [P] [US2] TimeStampDataExtensions の IsEqualsTimeStampHash, IsEqualsMessageDigest, IsEqualsCertificateHash に null ガード句を追加（null の場合 false を返す）: `src/MediSignVerifier/Data/TimeStampDataExtensions.cs`
- [x] T011 [P] [US2] SigningCertificateVerifier.VerifyCertificateConsistency に Certificate.Value の null チェックを追加（null の場合 INVALID を返す）: `src/MediSignVerifier/Verifiers/SigningCertificateVerifier.cs`
- [x] T012 [P] [US2] XAdESStructureVerifier.VerifySignedPropertiesNode に nodeProperties の null チェックを追加（null の場合 INVALID + エラーメッセージ「SignedProperties要素が見つかりません。」）: `src/MediSignVerifier/Verifiers/StructureVerifiers/XAdESStructureVerifier.cs`
- [x] T013 [P] [US2] SignatureValueVerifier.VerifySignatureValue に TargetValue の null チェックを追加（null の場合 INVALID + エラーメッセージ「TargetValueが見つかりません。」）: `src/MediSignVerifier/Verifiers/SignatureValueVerifier.cs`
- [x] T014 [P] [US2] ReferenceVerifier.VerifyDigestValue に DigestValue/CalculatedValue の null チェックと空参照データの INDETERMINATE 処理を追加: `src/MediSignVerifier/Verifiers/ReferenceVerifier.cs`
- [x] T015 [US2] ビルドとテストを実行し US2 の全修正が正しいことを確認: `dotnet test src/MediSignVerifier.sln`

**Checkpoint**: null/空データ入力で NullReferenceException が発生せず、適切なステータスが返る。

---

## Phase 5: User Story 3 - リソースリークの解消 (Priority: P2)

**Goal**: XmlTextReader のリソースリークとイベントハンドラの未解除を修正する。

**Independent Test**: コードレビューで using 文と try-finally 構造を確認する。

### 実装 (US3)

- [x] T016 [P] [US3] XmlSchemaVerifier の XmlTextReader 4箇所 (L50-52, L74) を using 文で囲む: `src/MediSignVerifier/Verifiers/StructureVerifiers/XmlSchemaVerifier.cs`
- [x] T017 [P] [US3] SignatureVerifier の structureVerifier イベントハンドラ登録・解除 (L57-62) を try-finally で囲む: `src/MediSignVerifier/SignatureVerifier.cs`
- [x] T018 [US3] ビルドとテストを実行し US3 の修正がリグレッションを引き起こさないことを確認: `dotnet test src/MediSignVerifier.sln`

**Checkpoint**: XmlTextReader が確実に dispose され、例外時もイベントハンドラが解除される。

---

## Phase 6: User Story 4 - CLIツールの堅牢性向上 (Priority: P2)

**Goal**: EPDVerifyCmd の null 安全性を強化し、パースエラー時にヘルプテキストを表示する。

**Independent Test**: `--report` 省略、`--hpki` null、不正引数でCLIを実行し、クラッシュしないことを確認する。

### 実装 (US4)

- [x] T019 [P] [US4] Options.cs の HPKIValidationEnabled は bool? を維持（CommandLineParser の明示的 true/false 指定に必要）。null 安全性は T021 で対応: `src/EPDVerifyCmd/Options.cs`
- [x] T020 [P] [US4] Options.ToString() の ReportTypes null 対策（`?? Array.Empty<ReportType>()` を追加）(L51): `src/EPDVerifyCmd/Options.cs`
- [x] T021 [P] [US4] Runner.cs の HPKIValidationEnabled null-forgiving 演算子を `?? true` に変更 (L31): `src/EPDVerifyCmd/Runner.cs`
- [x] T022 [P] [US4] Runner.cs の ReportTypes.Any() を `?.Any() ?? false` に変更 (L96): `src/EPDVerifyCmd/Runner.cs`
- [x] T023 [US4] Program.cs のパースエラー処理に HelpText.AutoBuild() によるヘルプテキスト表示を追加 (L67-82): `src/EPDVerifyCmd/Program.cs`
- [x] T024 [US4] ビルドとテストを実行し CLI ツールが正常に動作することを確認: `dotnet build src/MediSignVerifier.sln`

**Checkpoint**: CLI がクラッシュせず、パースエラー時にヘルプテキストが表示される。

---

## Phase 7: User Story 5 - レポーター改善とテストカバレッジ強化 (Priority: P3)

**Goal**: レポーターの空 catch 文を改善し、文字列比較を修正する。追加テストで主要パスをカバーする。

**Independent Test**: `dotnet test` で全テストがパスし、レポーター修正が正しく動作することを確認する。

### 実装 (US5)

- [x] T025 [P] [US5] ArchiveTimeStampReporter の空 catch 文に NLog ログ記録と certificates 空配列初期化を追加 (L42-50): `src/MediSignVerifier/Reports/Reporters/ArchiveTimeStampReporter.cs`
- [x] T026 [P] [US5] SignatureTimeStampReporter の空 catch 文に同様の修正 (L38-46): `src/MediSignVerifier/Reports/Reporters/SignatureTimeStampReporter.cs`
- [x] T027 [P] [US5] ReferenceReport の CalculatedDispValue を `!string.Equals(DigestValue, CalculatedValue)` に変更 (L63-70): `src/MediSignVerifier/Reports/ReferenceReport.cs`
- [x] T028 [P] [US5] TimeStampReport の CalculatedDispValue も同様に修正 (L63-70): `src/MediSignVerifier/Reports/TimeStampReport.cs`
- [x] T029 [US5] ビルドとテストを実行し US5 の全修正が正しいことを確認: `dotnet test src/MediSignVerifier.sln`

**Checkpoint**: レポーターが例外時にログ記録し空配列で継続、文字列比較が値ベースで正しく動作する。

---

## Phase 8: User Story 6 - 未使用コード・設計上の不整合の整理 (Priority: P3)

**Goal**: 未使用プロパティに [Obsolete] 属性を付与し、空の設定クラスに意図を明示する。

**Independent Test**: ビルドとテストがパスし、公開 API の破壊的変更がないことを確認する。

### 実装 (US6)

- [x] T030 [P] [US6] ISigningCertificateValidationData.Referenced プロパティに `[Obsolete("次のメジャーバージョンで削除予定")]` を付与。実装クラス（SigningCertificateValidationData, KeyInfoSigningCertificateValidationData）にも同様に付与: `src/MediSignVerifier/ISigningCertificateValidationData.cs`
- [x] T031 [P] [US6] ReportConfig クラスに将来の拡張意図を説明する XML ドキュメントコメントを追記: `src/MediSignVerifier/ReportConfig.cs`
- [x] T032 [US6] ビルドとテストを実行し US6 の修正がリグレッションを引き起こさないことを確認（CS0618 Obsolete警告12件は期待通り）: `dotnet test src/MediSignVerifier.sln`

**Checkpoint**: [Obsolete] 付与により利用箇所にコンパイラ警告が表示される。ビルドとテストがパスする。

---

## Phase 9: Polish & Cross-Cutting Concerns

**Purpose**: 全ストーリー完了後の最終確認

- [x] T033 全フレームワークで最終ビルド確認（0エラー、12 CS0618 Obsolete警告のみ）: `dotnet build src/MediSignVerifier.sln`
- [x] T034 全フレームワークで最終テスト実行（251合格、0失敗、1スキップ × 3フレームワーク）: `dotnet test src/MediSignVerifier.sln`
- [x] T035 MediSignVerifier.csproj の Version を 0.9.7 に更新、ReleaseNotes も更新: `src/MediSignVerifier/MediSignVerifier.csproj`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: 依存なし — 即時開始可能
- **Foundational (Phase 2)**: 該当なし
- **US1 (Phase 3)**: Phase 1 完了後に開始可能 — **MVP**
- **US2 (Phase 4)**: Phase 1 完了後に開始可能 — US1 と並列実行可能
- **US3 (Phase 5)**: Phase 1 完了後に開始可能 — US1/US2 と独立
- **US4 (Phase 6)**: Phase 1 完了後に開始可能 — US1/US2/US3 と独立
- **US5 (Phase 7)**: Phase 1 完了後に開始可能 — US1〜US4 と独立
- **US6 (Phase 8)**: Phase 1 完了後に開始可能 — US1〜US5 と独立
- **Polish (Phase 9)**: 全ユーザーストーリー完了後

### User Story Dependencies

- **US1 (P1)**: 他ストーリーに依存しない。タイムスタンプ検証器とデータモデルのみ変更
- **US2 (P1)**: 他ストーリーに依存しない。各検証器を独立に修正
- **US3 (P2)**: 他ストーリーに依存しない。XmlSchemaVerifier と SignatureVerifier のみ変更
- **US4 (P2)**: 他ストーリーに依存しない。EPDVerifyCmd プロジェクトのみ変更
- **US5 (P3)**: 他ストーリーに依存しない。Reports/ 配下のみ変更
- **US6 (P3)**: 他ストーリーに依存しない。インターフェースとReportConfigのみ変更

### Within Each User Story

- テストを先に作成（ただし TDD は強制しない — テスト作成と実装の順序は柔軟）
- 実装 → ビルド・テスト確認 → チェックポイント
- 各ストーリー完了時点で独立して検証可能

### Parallel Opportunities

- T010〜T014 (US2 の null ガード追加) はすべて異なるファイルのため並列実行可能
- T016〜T017 (US3 のリソースリーク修正) は異なるファイルのため並列実行可能
- T019〜T022 (US4 の CLI 修正) は Options.cs と Runner.cs に分散するが並列実行可能
- T025〜T028 (US5 のレポーター修正) はすべて異なるファイルのため並列実行可能
- T030〜T031 (US6 の未使用コード整理) は異なるファイルのため並列実行可能
- **US1〜US6 はすべて独立しているため、チーム開発時は全ストーリーを並列実行可能**

---

## Parallel Example: User Story 2

```bash
# US2 の null ガード追加タスクはすべて異なるファイルのため並列で実行可能:
Task T010: "TimeStampDataExtensions null ガード追加 in src/MediSignVerifier/Data/TimeStampDataExtensions.cs"
Task T011: "SigningCertificateVerifier null チェック追加 in src/MediSignVerifier/Verifiers/SigningCertificateVerifier.cs"
Task T012: "XAdESStructureVerifier null チェック追加 in src/MediSignVerifier/Verifiers/StructureVerifiers/XAdESStructureVerifier.cs"
Task T013: "SignatureValueVerifier null チェック追加 in src/MediSignVerifier/Verifiers/SignatureValueVerifier.cs"
Task T014: "ReferenceVerifier 空参照チェック追加 in src/MediSignVerifier/Verifiers/ReferenceVerifier.cs"
```

---

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Phase 1: Setup — ビルド・テスト成功確認
2. Phase 3: US1 — タイムスタンプ検証の条件式検証・修正 + 証明書フォールバック修正
3. **STOP and VALIDATE**: 4パターンテストがすべてパスすることを確認
4. この時点で最も重要なバグ修正が完了

### Incremental Delivery

1. Setup → US1 (タイムスタンプ論理矛盾) → テスト確認 → **MVP 完了**
2. + US2 (Null安全性) → テスト確認 → P1 全完了
3. + US3 (リソースリーク) + US4 (CLI堅牢性) → テスト確認 → P2 全完了
4. + US5 (レポーター改善) + US6 (未使用コード整理) → テスト確認 → P3 全完了
5. Polish → 最終確認 → バージョン更新

---

## Notes

- [P] タスク = 異なるファイルを変更するため並列実行可能
- [Story] ラベル = ユーザーストーリーへのトレーサビリティ
- 各ストーリーは独立して完了・テスト可能
- research.md の再分析結果に基づき、タイムスタンプ条件式はテストファーストで正否を確定する
- 全修正は netstandard2.1 と net462 の両方で互換性を維持する
- コミットは論理的な単位（ストーリー完了時、またはタスクグループ単位）で行う
