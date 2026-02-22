# Codebase Structure

## Root
```
MediSignVerifier/
├── src/
│   ├── .editorconfig
│   ├── MediSignVerifier.sln
│   ├── MediSignVerifier/          # Core library
│   ├── EPDVerifyCmd/              # CLI tool
│   └── MediSignVerifierTests/     # Tests
├── specs/                          # Feature specifications
├── CLAUDE.md                       # AI assistant instructions
├── README.md
└── LICENSE
```

## Core Library (src/MediSignVerifier/)
```
MediSignVerifier/
├── Root files:
│   ├── SignatureVerifier.cs         # Main orchestrator
│   ├── SignedDocumentXml.cs         # XML document loader
│   ├── SignatureReporter.cs         # Report generator
│   ├── SummarySignatureReportBuilder.cs
│   ├── ISignature.cs / ISignedDocument.cs  # Core interfaces
│   ├── IVerifier.cs / IStructureVerifier.cs
│   ├── ISigningCertificateValidationData.cs
│   ├── VerificationConfig.cs / ReportConfig.cs
│   ├── VerificationResult.cs / VerificationResultItem.cs
│   ├── VerifiedEventArgs.cs
│   └── SignatureEnums.cs
├── Data/                            # Parsed data structures
│   ├── BouncyCastle/                # BouncyCastle integration
│   └── XAdES/                       # XAdES namespace parsing
├── Verifiers/                       # Verification implementations
│   ├── SigningCertificateVerifier.cs
│   ├── ReferenceVerifier.cs
│   ├── SignatureValueVerifier.cs
│   ├── SignatureTimeStampVerifier.cs
│   ├── ArchiveTimeStampVerifier.cs
│   ├── BouncyCastle/                # Crypto verifiers
│   └── StructureVerifiers/          # XSD/XAdES validation
├── Reports/                         # Report generation
│   ├── Reporters/                   # Per-verifier reporters
│   ├── Serialization/               # JSON handling
│   └── SummaryBuilders/
├── Resources/                       # Embedded XSD schemas
└── Security.Cryptography.Xml/       # XML signature extensions
```

## CLI Tool (src/EPDVerifyCmd/)
- `Program.cs` — Entry point with DI setup
- `Options.cs` — CommandLineParser option definitions
- `Runner.cs` — Main execution logic

## Tests (src/MediSignVerifierTests/)
- Mirror structure of main project
- `Resources/` — Embedded XML test files
- `TestUtilities/` — Test helper classes
- Partial class pattern for organizing test methods by feature
