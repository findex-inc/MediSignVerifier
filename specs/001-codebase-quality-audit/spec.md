# Feature Specification: コードベース品質改善

**Feature Branch**: `001-codebase-quality-audit`
**Created**: 2026-02-15
**Status**: Draft
**Input**: User description: "現在のソースをすべて分析して、論理矛盾しているものやテストおよび機能実装が足りていないものなどをピックアップし、改修計画を立ててください。"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - タイムスタンプ検証の論理矛盾修正 (Priority: P1)

ライブラリ利用者として、署名タイムスタンプとアーカイブタイムスタンプの検証結果が正確であることを期待する。現在、タイムスタンプトークンの検証成功判定ロジックに条件の反転があり、無効な署名が「有効」と報告される可能性がある。

**Why this priority**: 検証結果の正確性はライブラリの存在意義そのものであり、誤った検証結果は電子処方箋の信頼性を損なう。

**Independent Test**: タイムスタンプトークンのエラーパターン（Token エラーのみ、MessageImprint エラーのみ、両方のエラー、エラーなし）の全組み合わせで検証結果が正しく判定されることを確認する。

**Acceptance Scenarios**:

1. **Given** タイムスタンプトークンにTokenエラーがある場合, **When** 検証を実行する, **Then** Token検証結果はINVALIDとなり、MessageImprint検証結果はVALIDとなる
2. **Given** タイムスタンプトークンにMessageImprintエラーがある場合, **When** 検証を実行する, **Then** MessageImprint検証結果はINVALIDとなり、Token検証結果はVALIDとなる
3. **Given** 両方のエラーがある場合, **When** 検証を実行する, **Then** 両方の検証結果がINVALIDとなる
4. **Given** エラーがない場合, **When** 検証を実行する, **Then** 両方の検証結果がVALIDとなる

---

### User Story 2 - Null参照による実行時エラーの防止 (Priority: P1)

ライブラリ利用者として、不正な入力や想定外のXML構造に対してNullReferenceExceptionではなく、適切なエラー情報を含む検証結果を受け取りたい。

**Why this priority**: 実行時例外はアプリケーション全体のクラッシュを引き起こし、利用者が原因を特定できなくなる。

**Independent Test**: 各検証器に対してnull/空のデータを入力し、NullReferenceExceptionが発生せず適切なエラーステータスが返ることを確認する。

**Acceptance Scenarios**:

1. **Given** 署名者証明書データがnullの場合, **When** 証明書検証を実行する, **Then** NullReferenceExceptionではなくINVALIDステータスが返る
2. **Given** 参照データが空のコレクションの場合, **When** 参照検証を実行する, **Then** INDETERMINATEステータスが返る
3. **Given** タイムスタンプのハッシュ値がnullの場合, **When** タイムスタンプ比較を実行する, **Then** 例外ではなくfalseが返る
4. **Given** XAdES構造のSignedProperties要素が見つからない場合, **When** 構造検証を実行する, **Then** 適切なINVALIDステータスとエラーメッセージが返る

---

### User Story 3 - リソースリークの解消 (Priority: P2)

ライブラリ利用者として、繰り返し検証を実行してもメモリリークが発生せず安定的に動作することを期待する。

**Why this priority**: リソースリークは長時間実行時やバッチ処理時に問題を引き起こす。検証結果の正確性には直接影響しないがシステム安定性に影響する。

**Independent Test**: XmlTextReaderなどのリソースが適切にdisposeされ、繰り返し検証を実行してもリソースが増加し続けないことを確認する。

**Acceptance Scenarios**:

1. **Given** XMLスキーマ検証を実行する場合, **When** 内部で生成されるXmlTextReaderオブジェクト, **Then** すべてのXmlTextReaderがusing文で囲まれ確実にdisposeされる
2. **Given** 検証中に例外が発生した場合, **When** イベントハンドラが登録されている, **Then** finally句でイベントハンドラが確実に解除される

---

### User Story 4 - CLIツールの堅牢性向上 (Priority: P2)

CLIツール利用者として、不正な引数や想定外の状態に対して明確なエラーメッセージを受け取り、クラッシュではなく適切な終了コードで終了することを期待する。

**Why this priority**: CLIツールは直接ユーザーに触れるインターフェースであり、クラッシュは利用体験を損なう。ライブラリ本体の正確性には影響しない。

**Independent Test**: 各引数パターン（省略、不正値、null）でCLIを実行し、クラッシュせず適切なメッセージが出力されることを確認する。

**Acceptance Scenarios**:

