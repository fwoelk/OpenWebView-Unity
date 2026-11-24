# Tests live inside the package, gated by UNITY_INCLUDE_TESTS

The package's EditMode tests sit in `Tests/Editor/` next to the code they cover, rather than in the
project's `Assets/Tests/`. Unity treats embedded packages as "in development" and compiles their test
assemblies without a `testables` entry, so the harness needs no project configuration — and the tests
travel with the package source instead of silently detaching from it when it is opened as a dependency.

Consumers must never compile them: the test assembly references `UnityEngine.TestRunner` /
`UnityEditor.TestRunner`, targets the Editor only, and is guarded by `UNITY_INCLUDE_TESTS`. A project
that adds the package by git URL gets the runtime assembly only, since package tests are compiled only
for packages listed in `testables`.

Consequences: the package now ships test code and `NUnit` references it cannot use at runtime, so the
guard is load-bearing and must not be dropped; and the tests are only as good as `scripts/run-editmode-tests.sh`,
which is what CI (a follow-up issue) is expected to call.
