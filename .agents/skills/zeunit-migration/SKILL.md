---
name: zeunit-migration
description: >-
  Convert existing xUnit (v2 or v3/4.x) and NUnit (3, 4, or 5.x) .NET test
  suites to ZeUnit. Use when migrating projects or test files from xUnit or
  NUnit to ZeUnit, planning a phased conversion, mapping assertions, theories,
  fixtures, DI containers, ordering, and skips, or validating 100% test-count
  parity after migration.
---

# Migrating xUnit & NUnit Suites to ZeUnit

Migrating from xUnit or NUnit to ZeUnit is a shift from **imperative throwing assertions + runner attributes** to **functional `Fact`-returning methods + composable class/method builders**.

## Proposed Phased Migration Workflow

Execute migrations in 6 stages so parity is verifiable at every step:

1. **Inventory & Baseline**: Run `dotnet test` on the existing suite and record exact `Total`, `Passed`, `Skipped`, and `Failed` counts per project/category. Inventory fixtures (`IClassFixture`, `[OneTimeSetUp]`), DI containers, dynamic data sources (`[MemberData]`, `[TestCaseSource]`), ordering (`[Order]`, `[DependsOnTest]`, `ITestCaseOrderer`/`ITestMethodOrderer`), skips, mocks, and file I/O.
2. **Project & Package Migration**: Replace xUnit/NUnit packages with `ZeUnit`, `ZeUnit.TestAdapter`, and `Microsoft.NET.Test.Sdk` (plus `ZeUnit.Lamar`, `ZeUnit.Autofac`, `ZeUnit.FakeItEasy`, or `ZeUnit.Story` where applicable). If migrating from xUnit v3, remove `<OutputType>Exe</OutputType>` and `<IsTestingPlatformApplication>` so the project builds as a standard VSTest library. Keep `<None Update="..." CopyToOutputDirectory="..." />` for test data files.
3. **Class Lifecycle, Fixtures & DI Migration**: Convert constructors/teardown, shared fixtures, and DI setup into ZeUnit constructors, `IDisposable`, `ReEntrySuite`, `[Only]`, and Class Composers.
4. **Test Methods, Assertions, Data, Ordering & Skips**: Convert `void`/`Task` tests into `Fact`/`Task<Fact>`/`IEnumerable<Fact>` returning methods, convert every assertion without dropping intermediate statements, map data attributes/sources, convert ordering to `[DependsOn]`, and map skips to `[Skip]` / `Is.Skipped(...)`.
5. **Verify 100% Parity**: Build and run `dotnet test --no-build`. Confirm `Total`, `Passed`, `Skipped`, and `Failed = 0` match the Phase 1 baseline, and grep for leftover xUnit/NUnit references.
6. **Post-Migration ZeUnit Modernization (Proposed)**: Once parity is green, optionally upgrade imperative file loops and hand-rolled container fixtures into idiomatic ZeUnit `[LoadFile]`/`[LoadFileGroups]` file-first binders, partial DI + `[Fakes]`, or reviewable `IZeReporter` reports.

## Top Conversion Pitfalls to Avoid

1. **Silently dropped assertions**: In xUnit/NUnit, `Assert.NotNull(x); Assert.Equal(4, x);` throws on failure. In ZeUnit, `x.IsNotNull(); return x.Is(4);` **discards** the first `Fact`! Either chain (`x.IsNotNull().IsType<int>().Is(4)`) or return `IEnumerable<Fact>` with `yield return`.
2. **Missing `public` visibility**: Both the test class and test methods must be `public`, and test methods must be instance (non-`static`) methods.
3. **`async void` tests**: Always convert `async Task` tests to `async Task<Fact>`.
4. **NUnit default shared-instance vs. ZeUnit transient-instance**: NUnit reuses one fixture instance across tests in a class by default; ZeUnit creates a **new instance per test** by default (`TransientLifecycleFactory`). Any NUnit class relying on instance fields mutated across tests must inherit `ReEntrySuite` (or use `[Only]` / a Class Composer).
5. **NUnit sequential default vs. ZeUnit concurrent waves**: NUnit runs tests sequentially unless `[Parallelizable]` is set; ZeUnit runs independent tests in a wave concurrently (`ZeDependencyScheduler`). Add `[DependsOn(...)]` for ordered steps and avoid unsynchronized shared static state.
6. **`[InlineData]` vs. `[MemberData]` / `[TestCaseSource]`**: Literal arrays/primitives map 1:1 to ZeUnit's `[InlineData]`; dynamic `IEnumerable<object[]>` / `TestCaseData` sources require either a custom `IZeMethodBinder` or a file-first `[LoadFiles]` / `[LoadFileGroups]` binder.
7. **Helper methods returning `Fact`**: Any `public` instance method returning `Fact`, `Task<Fact>`, `IEnumerable<Fact>`, or `IObservable<Fact>` is treated as a test. Mark test helpers `private` or `internal`.
8. **Assertion chaining on `Assert.Multiple`**: Convert `Assert.Multiple(...)` blocks into `IEnumerable<Fact>` methods using `yield return` so every assertion executes and reports independently.

## Detailed Conversion Guides

| Document | Scope |
|---|---|
| [xUnit to ZeUnit Guide](./references/xunit-to-zeunit.md) | Complete conversion reference for xUnit v2 (`2.x`) and xUnit v3 (`3.x`/`4.x`) including `Assert.*`, `[Theory]`, `IClassFixture`, `ICollectionFixture`, `ITestMethodOrderer`, `ParallelMode`, `ITestOutputHelper`, and full before/after examples. |
| [NUnit to ZeUnit Guide](./references/nunit-to-zeunit.md) | Complete conversion reference for NUnit `3.x`, `4.x`, and `5.x` including Constraint Model (`Assert.That`), `[TestCase]`, `[TestCaseSource]`, `[SetUp]`/`[OneTimeSetUp]`, `[Order]`/`[DependsOnTest]`, `Assert.Multiple`, and full before/after examples. |
| [Proposed Migration Plan & Checklist](./references/migration-checklist.md) | Phased rollout proposal, pre/post audit commands, parity gate checks, and modernization decision matrix. |