1. **Given** `--report` オプションが省略された場合, **When** CLIを実行する, **Then** NullReferenceExceptionではなくデフォルト動作が実行される
2. **Given** `--hpki` オプションがnullの場合, **When** CLIを実行する, **Then** デフォルト値（true）が適用される
3. **Given** コマンドライン引数のパースに失敗した場合, **When** エラーが表示される, **Then** ヘルプテキストが併せて表示される

---

### User Story 5 - テストカバレッジの強化 (Priority: P3)

開発者として、変更時にリグレッションを検出できるよう、主要な検証パスとエッジケースに対するテストが存在することを期待する。

**Why this priority**: テスト不足は将来の変更時にバグを見逃すリスクを高める。現時点では直接的な品質問題ではないが、継続的な品質維持に不可欠。

**Independent Test**: テスト追加後に `dotnet test` で全テストがパスし、主要な検証パスとエッジケースがカバーされていることを確認する。

**Acceptance Scenarios**:

1. **Given** BouncyCastle拡張メソッドに対するテスト, **When** null入力やエッジケースでテストを実行する, **Then** すべてのテストがパスする
2. **Given** XAdES XMLパース用拡張メソッドに対するテスト, **When** 不正なXML構造でテストを実行する, **Then** 適切なエラー処理が行われテストがパスする
3. **Given** TimeStampDataExtensionsに対するテスト, **When** null値を含むデータでテストを実行する, **Then** NullReferenceExceptionが発生せずテストがパスする

---

### User Story 6 - 未使用コード・設計上の不整合の整理 (Priority: P3)

開発者として、コードベースに未使用のインターフェースプロパティや空の設定クラスが存在しない、整理されたコードベースを維持したい。

**Why this priority**: 未使用コードは理解の妨げになり保守コストを増加させるが、機能や正確性には直接影響しない。

**Independent Test**: 整理後にビルドとテストがすべてパスし、公開APIの破壊的変更がないことを確認する。

**Acceptance Scenarios**:

1. **Given** 未使用の `ISigningCertificateValidationData.Referenced` プロパティ, **When** `[Obsolete]` 属性を付与する, **Then** ビルドとテストがパスし、利用箇所にコンパイラ警告が表示される
2. **Given** 空の `ReportConfig` クラス, **When** 実際の設定が不要であると判断された場合, **Then** 将来使用する意図をコメントで明示するか削除する
3. **Given** レポーター内のIDE0052抑制プラグマ, **When** 対象フィールドが不要な場合, **Then** フィールドとプラグマを削除する

---

### Edge Cases

- XAdES文書が標準と異なる名前空間プレフィックスを使用している場合、検証はどうなるか？（現在はハードコードされたプレフィックスに依存）
- 署名リスト内の参照データが0件の場合、検証結果はどうなるか？（現在は暗黙的にVALID扱い）
- 証明書のIssuerSerialが一致しない場合のフォールバック検索で、シリアル番号を無視して別の証明書が使用される可能性がある
- 複数のTransform要素がある場合、最後のものだけが保持される
- BouncyCastle拡張メソッドでDerObjectIdentifierがnullの場合、NullReferenceExceptionが発生する
- レポーターの空catch文により、証明書パス検証のエラーが握りつぶされ、certificatesがnullのまま後続処理に渡される

## Requirements *(mandatory)*

### Functional Requirements

#### 論理矛盾の修正

- **FR-001**: SignatureTimeStampVerifierのタイムスタンプトークン検証成功判定は、Tokenエラーの有無とMessageImprintエラーの有無をそれぞれ独立に正しく判定しなければならない (MUST)
- **FR-002**: ArchiveTimeStampVerifierも同一の条件反転バグを修正しなければならない (MUST)
- **FR-003**: SigningCertificateValidationDataの証明書フォールバック検索は、IssuerDNのみでなくSerialNumberも一致する証明書を返さなければならない (MUST)。一致する証明書が存在しない場合はnullを返し、呼び出し元の検証器がINVALIDとして処理する

#### Null安全性の強化

- **FR-004**: TimeStampDataExtensionsの各比較メソッド（IsEqualsTimeStampHash, IsEqualsMessageDigest, IsEqualsCertificateHash）は、入力がnullの場合にfalseを返さなければならない (MUST)
- **FR-005**: SigningCertificateVerifier.VerifyCertificateConsistencyは、Certificate.Valueがnullの場合にINVALIDステータスを返さなければならない (MUST)
- **FR-006**: XAdESStructureVerifier.VerifySignedPropertiesNodeは、nodePropertiesがnullの場合に適切なエラー処理を行わなければならない (MUST)
- **FR-007**: SignatureValueVerifierは、TargetValueがnullの場合に具体的なエラーメッセージを含むINVALIDステータスを返さなければならない (MUST)
- **FR-008**: ReferenceVerifierは、参照データが空の場合にINDETERMINATEステータスを返さなければならない (MUST)

