# Code Style and Conventions

## EditorConfig (`src/.editorconfig`)
- **C# files**: Tabs (width 4), UTF-8 with BOM, trim trailing whitespace
- **XML/Config/YAML/JSON**: Spaces (width 2)
- **Solution/Project files**: Spaces (width 2), CRLF line endings

## Language
- Comments and XML documentation are written in **Japanese**
- XML documentation auto-generation is enabled (`GenerateDocumentationFile`)
- User-facing messages, error messages, and log messages are in Japanese

## Naming Conventions
- Standard C# naming: PascalCase for public members, camelCase for local variables
- Private fields prefixed with `_` (e.g., `_config`, `_logger`)
- Static readonly logger pattern: `private static readonly ILogger _logger = LogManager.GetCurrentClassLogger();`

## Code Structure Patterns
- **Brace style**: Opening brace on same line for control structures (`if (...) {`), new line for types/methods per editorconfig
- **Namespace**: One namespace per file, file-scoped namespaces NOT used (uses block-scoped `namespace X { }`)
- **Access modifiers**: `internal` for implementation classes, `public` for API-facing types
- **Partial classes**: Used for organizing large files (e.g., `SignatureXml.cs` + `.ArchiveTimeStamp.cs`, `.Reference.cs`)

## Testing Conventions
- **Framework**: NUnit 4 with `[Test]` attribute
- **Mocking**: Moq 4
- **Pattern**: AAA (Arrange-Act-Assert)
- **Test resources**: Embedded XML test resources in `Resources/` directory
- **Test class naming**: `{ClassName}Tests` (e.g., `SignatureVerifierTests`)
- **Partial test classes**: Additional test files use `{ClassName}Tests.{Feature}.cs` naming

## Suppressed Warnings
- IDE0054, IDE0057, IDE0062, IDE0063, IDE0066 (netstandard2.1)
- CA1822, CA1824, CA1825, IDE0090 (various)

## Important: C# Version Constraints
- Library code must be compatible with **C# 7.3** (net462 target)
- Avoid: `??=`, `is not`, `or`/`and` patterns, switch expressions, range operators
- Use instead: `x = x ?? value`, `!(x is T)`, explicit `||`/`&&`, if-else chains
