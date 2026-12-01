# Proposed Migration Plan & Verification Checklist

Use this proposed 5-stage rollout when converting a real repository from xUnit or NUnit to ZeUnit so regressions are caught early and test parity is guaranteed.

---

## Stage 1: Inventory & Baseline Capture

1. Run the existing suite and save exact counts:
   ```bash
   dotnet test <TestProject.csproj>
   ```
   Record:
   - `Total`: `____`
   - `Passed`: `____`
   - `Skipped`: `____`
   - `Failed`: `0`
2. Scan the codebase to size the migration:
   ```bash
   grep -rnE "\[(Fact|Theory|Test|TestFixture|TestCase|TestCaseSource|MemberData|ClassData|Order|DependsOnTest|OneTimeSetUp|SetUp|Ignore)\]" <test-dir>
   ```
3. Classify test files into complexity tiers:
   - **Tier 1 (Mechanical):** `[Fact]` / `[Test]` + `[InlineData]` / `[TestCase]` + standard assertions.
   - **Tier 2 (Lifecycle/DI):** `IClassFixture`, `[OneTimeSetUp]`, `[SetUp]`/`[TearDown]`, `IDisposable`, mocks, DI containers.
   - **Tier 3 (Custom Infra):** `[MemberData]`, `[ClassData]`, `[TestCaseSource]`, `ITestCaseOrderer` / `ITestMethodOrderer`, `ITestOutputHelper`, `IAsyncLifetime`.

## Stage 2: Pilot Migration (1 Project or 1 Feature Folder)

Pick a small test assembly (or start with Tier 1 + 1 Tier 2 file):
1. Update `.csproj` packages (`ZeUnit`, `ZeUnit.TestAdapter`, `Microsoft.NET.Test.Sdk`, plus `ZeUnit.Lamar` / `ZeUnit.Autofac` / `ZeUnit.FakeItEasy` as needed).
2. Migrate the pilot files using [xUnit to ZeUnit](./xunit-to-zeunit.md) or [NUnit to ZeUnit](./nunit-to-zeunit.md).
3. Run `dotnet test` and confirm **exact parity** with the pilot subset's baseline counts.

## Stage 3: Full Suite Conversion

Convert remaining projects category by category:
1. Replace namespaces (`using ZeUnit;`, `using ZeUnit.Assertions;`, `using ZeUnit.Binders;`).
2. Convert class constructors, DI composers, and `ReEntrySuite` lifecycles first so tests compile as you convert methods.
3. Convert test methods (`Fact`, `Task<Fact>`, `IEnumerable<Fact>`), assertions, `[InlineData]`, `[DependsOn]`, and `[Skip]` / `Is.Skipped`.
4. Ensure all helper methods on test classes that return `Fact`-family types are `private` or `internal`.

## Stage 4: Parity & Hygiene Verification

1. **Zero leftover legacy references** (check no stray xUnit/NUnit attributes or `using` statements remain):
   ```bash
   grep -rnE "using (Xunit|NUnit)|\[(Fact|Theory|Test|TestFixture|TestCase|TestCaseSource|MemberData|ClassData|OneTimeSetUp|SetUp|TearDown|Ignore|Order|DependsOnTest)\]|Assert\.(That|Equal|True|False|Throws)" <migrated-dir>
   ```
2. **Verify no silently discarded assertions**:
   Review `Assert.Multiple` and multi-assertion methods to ensure every check is either chained on `Fact<T>` or `yield return`ed in `IEnumerable<Fact>`.
3. **Run full test suite and compare counts**:
   ```bash
   dotnet build <Solution.sln>
   dotnet test <TestProject.csproj> --no-build
   ```
   Confirm:
   - `Total` == Phase 1 `Total`
   - `Passed` == Phase 1 `Passed`
   - `Skipped` == Phase 1 `Skipped`
   - `Failed` == `0`

## Stage 5: Proposed Post-Migration ZeUnit Modernization

Once parity is 100% green, evaluate which migrated tests benefit from ZeUnit's native architecture:

| Migrated Pattern | Proposed ZeUnit Modernization | Expected Benefit |
|---|---|---|
| `[MemberData]` / `[TestCaseSource]` reading files | Replace with `[LoadFiles]` / `[LoadFileGroups]` + `[ExtensionFilter]` | Eliminates file enumeration boilerplate; new files auto-become tests. |
| Manual `ContainerBuilder` / `ServiceRegistry` fixtures | Replace with `[AutofacModule<T>]` / `[LamarContainer(typeof(T))]` + `[Fakes]` | Declarative partial DI + automatic disposal. |
| Large `[InlineData]` tables or CSV/JSON cases | Create a domain-specific `IZeMethodBinder` | Named test cases (`MethodBinderInfo.Key`) + deferred loading. |
| `ITestOutputHelper` diagnostic dumps / visual outputs | Attach `ReviewArtifactAssert` / `Fact<T>` + custom `IZeReporter` (`ZeUnit.Story`) | Produces reviewable HTML/Markdown packs for PR & human validation. |
