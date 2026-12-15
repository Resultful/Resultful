---
type: decision
title: "One shape per operation, before 0.2 is stable"
description: "Sync and async twins, open and closed styles, and VoidResult and Result take the same arguments under the same name; Option Unroll is all or nothing."
status: stable
tags: [resultful, decision, api]
decided:
  by: human:rtkelly13
  at: 2026-12-15
generated:
  by: claude-opus-5.5
  at: 2026-12-15
---

# 27. One shape per operation, before 0.2 is stable

Nothing stable has shipped: nuget.org has only `0.2.0` alphas and betas. Breaking a name or a shape is
cheapest now, so `0.2.0-beta09` fixes every place where the same operation differs by style or by
sync and async.

## Option `Unroll` is all or nothing

```
before  [Some 1, None, Some 3] ──Unroll──▶ Some [1, 3]   None skipped, never None
after   [Some 1, None, Some 3] ──Unroll──▶ None          as Result Unroll fails on one failure
        [Some 1, Some 3]       ──Unroll──▶ Some [1, 3]
        [Some 1, None, Some 3] ──Values──▶ [1, 3]        new: the values that are there
```

## Every async reduce has a sync twin

```
[Ok 1, Ok 2]   ──TryReduce(+)──▶ Some (Ok 3)
[Ok 1, Fail e] ──TryReduce(+)──▶ Some (Fail e)
[]             ──TryReduce(+)──▶ None              where Reduce throws
```

`TryReduce` and `TryReduceUntil` are added over `Result<T>` and `Result<T, TError>`. The merge
overload takes `(mergeFunc, aggrFunc)`, as `Reduce` and `ReduceAsync` do; `TryReduceAsync` is
reordered to match.

## A method that returns a task ends in `Async`

```
before  Result<Task<T>>.Unwrap()      Result<Task<T>, TError>.UnwrapAsync()
after   Result<Task<T>>.UnwrapAsync() Result<Task<T>, TError>.UnwrapAsync()
```

## No type parameter the caller can't use

Eleven `Task<VoidResult>` extensions (`Match`, `MatchAsync`, `Switch`, `SwitchAsync`, `ToOneOf`) and
`Result<Task>.Unwrap` declared a `T` that no argument used. It couldn't be inferred, so every call
named a type that meant nothing (`Match<Unit, int>(...)`). The `T` is gone.

## `Unit` stays, and every success callback takes it

```
VoidResult.Map       (Unit → TResult)
VoidResult.Map2      (Unit → TResult)
VoidResult.Map2Async (Unit → Task<TResult>)   was (() → Task<TResult>), the one exception
```

A `VoidResult` success callback takes `Unit` and is written `_ => ...`. Dropping the argument was
considered: `_` always means discard in C#, while `()` has several meanings, so `_ =>` is the less
noisy form. `Then` stays beside `Bind` for running several steps.
