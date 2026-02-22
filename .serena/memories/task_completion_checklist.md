# Task Completion Checklist

When completing a task in this project, follow these steps:

## 1. Build Verification
```bash
dotnet build src/MediSignVerifier.sln
```
- Ensure 0 errors across all target frameworks (netstandard2.1, net462, net6.0, net48)
- Only expected warnings (e.g., CS0618 for [Obsolete]) are acceptable

## 2. Test Verification
```bash
dotnet test src/MediSignVerifier.sln
```
- All tests must pass across all three test frameworks (net6.0, net48, net462)
- Current baseline: 251 tests passing, 1 skipped per framework

## 3. C# Version Compatibility
- Verify that no C# 8.0+ features are used in `src/MediSignVerifier/` (net462 requires C# 7.3)
- Common mistakes: `??=`, `is not`, `switch` expressions, pattern matching with `or`/`and`
- Test project (`net6.0`) can use modern C# features

## 4. Code Style
- Use tabs for C# indentation (width 4)
- Japanese for comments, XML docs, and user-facing messages
- Follow existing patterns in the codebase

## 5. No Formatting/Linting Tool
- This project does not have a dedicated formatter or linter CLI command
- Follow the `.editorconfig` rules manually
- Review changes visually for style consistency
