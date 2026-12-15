---
name: High coverage TDD
description: >-
  Use when writing or reviewing tests that must reach 96%+ line and branch
  coverage with full edge-case testing, or when a PR needs a coverage gate in
  CI.
---
# High coverage TDD (96%+ with edge cases)

Goal: 96% or more **line and branch** coverage, reached through meaningful tests, never through coverage gaming. Coverage is the floor; edge-case completeness is the real target.

## Rules
1. **Red, green, refactor.** Write a failing test first and watch it fail for the right reason. Then write the minimum code to pass, then refactor with tests green.
2. **Branch coverage, not just lines.** Measure both. Every `if`, `else`, `switch` case, early return, `catch` and short-circuit `&&`/`||` needs a test on each side.
3. **Every test asserts behavior.** A test with no assertion, or one that only checks "no exception", doesn't count. Assert outputs, state changes, raised errors and side effects.
4. **Mock only at boundaries** (network, clock, filesystem, randomness). Use real code everywhere else.
5. **No coverage gaming.** Never add `# pragma: no cover` or `istanbul ignore`, or exclude files, just to reach the number. Any exclusion needs a written reason in the PR, for example generated code or a platform-only branch.
6. **Mutation testing on critical modules** (money, auth, data integrity): run `mutmut` (Python), `Stryker` (JS/TS/C#) or `PIT` (Java) and aim for at least 80% killed mutants. That proves the assertions actually catch bugs.

## Edge-case checklist (go through it for every public function)
- **Empty or missing:** `None`/`null`/`undefined`, empty string, empty list/dict/set, whitespace-only string.
- **Boundaries:** 0, 1, -1, max/min int, exactly at a threshold, and off by one on each side (for example `age=17,18,19` for a `>=18` rule).
- **Size:** a single element, many elements, very large input (performance or recursion depth), duplicates.
- **Types and format:** wrong type, malformed input (bad JSON, date or email), unicode, emoji, very long strings, special characters, injection strings.
- **Numbers:** floats and precision, NaN/Infinity, negative values, division by zero, currency rounding.
- **Time:** timezones, DST changes, leap years, end of month, epoch, future versus past dates.
- **State:** called twice (idempotency), out-of-order calls, already-deleted or not-found records, concurrent access and race conditions.
- **Failures:** every raised error path, dependency timeouts, partial failures, retries, rollback.
- **Contracts:** fail fast on bad input at the entry point, with a clear error message, and test that it does.

## Workflow
1. Read the code under test and list its branches and contract (inputs, outputs, errors).
2. Write the edge-case matrix from the checklist. Use parametrized tests (`pytest.mark.parametrize`, `test.each`, table-driven tests in Go).
3. Use property-based tests for pure logic: `hypothesis` (Python), `fast-check` (JS/TS), `gopter`/`rapid` (Go).
4. Run coverage with branches enabled and read the uncovered lines report. For each gap, add a behavior test, or delete the dead code if it can't be reached.
5. Refactor tests for readability: one behavior per test, and names like `test_<unit>_<condition>_<expected>`.

## Coverage commands
- Python: `pytest --cov=<pkg> --cov-branch --cov-report=term-missing --cov-fail-under=96`
- JS/TS (Jest): `coverageThreshold: { global: { lines: 96, branches: 96, functions: 96, statements: 96 } }`. Vitest: the same thresholds under `test.coverage.thresholds`.
- Go: `go test ./... -covermode=atomic -coverprofile=c.out`, then fail CI if `go tool cover -func=c.out` reports a total below 96%.
- Java: JaCoCo `check` rule with LINE and BRANCH `COVEREDRATIO` minimum `0.96`.

## CI gate
- Fail the build when overall coverage drops below 96%.
- Also gate the **diff**: new and changed lines need at least 96% coverage (`diff-cover --fail-under=96`, or a Codecov/Coveralls patch target), so old code can't hide new gaps.
- Run mutation tests nightly or on PRs that touch critical modules.

## Review checklist
- Did each new test fail before the fix?
- Are all checklist edge cases covered or explicitly not applicable?
- Are both branch sides tested?
- Are there no assertion-free tests and no unjustified coverage exclusions?
- Do coverage and mutation scores meet the gates?
