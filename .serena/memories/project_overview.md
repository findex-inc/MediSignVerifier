# MediSignVerifier - Project Overview

## Purpose
MediSignVerifier is a .NET library (NuGet package: `SignatureVerifier`) for validating electronic signatures on Japanese electronic prescriptions (電子処方箋). It verifies XAdES (XML Advanced Electronic Signatures) at multiple levels (BES, T, XL, A) and supports HPKI (Healthcare Public Key Infrastructure) certificate validation.

## Tech Stack
- **Language**: C# (.NET)
- **Target Frameworks**:
  - Library (MediSignVerifier): `netstandard2.1`, `net462`
  - CLI (EPDVerifyCmd): `net6.0`, `net48`
  - Tests: `net6.0`, `net48`, `net462`
- **Key Dependencies**:
  - BouncyCastle.NetCore 1.9.0 — Cryptographic operations, certificate validation
  - NLog 5.1.1 — Logging
  - System.Text.Json 8.0.5 — JSON report serialization
  - CommandLineParser 2.9.1 — CLI argument parsing (EPDVerifyCmd only)
- **Test Framework**: NUnit 4.0.1 + Moq 4.20.70

## Projects
| Project | Purpose |
|---------|---------|
| MediSignVerifier | Core library (NuGet package) |
| EPDVerifyCmd | CLI tool using CommandLineParser and DI |
| MediSignVerifierTests | NUnit 4 tests with Moq, embedded XML test resources |

## Architecture
Multi-step verifier pipeline orchestrated by `SignatureVerifier`:
```
XML File → SignedDocumentXml.Load() → SignatureVerifier.Verify()
  ├─ Structure Verification (XmlSchemaVerifier + XAdESStructureVerifier)
  ├─ SigningCertificateVerifier (certificate chain, HPKI)
  ├─ ReferenceVerifier (document reference digests)
  ├─ SignatureValueVerifier (cryptographic signature)
  ├─ SignatureTimeStampVerifier (RFC 3161 timestamps)
  └─ ArchiveTimeStampVerifier (archive timestamps for XAdES-A)
→ SignatureVerificationResult → SignatureReporter → JSON Report
```

## Key Interfaces
- `ISignedDocument` / `ISignature` — document and signature abstractions
- `IVerifier` — common interface for all pipeline verifiers
- `IStructureVerifier` — XML/XAdES structure validation

## Design Patterns
- **Strategy/Plugin** — Interchangeable verifiers behind `IVerifier`
- **Event-driven** — `VerifiedEvent` propagates verification progress
- **Aggregate** — `AggregateStructureVerifier` combines multiple structure verifiers
- **Configuration objects** — `VerificationConfig`, `ReportConfig`, `SummarySignatureReportConfig`

## C# Language Constraints
- net462 target uses C# 7.3, so features like `??=` (null-coalescing assignment), `is not`, pattern matching with `or`/`and` are NOT available for library code
- netstandard2.1 supports C# 8.0+
- Test project (net6.0) supports modern C# features

## Current Version
0.9.7