#### リソース管理

- **FR-009**: XmlSchemaVerifier内のすべてのXmlTextReaderインスタンスはusing文で確実にdisposeされなければならない (MUST)
- **FR-010**: SignatureVerifierは、例外発生時もイベントハンドラの解除を保証しなければならない (MUST)

#### CLIツール修正

- **FR-011**: EPDVerifyCmdのReportTypesプロパティがnullの場合にNullReferenceExceptionが発生してはならない (MUST)
- **FR-012**: Options.ToString()はReportTypesがnullの場合にもクラッシュしてはならない (MUST)
- **FR-013**: HPKIValidationEnabledは、null-forgiving演算子を使用せず安全にデフォルト値を適用しなければならない (MUST)

#### レポーター改善

- **FR-014**: ArchiveTimeStampReporterとSignatureTimeStampReporterの空catch文は、例外発生時にログに記録した上でcertificatesを空配列に初期化し、レポート生成を継続しなければならない (MUST)
- **FR-015**: CalculatedDispValueプロパティのnull比較は、null安全な文字列比較を使用しなければならない (MUST)

#### テスト追加

- **FR-016**: タイムスタンプ検証の論理矛盾修正に対するユニットテストを追加しなければならない (MUST)
- **FR-017**: Null安全性修正に対するユニットテストを追加しなければならない (MUST)
- **FR-018**: BouncyCastle拡張メソッドのnull入力に対するユニットテストを追加すべきである (SHOULD)
- **FR-019**: TimeStampDataExtensionsのnull入力に対するユニットテストを追加すべきである (SHOULD)
- **FR-020**: XAdES XMLパース拡張メソッドの主要パスに対するユニットテストを追加すべきである (SHOULD)

### Key Entities

- **VerificationResultItem**: 各検証ステップの結果を保持するエンティティ。Status, Source, ItemName, Message を含む
- **TimeStampItemNames**: タイムスタンプ検証における検証項目名（Token, MessageImprint）を定義する定数群
- **CertificateData**: 証明書のバイナリ値、ID、ソースを保持するデータコンテナ

## Clarifications

### Session 2026-02-15

- Q: 未使用の `ISigningCertificateValidationData.Referenced` プロパティ削除は公開APIの破壊的変更に該当するが、どう扱うか？ → A: 削除せず `[Obsolete]` 属性を付与し、次のメジャーバージョンで削除する
- Q: 参照データが空の場合、ReferenceVerifierはINDETERMINATEとINVALIDのどちらを返すべきか？ → A: INDETERMINATE（参照データがないため検証不能、データ不足の表現）
- Q: 証明書フォールバック検索でIssuerDN+SerialNumber両方一致する証明書が存在しない場合の動作は？ → A: nullを返し、呼び出し元の検証器がINVALIDステータスとして処理する
- Q: レポーターの空catch文は空配列初期化とログ記録のどちらを採用するか？ → A: 両方実施（ログに記録した上で空配列に初期化し、レポート生成を継続する）

## Assumptions

- 現在の `VerifiedEvent` がVALIDステータスを通知しない設計は意図的なものであり、今回の改修では変更しない（将来的にイベントセマンティクスの見直しを検討する場合は別途スペックを作成する）
- SecurityCryptoXmlHelperのリフレクションベースの実装は、現時点ではアセンブリバージョンの更新のみにとどめ、全面的なリファクタリングは行わない
- XPath内のハードコードされた名前空間プレフィックスの問題は、電子処方箋の標準フォーマットが固定的であるため、今回の改修スコープからは除外する（ただしエッジケースとして記録する）
- SignatureXmlのdouble-checked locking問題は、実用上のリスクが低いため優先度を下げる

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: すべてのタイムスタンプ検証パターン（Token/MessageImprintの4組み合わせ）で正しい検証結果が返る
- **SC-002**: 主要な検証器（5種類）にnull/空データを入力した場合、NullReferenceExceptionが発生せず適切なステータスが返る
- **SC-003**: `dotnet build src/MediSignVerifier.sln` がすべてのターゲットフレームワークでエラーなしに完了する
- **SC-004**: `dotnet test src/MediSignVerifier.sln` がすべてのテスト（既存＋新規）でパスする
- **SC-005**: CLIツールを引数なし/不正引数で実行した場合にクラッシュせず、適切な終了コードで終了する
- **SC-006**: 新規追加テストによりタイムスタンプ検証の条件分岐が100%カバーされる
