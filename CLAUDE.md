# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

MediSignVerifier is a .NET library (NuGet package: `SignatureVerifier`) for validating electronic signatures on Japanese electronic prescriptions. It verifies XAdES (XML Advanced Electronic Signatures) at multiple levels (BES, T, XL, A) and supports HPKI (Healthcare Public Key Infrastructure) certificate validation.

## Build & Test Commands

Solution file: `src/MediSignVerifier.sln`

```bash
# Build
dotnet build src/MediSignVerifier.sln

# Run all tests
dotnet test src/MediSignVerifier.sln

# Run a single test by name
dotnet test src/MediSignVerifierTests/MediSignVerifier.Tests.csproj --filter "FullyQualifiedName~TestMethodName"

# Build Release (also generates NuGet package)
dotnet build src/MediSignVerifier.sln -c Release

# Run CLI tool
dotnet run --project src/EPDVerifyCmd/EPDVerifyCmd.csproj -- -i <input.xml> -o <output.json>
```

## Target Frameworks

- **Library (MediSignVerifier):** netstandard2.1, net462
- **CLI (EPDVerifyCmd):** net6.0, net48
- **Tests:** net6.0, net48

Warning level 5 for netstandard2.1, level 4 for net462. Several IDE/CA warnings are suppressed (IDE0054, IDE0057, IDE0062, IDE0063, IDE0066, CA1822, CA1824, CA1825, IDE0090).

## Code Style

- EditorConfig at `src/.editorconfig`: tabs (width 4), UTF-8 with BOM
- Comments and XML documentation are in Japanese
- XML documentation auto-generation is enabled (`GenerateDocumentationFile`)

## Architecture

### Verification Pipeline

The core pattern is a multi-step verifier pipeline orchestrated by `SignatureVerifier`:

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

### Key Interfaces

- `ISignedDocument` / `ISignature` — document and signature abstractions
- `IVerifier` — common interface for all pipeline verifiers
- `IStructureVerifier` — XML/XAdES structure validation

### Source Layout (src/MediSignVerifier/)

- **Root** — Public API classes: `SignatureVerifier`, `SignedDocumentXml`, `SignatureReporter`, `SummarySignatureReportBuilder`, core interfaces and enums
- **Data/** — Parsed data structures, `BouncyCastle/` integration extensions, `XAdES/` namespace parsing
- **Verifiers/** — Verification implementations, `BouncyCastle/` crypto verifiers, `StructureVerifiers/` for XSD/XAdES
- **Reports/** — Report generation: `Reporters/` per-verifier reporters, `Serialization/` JSON handling, `SummaryBuilders/`
- **Resources/** — Embedded XSD schemas
- **Security.Cryptography.Xml/** — XML signature extensions
- **SignatureXml.cs** + partial files (`.ArchiveTimeStamp.cs`, `.Reference.cs`, etc.) — signature XML parsing

### Projects

| Project | Purpose |
|---------|---------|
| MediSignVerifier | Core library (NuGet package) |
| EPDVerifyCmd | CLI tool using CommandLineParser and DI |
| MediSignVerifierTests | NUnit 4 tests with Moq, embedded XML test resources |

### Key Dependencies

- **BouncyCastle.NetCore** — Cryptographic operations, certificate validation
- **NLog** — Logging
- **System.Text.Json** — JSON report serialization
- **CommandLineParser** — CLI argument parsing (EPDVerifyCmd only)

### Design Patterns

- **Strategy/Plugin** — Interchangeable verifiers behind `IVerifier`
- **Event-driven** — `VerifiedEvent` propagates verification progress
- **Aggregate** — `AggregateStructureVerifier` combines multiple structure verifiers
- **Configuration objects** — `VerificationConfig`, `ReportConfig`, `SummarySignatureReportConfig`

## CLI Options (EPDVerifyCmd)

`-i, --in` (required) input XML | `-o, --out` output JSON | `-t, --verify-time` verification timestamp | `-q, --quiet` | `-f, --format` pretty-print | `-r, --report` detail/summary | `-c, --console` console output type | `--hpki` enable HPKI validation
