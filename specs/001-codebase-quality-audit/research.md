# Research: コードベース品質改善

**Date**: 2026-02-15
**Feature**: 001-codebase-quality-audit

## 1. タイムスタンプ検証の条件反転バグ

### Decision
SignatureTimeStampVerifier (L122) と ArchiveTimeStampVerifier (L104) の Token 成功判定条件を修正する。

### Rationale
Token の VALID 判定条件で `!=` が使われているべき箇所で論理が反転している。

**バグのあるコード (SignatureTimeStampVerifier:122):**
```csharp
if (!errors.Any(m => m.ItemName != TimeStampItemNames.MessageImprint)) {
    DoPostVerification(VerificationStatus.VALID, ..., TimeStampItemNames.Token, ...);
}
```
意味: 「MessageImprint 以外のエラーが存在しない場合」→ 「全エラーが MessageImprint の場合に Token を VALID」
これは正しい。Tokenに関するエラーがないのでTokenはVALID。

**バグのあるコード (SignatureTimeStampVerifier:127):**
```csharp
if (!errors.Any(m => m.ItemName == TimeStampItemNames.MessageImprint)) {
    DoPostVerification(VerificationStatus.VALID, ..., TimeStampItemNames.MessageImprint, ...);
}
```
意味: 「MessageImprint のエラーが存在しない場合に MessageImprint を VALID」→ これは正しい。

**実際の問題の再検証:**
L122 の条件 `!errors.Any(m => m.ItemName != TimeStampItemNames.MessageImprint)` は:
- errors が空 → `Any()` = false → `!false` = true → Token VALID ✓
- errors に Token エラーのみ → ItemName != MessageImprint が true → `Any()` = true → `!true` = false → Token VALID にならない ✓
- errors に MessageImprint エラーのみ → ItemName != MessageImprint が false → `Any()` = false → `!false` = true → Token VALID ✓
- errors に両方 → ItemName != MessageImprint が true (Token分) → `Any()` = true → `!true` = false → Token VALID にならない ✓

再分析の結果、L122の条件は実は正しい可能性がある。`!errors.Any(m => m.ItemName != MessageImprint)` = 「MessageImprint以外のエラー（＝Tokenエラー）が存在しない」→ Tokenエラーがなければ Token VALID。

ArchiveTimeStampVerifier (L104) も同一パターン。

**結論**: 実装時にテストファーストで4パターンすべてを検証し、条件の正否を確定する必要がある。テスト結果に基づいて修正の要否を判断する。

### Alternatives Considered
- 条件式をリファクタリングして可読性を向上させる案（`errors.All()` に置き換え）
- Token/MessageImprint それぞれのエラーリストを事前分離する案

## 2. Null 安全性の問題箇所

### Decision
各箇所にガード句を追加し、null の場合は適切なステータスを返す。

### Rationale

| ファイル | 行 | メソッド | 問題 |
|---------|-----|---------|------|
| TimeStampDataExtensions.cs | 10,15,20 | IsEquals* | SequenceEqual に null 配列が渡る |
| SigningCertificateVerifier.cs | 166 | VerifyCertificateConsistency | Certificate.Value が null の場合 ToX509Certificate() でクラッシュ |
| XAdESStructureVerifier.cs | 149 | VerifySignedPropertiesNode | SelectSingleNode() が null を返した場合 GetId() でクラッシュ |
| SignatureValueVerifier.cs | 97 | VerifySignatureValue | TargetValue が null の場合 BlockUpdate() でクラッシュ |
| ReferenceVerifier.cs | 85 | VerifyDigestValue | DigestValue/CalculatedValue が null で SequenceEqual クラッシュ |

### Alternatives Considered
- 例外をキャッチする方法 → 制御フローとしての例外使用は避けるべき
- nullable 参照型の有効化 → 既存コード全体への影響が大きすぎる

## 3. 証明書フォールバック検索

### Decision
SigningCertificateValidationData.cs (L69) のフォールバック検索で SerialNumber も一致条件に含める。一致なしの場合は null を返す。

### Rationale
現在のフォールバック（L69）は IssuerDN のみで検索し SerialNumber を無視する。同一発行者の別証明書が誤って使用される可能性がある。

**現在のコード (L69):**
```csharp
.FirstOrDefault(x => x.Certificate.IssuerDN.Equivalent(issuer, inOrder: false));
```

**修正後:**
```csharp
.FirstOrDefault(x => x.Certificate.IssuerDN.Equivalent(issuer, inOrder: false) &&
    serial != null && x.Certificate.SerialNumber.Equals(serial));
```

### Alternatives Considered
- フォールバック検索自体を削除する案 → 後方互換性を損なう
- ログ警告を出してフォールバック検索を維持する案 → SerialNumber 無視のリスクが残る

## 4. リソースリーク

### Decision
XmlTextReader を using 文で囲み、イベントハンドラを try-finally で管理する。

### Rationale

**XmlSchemaVerifier.cs (L50-52, L74):** 4箇所の XmlTextReader が using 未使用。

**SignatureVerifier.cs (L57-62):**
```csharp
structureVerifier.VerifiedEvent += OnVerifiedEvent;
var structureVerified = structureVerifier.Verify(doc);  // 例外時にハンドラがリークする
structureVerifier.VerifiedEvent -= OnVerifiedEvent;
```

### Alternatives Considered
- Dispose パターンの導入 → 過剰設計

## 5. レポーターの空 catch 文

### Decision
ログ記録 + 空配列初期化の両方を実施する。

### Rationale
ArchiveTimeStampReporter.cs (L42-50) と SignatureTimeStampReporter.cs (L38-46) の bare catch 文はすべての例外を握りつぶす。NLog でログ記録し、certificates を空配列に初期化してレポート生成を継続する。

## 6. CalculatedDispValue の文字列比較

### Decision
`!=` 演算子を `!string.Equals()` に置き換える。

### Rationale
ReferenceReport.cs (L63-70) と TimeStampReport.cs (L63-70) で `DigestValue != CalculatedValue` の参照比較が行われている。C# の文字列は通常インターンされるが、保証されない。`string.Equals()` による値比較に変更する。

## 7. CLI ツールの問題

### Decision
各 null 安全性問題を修正し、ヘルプテキスト表示を追加する。

### Rationale

| ファイル | 行 | 問題 | 修正 |
|---------|-----|------|------|
| Options.cs | 51 | ToString() で ReportTypes が null | `?? Array.Empty<ReportType>()` |
| Options.cs | 37-38 | bool? で Default 未適用 | `bool` + 初期化子、または `?? true` |
| Runner.cs | 31 | null-forgiving 演算子 | `?? true` に変更 |
| Runner.cs | 96 | ReportTypes.Any() null | `?.Any() ?? false` に変更 |
| Program.cs | 67-82 | ヘルプテキスト未表示 | HelpText.AutoBuild() を追加 |

## 8. 未使用コード整理

### Decision
`[Obsolete]` 属性付与と将来の意図の明示。

### Rationale
- `ISigningCertificateValidationData.Referenced` → `[Obsolete]` 付与（公開 API の破壊的変更回避）
- `ReportConfig` → 将来の拡張意図をコメントで明示
- IDE0052 プラグマ → ReportConfig 関連フィールドを整理
