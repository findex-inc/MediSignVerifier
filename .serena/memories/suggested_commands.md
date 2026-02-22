# Suggested Commands

## System Utilities (Windows/Git Bash)
This project runs on Windows with Git Bash. Use Unix-style commands:
- `ls`, `cat`, `grep`, `find` — standard unix tools via Git Bash
- Forward slashes in paths (`src/MediSignVerifier/`)
- Redirect to `/dev/null` (not `NUL`)

## Build
```bash
# Build entire solution (all frameworks)
dotnet build src/MediSignVerifier.sln

# Build Release (also generates NuGet package)
dotnet build src/MediSignVerifier.sln -c Release
```

## Test
```bash
# Run all tests (across net6.0, net48, net462)
dotnet test src/MediSignVerifier.sln

# Run a single test by name
dotnet test src/MediSignVerifierTests/MediSignVerifier.Tests.csproj --filter "FullyQualifiedName~TestMethodName"

# Run tests matching multiple patterns
dotnet test src/MediSignVerifierTests/MediSignVerifier.Tests.csproj --filter "FullyQualifiedName~Pattern1|FullyQualifiedName~Pattern2"
```

## Run CLI Tool
```bash
dotnet run --project src/EPDVerifyCmd/EPDVerifyCmd.csproj -- -i <input.xml> -o <output.json>
```

### CLI Options
- `-i, --in` (required) — Input XML file path
- `-o, --out` — Output JSON report file path
- `-t, --verify-time` — Verification timestamp
- `-q, --quiet` — Suppress stdout
- `-f, --format` — Pretty-print JSON output
- `-r, --report` — Report type: detail/summary (comma-separated)
- `-c, --console` — Console output type: detail/summary
- `--hpki` — Enable HPKI validation (default: true)

## Git
```bash
git status
git diff
git log --oneline -10
```

## Solution File
`src/MediSignVerifier.sln`
