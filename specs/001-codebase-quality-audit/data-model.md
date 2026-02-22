# Data Model: コードベース品質改善

**Date**: 2026-02-15
**Feature**: 001-codebase-quality-audit

## 概要

本フィーチャーは既存エンティティの修正のみであり、新規エンティティの追加はない。以下に変更対象のエンティティと変更内容を記載する。

## 変更対象エンティティ

### VerificationResultItem

検証ステップの個別結果を保持するエンティティ。変更なし。

- **Status**: VerificationStatus (VALID / INVALID / INDETERMINATE)
- **Source**: string (検証ソース)
- **ItemName**: string (検証項目名)
- **Message**: string (エラーメッセージ、null 許容)

### TimeStampData

タイムスタンプ比較データを保持するエンティティ。各プロパティに null 許容性を明示する。

- **HashValue**: byte[] (nullable — null の場合 IsEqualsTimeStampHash は false を返す)
- **CalculatedValue**: byte[] (nullable — 同上)
- **MessageDigestValue**: byte[] (nullable — null の場合 IsEqualsMessageDigest は false を返す)
- **MessageCalculatedValue**: byte[] (nullable — 同上)
- **CertificateHashValue**: byte[] (nullable — null の場合 IsEqualsCertificateHash は false を返す)
- **CertificateCalculatedValue**: byte[] (nullable — 同上)

### CertificateData

証明書データを保持するエンティティ。変更なし。

- **Source**: string (XPath)
- **Id**: string (証明書 ID)
- **Value**: byte[] (nullable — null の場合、検証器は INVALID を返す)

### ISigningCertificateValidationData

署名者証明書検証データのインターフェース。

- **Referenced**: string — `[Obsolete]` 属性を付与（次メジャーバージョンで削除予定）
- **Certificate**: CertificateData
- **IssuerSerial**: IssuerSerialData (nullable)

### ReportConfig

レポート設定クラス。現在は空だが将来の拡張のためコメントで意図を明示。

## 状態遷移

### ReferenceVerifier の参照データ検証

```
参照データ受信
  ├─ データあり → DigestValue/CalculatedValue 比較
  │   ├─ 一致 → VALID
  │   ├─ 不一致 → INVALID
  │   └─ null値含む → INVALID (新規ガード句)
  └─ データなし (空コレクション) → INDETERMINATE (新規)
```

### 証明書フォールバック検索

```
IssuerSerial による検索
  ├─ IssuerDN + SerialNumber 完全一致 (inOrder=true) → 使用
  ├─ IssuerDN + SerialNumber 完全一致 (inOrder=false) → 使用 (修正: SerialNumber も検証)
  └─ 一致なし → null を返す (呼び出し元で INVALID)
```
