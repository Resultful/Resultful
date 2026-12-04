---
type: decision
title: "An error can record where it was created, opt-in"
description: "Error.CaptureStackTraces turns on a stack captured in Error's constructor; Origin() returns it. It rides on the leaf, so unions, copies and Validation keep it, and it is never compared, printed or written to a wire."
status: proposed
tags: [resultful, decision, errors, diagnostics]
decided:
  by:
  at:
generated:
  by: claude-opus-5.5
  at: 2026-12-04
---

# 26. An error can record where it was created, opt-in

**Proposed.** A spike on top of stack 27b. Code: `src/Resultful/Error.cs`. Tests:
`tests/Resultful.Tests/ErrorOriginTests.cs`, and `A_recorded_stack_is_never_written` in the Text.Json wire tests.

An exception tells you where it was thrown. An `Error` tells you only its message, context and causes, so a failure
that comes up five `Bind`s later from a shared helper is hard to place. This lets development and diagnosis builds
record the stack where each error was created, without changing any signature.

## Proposed

1. **`Error.CaptureStackTraces`**, a static `bool`, off by default. It starts from the AppContext switch
   `Resultful.Error.CaptureStackTraces` (set it in the project with a `RuntimeHostConfigurationOption`, or in
   `runtimeconfig.json`), and can be set at start-up.
2. **The stack is captured in `Error`'s constructor**, `new StackTrace(1, fNeedFileInfo: true)`. That constructor runs
   for every leaf, whether the application or the core creates it. The compiler's copy constructor doesn't run it,
   so a copy made with `with` or `WithContext` keeps the original stack: it still says where the failure started.
3. **`Error.Origin()` returns it**, or `null`. It's a method, not a property, so `System.Text.Json`, ProblemDetails,
   GraphQL error types and structured loggers, which read every public property, never write it. The spike found
   that as a property it reached the JSON output at once (two wire tests failed).
4. **It isn't part of equality, the hash code or `ToString`.** Two errors that differ only in where they were created
   are equal, so tests and laws are unaffected by turning it on.
5. **The core's own construction frames are hidden** with `[StackTraceHidden]` on `net10.0` and later: `Error`'s
   constructor, `Error.From`, `MessageError`'s constructor, `ValidationFailed<T>`'s constructor and both
   `Fail(string)` methods. A leaf's trace starts at the leaf's constructor and then its caller; an error the core
   creates from a message starts at the caller of `Fail`.

## Error unions: no wrapper

A C# 15 union holds its leaf by reference, so a `Result<T, OrderError>` already carries the leaf's stack, reached
through `IErrorUnion.Error` (or the union's `Value`). Nothing about unions changes: not the generator, the shapes,
`Wrap`, `Cases` or the zero check.

A wrapper (`Traced<TError>`, or an `Error<TUnion>` record that boxes the union) was considered and rejected:

- it adds a user-defined conversion, and decision 17 point 1 already notes that leaf → union → result doesn't chain;
- every `switch` would go through the wrapper, and the generator, the shapes and the JSON case registry would have
  to learn it;
- it makes tracing a decision you write into each signature, when it's a decision about how the app runs (on in
  development and staging, off in production);
- widening a union into `Result<T>` is already solved by `IErrorUnion.Error`.

A wrapper still fits one case, a `TError` that isn't an `Error` (`Result<T, string>`, an enum), which has no base to
record a stack on. That's left to users.

## What it costs

Measured with a `Stopwatch` loop on `net10.0` in a cloud container. These are indicative numbers, not
BenchmarkDotNet:

| Creating one error | Time | Allocated |
|---|---|---|
| Capture off | 27 ns | 56 B (the record itself) |
| Capture on, shallow stack | 6.5 µs | 3.9 KB |
| Capture on, 30 frames deeper | 21.9 µs | 30.7 KB |
| Capture on, then `Origin().ToString()` | 7.0 µs | |

Capturing costs what an exception's stack costs, so it's for development and diagnosis, not on by default in
production. Off, the cost is one read of a static field per error.

## Known limits

- **`await`:** like `new StackTrace()` anywhere, the stack after an `await` holds only the frames since the method
  resumed. Exceptions get past this by stitching traces when they are rethrown, which an error, never thrown, can't.
- **Cached errors:** a `static readonly` error records the stack of its static initializer, which is true but not
  where it was returned. Create errors where they happen if you want the stack.
- **Read back from JSON:** an error read back records the stack of the reader, because the stack is never on the
  wire.
- **Native AOT:** method names appear only with `StackTraceSupport` on (the default).
- **No feature switch for trimming yet:** a settable static can't be a `[FeatureSwitchDefinition]`. If size matters,
  a later step can make the AppContext switch the only way in and let the trimmer remove the capture.

## Next steps, if accepted

- `Resultful.Diagnostics` (stack 21): `LogFailure` and `RecordFailure` write each leaf's `Origin()` in `Causes()`
  order, as an `exception.stacktrace`-style tag on the Activity and in the log state.
- The generator forwards `Origin()` on error unions, beside `Message` and `Cause`, so `union.Origin()` works without
  `.Error` (adds one member to a union's budget).
- `Result.Try` leaves the exception on the error the caller builds; documentation suggests keeping it as the
  error's cause, or a property, rather than capturing a second stack.
- A BenchmarkDotNet run in `benchmarks/` before the decision is accepted.
