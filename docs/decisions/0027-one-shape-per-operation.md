---
type: decision
title: "One shape per operation, before 0.2 is stable"
description: "Sync and async twins, open and closed styles, and VoidResult and Result take the same arguments under the same name; Option sequences are all or nothing; a failure always has its errors."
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

## Option sequences are all or nothing

```
before  [Some 1, None, Some 3] ──Unroll──────────▶ Some [1, 3]   None skipped
        [Some 1, None, Some 3] ──ReduceUntil(+)──▶ Some 1        stopped, kept what it had
        [Some 1, None, Some 3] ──Fold(Some 0, +)─▶ Some 4        None skipped
after   [Some 1, None, Some 3] ──any of them─────▶ None          as one failure fails a result sequence
        [Some 1, None, Some 3] ──Values──────────▶ [1, 3]        new: the values that are there
```

`Unroll`, `WhenAll`, `ReduceUntil`, `Fold` and `FoldUntil` (and their `Async` forms) follow `Reduce`
and `TryReduce`, which already returned None for a None item. The `Fold` and `FoldUntil` overloads
with a plain seed returned `TResult`, so they couldn't say None; they are removed, and
`values.Values().Fold(seed, f)` does what they did. `FoldUntil` still stops when its function
returns None, keeping what it combined: that is the "until", not a missing item.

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

## A failure always has its errors

```
before  Result.Fail<int>((string[])null)   ──▶ Fail null     Result.Fail((string[])null) ──▶ Fail []
after   Result.Fail<int>((string[])null)   ──▶ throws ArgumentNullException, as every Fail does
```

A failure with no errors tells the caller nothing, and a `null` list is a bug where it's made. Every
`Fail` overload and the `string[]` and `List<string>` conversions to `VoidResult` throw for `null`;
the `Unit` conversions still accept it, because a `null` `Unit` is a success. Every public method
checks its arguments (CA1062 is on, with `ThrowIfDefault` as the check).

## Same behaviour wherever the operation appears

```
VoidResult.SwitchAsync(ok, error)          ──▶ Task            was void: the callback's task was dropped
default(VoidResult).Match(u => u, ...)     ──▶ Unit.Value      was null
[] of VoidResult<TError> ──ReduceUntil──▶ Ok                  as [] of VoidResult; it threw
```

## Names say what they do

```
Option<T>.Cast<TCast>()               casts the value    was CastError
VoidResult<TError>.CastError<TCast>() casts the error    was Cast
IEnumerable<Option<T>>.ReduceUntilAsync(async f)         was ReduceUntil
```

The static `Result.DiscardErrorAsync(Result<T, TError>, Func<TError, Task>)` duplicated the instance
method and made calls ambiguous; it is removed.
