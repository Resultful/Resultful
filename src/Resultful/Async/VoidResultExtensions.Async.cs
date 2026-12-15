using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Resultful.Utils;
using TaskExt;
using OneOf;
using OneOf.Types;

namespace Resultful
{
    public static partial class Result
    {
        //ToOneOf
        /// <summary>Awaits <paramref name="value"/>, then returns the result as a <c>OneOf</c>: <c>T0</c> is the <see cref="Unit"/> of a success, <c>T1</c> is the errors.</summary>
        /// <param name="value">The task that produces the result.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── ToOneOf() ──▶ T0 Unit.Value
        /// Fail ["sold out"] ── ToOneOf() ──▶ T1 ["sold out"]
        /// </code>
        /// </remarks>
        public static Task<OneOf<Unit, IEnumerable<string>>> ToOneOf(this Task<VoidResult> value)
            => value.Map(x => x.ToOneOf());

        /// <summary>Awaits <paramref name="value"/>, then returns the result as a <c>OneOf</c>: <c>T0</c> is the <see cref="Unit"/> of a success, <c>T1</c> is the error.</summary>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── ToOneOf() ──▶ T0 Unit.Value
        /// Fail "sold out" ── ToOneOf() ──▶ T1 "sold out"
        /// </code>
        /// </remarks>
        public static Task<OneOf<Unit, TError>> ToOneOf<TError>(this Task<VoidResult<TError>> value)
            => value.Map(x => x.ToOneOf());

        //Switch on Task<Result<T>>
        /// <summary>Awaits <paramref name="value"/>, then calls <paramref name="successFunc"/> with <see cref="Unit.Value"/> on success, or <paramref name="errorFunc"/> with the errors on failure.</summary>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="successFunc">Called on success.</param>
        /// <param name="errorFunc">Called with the errors on failure.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── Switch(successFunc, errorFunc) ──▶ successFunc(Unit.Value) runs    (errorFunc not called)
        /// Fail ["sold out"] ── Switch(successFunc, errorFunc) ──▶ errorFunc(["sold out"]) runs    (successFunc not called)
        /// </code>
        /// </remarks>
        public static Task Switch(this Task<VoidResult> value, Action<Unit> successFunc, Action<IEnumerable<string>> errorFunc)
            => value.Discard(item => item.Switch(
                successFunc.ThrowIfDefault(nameof(successFunc)),
                errorFunc.ThrowIfDefault(nameof(errorFunc))));

        /// <summary>Awaits <paramref name="value"/>, then calls <paramref name="successFunc"/> with <see cref="Unit.Value"/> on success, or <paramref name="errorFunc"/> with the errors on failure, and returns a task that completes when the call's task does.</summary>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="successFunc">Called on success.</param>
        /// <param name="errorFunc">Called with the errors on failure.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── SwitchAsync(successFunc, errorFunc) ──▶ await successFunc(Unit.Value)    (errorFunc not called)
        /// Fail ["sold out"] ── SwitchAsync(successFunc, errorFunc) ──▶ await errorFunc(["sold out"])    (successFunc not called)
        /// </code>
        /// </remarks>
        public static Task SwitchAsync(this Task<VoidResult> value, Func<Unit, Task> successFunc, Func<IEnumerable<string>, Task> errorFunc)
            => value.DiscardAsync(item => item.Match(
                successFunc.ThrowIfDefault(nameof(successFunc)),
                errorFunc.ThrowIfDefault(nameof(errorFunc))));

        //Match on Task<Option<T>>
        /// <summary>Awaits <paramref name="value"/>, then calls <paramref name="successFunc"/> with <see cref="Unit.Value"/> on success, or <paramref name="errorFunc"/> with the errors on failure, and returns its task.</summary>
        /// <typeparam name="TResult">The type both functions return.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="successFunc">Called on success.</param>
        /// <param name="errorFunc">Called with the errors on failure.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── MatchAsync(successFunc, errorFunc) ──▶ await successFunc(Unit.Value)    (errorFunc not called)
        /// Fail ["sold out"] ── MatchAsync(successFunc, errorFunc) ──▶ await errorFunc(["sold out"])    (successFunc not called)
        /// </code>
        /// </remarks>
        public static Task<TResult> MatchAsync<TResult>(this Task<VoidResult> value, Func<Unit, Task<TResult>> successFunc, Func<IEnumerable<string>, Task<TResult>> errorFunc)
            => value.Bind(item => item.MatchAsync(
                successFunc.ThrowIfDefault(nameof(successFunc)),
                errorFunc.ThrowIfDefault(nameof(errorFunc))));

        /// <summary>Awaits <paramref name="value"/>, then calls <paramref name="successFunc"/> with <see cref="Unit.Value"/> on success, or <paramref name="errorFunc"/> with the errors on failure, and returns what it returns.</summary>
        /// <typeparam name="TResult">The type both functions return.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="successFunc">Called on success.</param>
        /// <param name="errorFunc">Called with the errors on failure.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── Match(successFunc, errorFunc) ──▶ successFunc(Unit.Value)    (errorFunc not called)
        /// Fail ["sold out"] ── Match(successFunc, errorFunc) ──▶ errorFunc(["sold out"])    (successFunc not called)
        /// </code>
        /// </remarks>
        public static Task<TResult> Match<TResult>(this Task<VoidResult> value, Func<Unit, TResult> successFunc, Func<IEnumerable<string>, TResult> errorFunc)
            => value.Map(item => item.Match(
                successFunc.ThrowIfDefault(nameof(successFunc)),
                errorFunc.ThrowIfDefault(nameof(errorFunc))));

        //Switch on Task<Result<T, TError>>
        /// <summary>Awaits <paramref name="value"/>, then calls <paramref name="successFunc"/> with <see cref="Unit.Value"/> on success, or <paramref name="errorFunc"/> with the error on failure.</summary>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="successFunc">Called on success.</param>
        /// <param name="errorFunc">Called with the error on failure.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── Switch(successFunc, errorFunc) ──▶ successFunc(Unit.Value) runs    (errorFunc not called)
        /// Fail "sold out" ── Switch(successFunc, errorFunc) ──▶ errorFunc("sold out") runs      (successFunc not called)
        /// </code>
        /// </remarks>
        public static Task Switch<TError>(this Task<VoidResult<TError>> value, Action<Unit> successFunc, Action<TError> errorFunc)
            => value.Discard(item => item.Switch(
                successFunc.ThrowIfDefault(nameof(successFunc)),
                errorFunc.ThrowIfDefault(nameof(errorFunc))));

        /// <summary>Awaits <paramref name="value"/>, then calls <paramref name="successFunc"/> with <see cref="Unit.Value"/> on success, or <paramref name="errorFunc"/> with the error on failure, and returns a task that completes when the call's task does.</summary>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="successFunc">Called on success.</param>
        /// <param name="errorFunc">Called with the error on failure.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── SwitchAsync(successFunc, errorFunc) ──▶ await successFunc(Unit.Value)    (errorFunc not called)
        /// Fail "sold out" ── SwitchAsync(successFunc, errorFunc) ──▶ await errorFunc("sold out")      (successFunc not called)
        /// </code>
        /// </remarks>
        public static Task SwitchAsync<TError>(this Task<VoidResult<TError>> value, Func<Unit, Task> successFunc, Func<TError, Task> errorFunc)
            => value.DiscardAsync(item => item.Match(
                successFunc.ThrowIfDefault(nameof(successFunc)),
                errorFunc.ThrowIfDefault(nameof(errorFunc))));

        //Match on Task<Result<T, TError>>
        /// <summary>Awaits <paramref name="value"/>, then calls <paramref name="successFunc"/> with <see cref="Unit.Value"/> on success, or <paramref name="errorFunc"/> with the error on failure, and returns its task.</summary>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <typeparam name="TResult">The type both functions return.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="successFunc">Called on success.</param>
        /// <param name="errorFunc">Called with the error on failure.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── MatchAsync(successFunc, errorFunc) ──▶ await successFunc(Unit.Value)    (errorFunc not called)
        /// Fail "sold out" ── MatchAsync(successFunc, errorFunc) ──▶ await errorFunc("sold out")      (successFunc not called)
        /// </code>
        /// </remarks>
        public static Task<TResult> MatchAsync<TError, TResult>(this Task<VoidResult<TError>> value, Func<Unit, Task<TResult>> successFunc, Func<TError, Task<TResult>> errorFunc)
            => value.Bind(item => item.MatchAsync(
                successFunc.ThrowIfDefault(nameof(successFunc)),
                errorFunc.ThrowIfDefault(nameof(errorFunc))));

        /// <summary>Awaits <paramref name="value"/>, then calls <paramref name="successFunc"/> with <see cref="Unit.Value"/> on success, or <paramref name="errorFunc"/> with the error on failure, and returns what it returns.</summary>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <typeparam name="TResult">The type both functions return.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="successFunc">Called on success.</param>
        /// <param name="errorFunc">Called with the error on failure.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── Match(successFunc, errorFunc) ──▶ successFunc(Unit.Value)    (errorFunc not called)
        /// Fail "sold out" ── Match(successFunc, errorFunc) ──▶ errorFunc("sold out")      (successFunc not called)
        /// </code>
        /// </remarks>
        public static Task<TResult> Match<TError, TResult>(this Task<VoidResult<TError>> value, Func<Unit, TResult> successFunc, Func<TError, TResult> errorFunc)
            => value.Map(item => item.Match(
                successFunc.ThrowIfDefault(nameof(successFunc)),
                errorFunc.ThrowIfDefault(nameof(errorFunc))));

        //MapAsync on VoidResult<TError>
        /// <summary>Awaits <paramref name="value"/>, then: on success, returns the value <paramref name="mapFunc"/> gives as a success. A failure keeps the error and <paramref name="mapFunc"/> isn't called.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="mapFunc">Gives the new value. Its argument is the success's <see cref="Unit"/>.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── Map(_ =&gt; 3) ──▶ Ok 3
        /// Fail "sold out" ── Map(_ =&gt; 3) ──▶ Fail "sold out"    (mapFunc not called)
        /// </code>
        /// </remarks>
        public static Task<Result<TResult, TError>> Map<TResult, TError>(this Task<VoidResult<TError>> value, Func<Unit, TResult> mapFunc)
            => value.Map(item => item.Map(mapFunc));

        /// <summary>Awaits <paramref name="value"/>, then maps both sides: the value with <paramref name="mapFunc"/> on success, or the error with <paramref name="errorMapFunc"/> on failure.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <typeparam name="TErrorResult">The type of the new error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="errorMapFunc">Maps the error.</param>
        /// <param name="mapFunc">Gives the new value.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── Map2(f, _ =&gt; 3) ──▶ Ok 3                  (f not called)
        /// Fail "sold out" ── Map2(f, _ =&gt; 3) ──▶ Fail f("sold out")    (mapFunc not called)
        /// </code>
        /// </remarks>
        public static Task<Result<TResult, TErrorResult>> Map2<TResult, TError, TErrorResult>(this Task<VoidResult<TError>> value, Func<TError, TErrorResult> errorMapFunc, Func<Unit, TResult> mapFunc)
            => value.Map(item => item.Map2(errorMapFunc, mapFunc));

        /// <summary>Awaits <paramref name="value"/>, then: on success, awaits <paramref name="newValue"/> and returns its value as a success. A failure keeps the error, and <paramref name="newValue"/> isn't awaited.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="newValue">The task that gives the new value.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── MapAsync(task of 3) ──▶ Ok 3
        /// Fail "sold out" ── MapAsync(task of 3) ──▶ Fail "sold out"    (the task isn't awaited)
        /// </code>
        /// </remarks>
        public static Task<Result<TResult, TError>> MapAsync<TResult, TError>(this Task<VoidResult<TError>> value, Task<TResult> newValue)
            => value.Bind(item => item.MapAsync(newValue));

        /// <summary>Awaits <paramref name="value"/>, then: on success, returns <paramref name="mapFunc"/> as the success value. A failure keeps the error.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="mapFunc">The new value.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── Map(3) ──▶ Ok 3
        /// Fail "sold out" ── Map(3) ──▶ Fail "sold out"
        /// </code>
        /// </remarks>
        public static Task<Result<TResult, TError>> Map<TResult, TError>(this Task<VoidResult<TError>> value, TResult mapFunc)
            => value.Map(item => item.Map(mapFunc));

        /// <summary>Awaits <paramref name="value"/>, then: on success, returns the value <paramref name="bindFunc"/> gives as a success. A failure keeps the error and <paramref name="bindFunc"/> isn't called.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="bindFunc">Gives the new value. Its argument is the success's <see cref="Unit"/>.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── MapAsync(async _ =&gt; 3) ──▶ Ok 3
        /// Fail "sold out" ── MapAsync(async _ =&gt; 3) ──▶ Fail "sold out"    (bindFunc not called)
        /// </code>
        /// </remarks>
        public static Task<Result<T, TError>> MapAsync<T, TError>(this Task<VoidResult<TError>> value, Func<Unit, Task<T>> bindFunc)
            => value.Bind(item => item.MapAsync(bindFunc));

        /// <summary>Awaits <paramref name="value"/>, then maps both sides: the value with <paramref name="mapFunc"/> on success, or the error with <paramref name="errorMapFunc"/> on failure.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <typeparam name="TErrorResult">The type of the new error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="errorMapFunc">Maps the error.</param>
        /// <param name="mapFunc">Gives the new value.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── Map2Async(f, async _ =&gt; 3) ──▶ Ok 3                          (f not called)
        /// Fail "sold out" ── Map2Async(f, async _ =&gt; 3) ──▶ Fail (await f("sold out"))    (mapFunc not called)
        /// </code>
        /// </remarks>
        public static Task<Result<TResult, TErrorResult>> Map2Async<TResult, TError, TErrorResult>(this Task<VoidResult<TError>> value, Func<TError, Task<TErrorResult>> errorMapFunc, Func<Unit, Task<TResult>> mapFunc)
            => value.Bind(item => item.Map2Async(errorMapFunc, mapFunc));

        //MapAsync on VoidResult
        /// <summary>Awaits <paramref name="value"/>, then: on success, returns the value <paramref name="mapFunc"/> gives as a success. A failure keeps the errors and <paramref name="mapFunc"/> isn't called.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="mapFunc">Gives the new value. Its argument is the success's <see cref="Unit"/>.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── Map(_ =&gt; 3) ──▶ Ok 3
        /// Fail ["sold out"] ── Map(_ =&gt; 3) ──▶ Fail ["sold out"]    (mapFunc not called)
        /// </code>
        /// </remarks>
        public static Task<Result<TResult>> Map<TResult>(this Task<VoidResult> value, Func<Unit, TResult> mapFunc)
            => value.Map(item => item.Map(mapFunc));

        /// <summary>Awaits <paramref name="value"/>, then maps both sides: the value with <paramref name="mapFunc"/> on success, or the errors with <paramref name="errorMapFunc"/> on failure.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="errorMapFunc">Maps the errors.</param>
        /// <param name="mapFunc">Gives the new value.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── Map2(f, _ =&gt; 3) ──▶ Ok 3                    (f not called)
        /// Fail ["sold out"] ── Map2(f, _ =&gt; 3) ──▶ Fail f(["sold out"])    (mapFunc not called)
        /// </code>
        /// </remarks>
        public static Task<Result<TResult, TError>> Map2<TResult, TError>(this Task<VoidResult> value, Func<IEnumerable<string>, TError> errorMapFunc, Func<Unit, TResult> mapFunc)
            => value.Map(item => item.Map2(errorMapFunc, mapFunc));

        /// <summary>Awaits <paramref name="value"/>, then: on success, awaits <paramref name="newValue"/> and returns its value as a success. A failure keeps the errors, and <paramref name="newValue"/> isn't awaited.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="newValue">The task that gives the new value.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── MapAsync(task of 3) ──▶ Ok 3
        /// Fail ["sold out"] ── MapAsync(task of 3) ──▶ Fail ["sold out"]    (the task isn't awaited)
        /// </code>
        /// </remarks>
        public static Task<Result<TResult>> MapAsync<TResult>(this Task<VoidResult> value, Task<TResult> newValue)
            => value.Bind(item => item.MapAsync(newValue));

        /// <summary>Awaits <paramref name="value"/>, then: on success, returns <paramref name="newValue"/> as the success value. A failure keeps the errors.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="newValue">The new value.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── Map(3) ──▶ Ok 3
        /// Fail ["sold out"] ── Map(3) ──▶ Fail ["sold out"]
        /// </code>
        /// </remarks>
        public static Task<Result<T>> Map<T>(this Task<VoidResult> value, T newValue)
            => value.Map(item => item.Map(newValue));

        /// <summary>Awaits <paramref name="value"/>, then: on success, returns the value <paramref name="bindFunc"/> gives as a success. A failure keeps the errors and <paramref name="bindFunc"/> isn't called.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="bindFunc">Gives the new value. Its argument is the success's <see cref="Unit"/>.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── MapAsync(async _ =&gt; 3) ──▶ Ok 3
        /// Fail ["sold out"] ── MapAsync(async _ =&gt; 3) ──▶ Fail ["sold out"]    (bindFunc not called)
        /// </code>
        /// </remarks>
        public static Task<Result<T>> MapAsync<T>(this Task<VoidResult> value, Func<Unit, Task<T>> bindFunc)
            => value.Bind(item => item.MapAsync(bindFunc));

        /// <summary>Awaits <paramref name="value"/>, then maps both sides: the value with <paramref name="mapFunc"/> on success, or the errors with <paramref name="errorMapFunc"/> on failure.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="errorMapFunc">Maps the errors.</param>
        /// <param name="mapFunc">Gives the new value.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── Map2Async(f, async _ =&gt; 3) ──▶ Ok 3                            (f not called)
        /// Fail ["sold out"] ── Map2Async(f, async _ =&gt; 3) ──▶ Fail (await f(["sold out"]))    (mapFunc not called)
        /// </code>
        /// </remarks>
        public static Task<Result<TResult, TError>> Map2Async<TResult, TError>(this Task<VoidResult> value, Func<IEnumerable<string>, Task<TError>> errorMapFunc, Func<Unit, Task<TResult>> mapFunc)
            => value.Bind(item => item.Map2Async(errorMapFunc, mapFunc));

        //MapErrorAync on VoidResult
        /// <summary>Awaits <paramref name="value"/>, then: on failure, returns the error <paramref name="errorMapFunc"/> gives for the errors. A success keeps its value and <paramref name="errorMapFunc"/> isn't called.</summary>
        /// <typeparam name="TErrorResult">The type of the new error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="errorMapFunc">Maps the errors.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── MapError(f) ──▶ Ok    (f not called)
        /// Fail ["sold out"] ── MapError(f) ──▶ Fail f(["sold out"])
        /// </code>
        /// </remarks>
        public static async Task<VoidResult<TErrorResult>> MapError<TErrorResult>(this Task<VoidResult> value, Func<IEnumerable<string>, TErrorResult> errorMapFunc)
            => await value.Map(item => item.Map2(errorMapFunc, Id)).ConfigureAwait(false);

        /// <summary>Awaits <paramref name="value"/>, then: on failure, returns the error <paramref name="errorMapFunc"/> gives for the errors. A success keeps its value and <paramref name="errorMapFunc"/> isn't called.</summary>
        /// <typeparam name="TErrorResult">The type of the new error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="errorMapFunc">Maps the errors.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── MapErrorAsync(f) ──▶ Ok    (f not called)
        /// Fail ["sold out"] ── MapErrorAsync(f) ──▶ Fail (await f(["sold out"]))
        /// </code>
        /// </remarks>
        public static async Task<VoidResult<TErrorResult>> MapErrorAsync<TErrorResult>(this Task<VoidResult> value, Func<IEnumerable<string>, Task<TErrorResult>> errorMapFunc)
            => await value.Bind(item => item.Map2Async(errorMapFunc, Task.FromResult)).ConfigureAwait(false);

        //MapErrorAsync on VoidResult<Terror>
        /// <summary>Awaits <paramref name="value"/>, then: on failure, returns the error <paramref name="errorMapFunc"/> gives for the error. A success keeps its value and <paramref name="errorMapFunc"/> isn't called.</summary>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <typeparam name="TErrorResult">The type of the new error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="errorMapFunc">Maps the error.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── MapError(f) ──▶ Ok    (f not called)
        /// Fail "sold out" ── MapError(f) ──▶ Fail f("sold out")
        /// </code>
        /// </remarks>
        public static async Task<VoidResult<TErrorResult>> MapError<TError, TErrorResult>(this Task<VoidResult<TError>> value, Func<TError, TErrorResult> errorMapFunc)
            => await value.Map(item => item.MapError(errorMapFunc)).ConfigureAwait(false);

        /// <summary>Awaits <paramref name="value"/>, then: on failure, returns the error <paramref name="errorMapFunc"/> gives for the error. A success keeps its value and <paramref name="errorMapFunc"/> isn't called.</summary>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <typeparam name="TErrorResult">The type of the new error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="errorMapFunc">Maps the error.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── MapErrorAsync(f) ──▶ Ok    (f not called)
        /// Fail "sold out" ── MapErrorAsync(f) ──▶ Fail (await f("sold out"))
        /// </code>
        /// </remarks>
        public static Task<VoidResult<TErrorResult>> MapErrorAsync<TError, TErrorResult>(this Task<VoidResult<TError>> value, Func<TError, Task<TErrorResult>> errorMapFunc)
            => value.Bind(item => item.MapErrorAsync(errorMapFunc));

        /// <summary>Awaits <paramref name="value"/>, then: on failure, returns the error <paramref name="errorMapFunc"/> gives for the errors. A success keeps its value and <paramref name="errorMapFunc"/> isn't called.</summary>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="errorMapFunc">Maps the errors.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── MapError(f) ──▶ Ok    (f not called)
        /// Fail ["sold out"] ── MapError(f) ──▶ Fail f(["sold out"])
        /// </code>
        /// </remarks>
        public static Task<VoidResult> MapError(this Task<VoidResult> value, Func<IEnumerable<string>, IEnumerable<string>> errorMapFunc)
            => value.Map(item => item.MapError(errorMapFunc));

        /// <summary>Awaits <paramref name="value"/>, then: on failure, returns the error <paramref name="errorMapFunc"/> gives for the errors. A success keeps its value and <paramref name="errorMapFunc"/> isn't called.</summary>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="errorMapFunc">Maps the errors.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── MapErrorAsync(f) ──▶ Ok    (f not called)
        /// Fail ["sold out"] ── MapErrorAsync(f) ──▶ Fail (await f(["sold out"]))
        /// </code>
        /// </remarks>
        public static Task<VoidResult> MapErrorAsync(this Task<VoidResult> value, Func<IEnumerable<string>, Task<IEnumerable<string>>> errorMapFunc)
            => value.Bind(item => item.MapErrorAsync(errorMapFunc));

        //BindAsync on VoidResult<TError>
        /// <summary>Awaits <paramref name="value"/>, then: on success, returns what <paramref name="bindFunc"/> returns. A failure keeps the error and <paramref name="bindFunc"/> isn't called.</summary>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="bindFunc">Returns the next result. Its argument is the success's <see cref="Unit"/>.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── Bind(_ =&gt; Ok)              ──▶ Ok
        /// Ok              ── Bind(_ =&gt; Fail "declined") ──▶ Fail "declined"
        /// Fail "sold out" ── Bind(_ =&gt; Ok)              ──▶ Fail "sold out"    (bindFunc not called)
        /// </code>
        /// </remarks>
        public static Task<VoidResult<TError>> Bind<TError>(this Task<VoidResult<TError>> value, Func<Unit, VoidResult<TError>> bindFunc)
            => value.Map(item => item.Bind(bindFunc));

        /// <summary>Awaits <paramref name="value"/>, then: on success, returns what <paramref name="bindFunc"/> returns. A failure keeps the error and <paramref name="bindFunc"/> isn't called.</summary>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="bindFunc">Returns the next result. Its argument is the success's <see cref="Unit"/>.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── BindAsync(async _ =&gt; Ok)              ──▶ Ok
        /// Ok              ── BindAsync(async _ =&gt; Fail "declined") ──▶ Fail "declined"
        /// Fail "sold out" ── BindAsync(async _ =&gt; Ok)              ──▶ Fail "sold out"    (bindFunc not called)
        /// </code>
        /// </remarks>
        public static Task<VoidResult<TError>> BindAsync<TError>(this Task<VoidResult<TError>> value, Func<Unit, Task<VoidResult<TError>>> bindFunc)
            => value.Bind(item => item.BindAsync(bindFunc));

        //BindAsync on VoidResult
        /// <summary>Awaits <paramref name="value"/>, then: on success, returns what <paramref name="bindFunc"/> returns. A failure keeps the errors and <paramref name="bindFunc"/> isn't called.</summary>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="bindFunc">Returns the next result. Its argument is the success's <see cref="Unit"/>.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── Bind(_ =&gt; Ok)                ──▶ Ok
        /// Ok                ── Bind(_ =&gt; Fail ["declined"]) ──▶ Fail ["declined"]
        /// Fail ["sold out"] ── Bind(_ =&gt; Ok)                ──▶ Fail ["sold out"]    (bindFunc not called)
        /// </code>
        /// </remarks>
        public static Task<VoidResult> Bind(this Task<VoidResult> value, Func<Unit, VoidResult> bindFunc)
            => value.Map(item => item.Bind(bindFunc));

        /// <summary>Awaits <paramref name="value"/>, then: on success, returns what <paramref name="bindFunc"/> returns. A failure keeps the errors and <paramref name="bindFunc"/> isn't called.</summary>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="bindFunc">Returns the next result. Its argument is the success's <see cref="Unit"/>.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── BindAsync(async _ =&gt; Ok)                ──▶ Ok
        /// Ok                ── BindAsync(async _ =&gt; Fail ["declined"]) ──▶ Fail ["declined"]
        /// Fail ["sold out"] ── BindAsync(async _ =&gt; Ok)                ──▶ Fail ["sold out"]    (bindFunc not called)
        /// </code>
        /// </remarks>
        public static Task<VoidResult> BindAsync(this Task<VoidResult> value, Func<Unit, Task<VoidResult>> bindFunc)
            => value.Bind(item => item.BindAsync(bindFunc));

        //BindValueAsync on VoidResult<TError>
        /// <summary>Awaits <paramref name="value"/>, then: on success, returns what <paramref name="bindFunc"/> returns. A failure keeps the error and <paramref name="bindFunc"/> isn't called.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="bindFunc">Returns the next result. Its argument is the success's <see cref="Unit"/>.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── BindValue(_ =&gt; Ok 3)            ──▶ Ok 3
        /// Ok              ── BindValue(_ =&gt; Fail "declined") ──▶ Fail "declined"
        /// Fail "sold out" ── BindValue(_ =&gt; Ok 3)            ──▶ Fail "sold out"    (bindFunc not called)
        /// </code>
        /// </remarks>
        public static Task<Result<T, TError>> BindValue<T, TError>(this Task<VoidResult<TError>> value, Func<Unit, Result<T, TError>> bindFunc)
            => value.Map(item => item.BindValue(bindFunc));

        /// <summary>Awaits <paramref name="value"/>, then: on success, returns what <paramref name="bindFunc"/> returns. A failure keeps the error and <paramref name="bindFunc"/> isn't called.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="bindFunc">Returns the next result. Its argument is the success's <see cref="Unit"/>.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── BindValueAsync(async _ =&gt; Ok 3)            ──▶ Ok 3
        /// Ok              ── BindValueAsync(async _ =&gt; Fail "declined") ──▶ Fail "declined"
        /// Fail "sold out" ── BindValueAsync(async _ =&gt; Ok 3)            ──▶ Fail "sold out"    (bindFunc not called)
        /// </code>
        /// </remarks>
        public static Task<Result<T, TError>> BindValueAsync<T, TError>(this Task<VoidResult<TError>> value, Func<Unit, Task<Result<T, TError>>> bindFunc)
            => value.Bind(item => item.BindValueAsync(bindFunc));

        //BindValueAsync on VoidResult
        /// <summary>Awaits <paramref name="value"/>, then: on success, returns what <paramref name="bindFunc"/> returns. A failure keeps the errors and <paramref name="bindFunc"/> isn't called.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="bindFunc">Returns the next result. Its argument is the success's <see cref="Unit"/>.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── BindValue(_ =&gt; Ok 3)              ──▶ Ok 3
        /// Ok                ── BindValue(_ =&gt; Fail ["declined"]) ──▶ Fail ["declined"]
        /// Fail ["sold out"] ── BindValue(_ =&gt; Ok 3)              ──▶ Fail ["sold out"]    (bindFunc not called)
        /// </code>
        /// </remarks>
        public static Task<Result<T>> BindValue<T>(this Task<VoidResult> value, Func<Unit, Result<T>> bindFunc)
            => value.Map(item => item.BindValue(bindFunc));

        /// <summary>Awaits <paramref name="value"/>, then: on success, returns what <paramref name="bindFunc"/> returns. A failure keeps the errors and <paramref name="bindFunc"/> isn't called.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="bindFunc">Returns the next result. Its argument is the success's <see cref="Unit"/>.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── BindValueAsync(async _ =&gt; Ok 3)              ──▶ Ok 3
        /// Ok                ── BindValueAsync(async _ =&gt; Fail ["declined"]) ──▶ Fail ["declined"]
        /// Fail ["sold out"] ── BindValueAsync(async _ =&gt; Ok 3)              ──▶ Fail ["sold out"]    (bindFunc not called)
        /// </code>
        /// </remarks>
        public static Task<Result<T>> BindValueAsync<T>(this Task<VoidResult> value, Func<Unit, Task<Result<T>>> bindFunc)
            => value.Bind(item => item.BindValueAsync(bindFunc));

        //TeeAsync on VoidResult<TError>
        /// <summary>Awaits <paramref name="value"/>, then calls <paramref name="action"/> on success, and returns the result unchanged. Nothing is called on a failure.</summary>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="action">Called on success.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── Tee(log) ──▶ Ok                 (log(Unit.Value) runs)
        /// Fail "sold out" ── Tee(log) ──▶ Fail "sold out"    (log not called)
        /// </code>
        /// </remarks>
        public static Task<VoidResult<TError>> Tee<TError>(this Task<VoidResult<TError>> value, Action<Unit> action)
            => value.Map(item => item.Tee(action));

        /// <summary>Awaits <paramref name="value"/>, then calls <paramref name="asyncFunc"/> on success, awaits it, and returns the result unchanged. Nothing is called on a failure.</summary>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="asyncFunc">Called on success.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── TeeAsync(log) ──▶ Ok                 (await log(Unit.Value))
        /// Fail "sold out" ── TeeAsync(log) ──▶ Fail "sold out"    (log not called)
        /// </code>
        /// </remarks>
        public static Task<VoidResult<TError>> TeeAsync<TError>(this Task<VoidResult<TError>> value, Func<Unit, Task> asyncFunc)
            => value.Tee(item => item.TeeAsync(asyncFunc).Discard());

        //TeeAsync on VoidResult
        /// <summary>Awaits <paramref name="value"/>, then calls <paramref name="action"/> on success, and returns the result unchanged. Nothing is called on a failure.</summary>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="action">Called on success.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── Tee(log) ──▶ Ok                   (log(Unit.Value) runs)
        /// Fail ["sold out"] ── Tee(log) ──▶ Fail ["sold out"]    (log not called)
        /// </code>
        /// </remarks>
        public static Task<VoidResult> Tee(this Task<VoidResult> value, Action<Unit> action)
            => value.Map(item => item.Tee(action));

        /// <summary>Awaits <paramref name="value"/>, then calls <paramref name="asyncFunc"/> on success, awaits it, and returns the result unchanged. Nothing is called on a failure.</summary>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="asyncFunc">Called on success.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── TeeAsync(log) ──▶ Ok                   (await log(Unit.Value))
        /// Fail ["sold out"] ── TeeAsync(log) ──▶ Fail ["sold out"]    (log not called)
        /// </code>
        /// </remarks>
        public static Task<VoidResult> TeeAsync(this Task<VoidResult> value, Func<Unit, Task> asyncFunc)
            => value.Tee(item => item.TeeAsync(asyncFunc).Discard());

        //TeeErrorAsync on VoidResult<TError>
        /// <summary>Awaits <paramref name="value"/>, then calls <paramref name="action"/> with the error on failure, and returns the result unchanged. Nothing is called on a success.</summary>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="action">Called with the error.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── TeeError(log) ──▶ Ok                 (log not called)
        /// Fail "sold out" ── TeeError(log) ──▶ Fail "sold out"    (log("sold out") runs)
        /// </code>
        /// </remarks>
        public static Task<VoidResult<TError>> TeeError<TError>(this Task<VoidResult<TError>> value, Action<TError> action)
            => value.Map(item => item.TeeError(action));

        /// <summary>Awaits <paramref name="value"/>, then calls <paramref name="asyncFunc"/> with the error on failure, awaits it, and returns the result unchanged. Nothing is called on a success.</summary>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="asyncFunc">Called with the error.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── TeeErrorAsync(log) ──▶ Ok                 (log not called)
        /// Fail "sold out" ── TeeErrorAsync(log) ──▶ Fail "sold out"    (await log("sold out"))
        /// </code>
        /// </remarks>
        public static Task<VoidResult<TError>> TeeErrorAsync<TError>(this Task<VoidResult<TError>> value, Func<TError, Task> asyncFunc)
            => value.Tee(item => item.TeeErrorAsync(asyncFunc).Discard());

        //TeeErrorAsync on VoidResult
        /// <summary>Awaits <paramref name="value"/>, then calls <paramref name="action"/> with the errors on failure, and returns the result unchanged. Nothing is called on a success.</summary>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="action">Called with the errors.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── TeeError(log) ──▶ Ok                   (log not called)
        /// Fail ["sold out"] ── TeeError(log) ──▶ Fail ["sold out"]    (log(["sold out"]) runs)
        /// </code>
        /// </remarks>
        public static Task<VoidResult> TeeError(this Task<VoidResult> value, Action<IEnumerable<string>> action)
            => value.Map(item => item.TeeError(action));

        /// <summary>Awaits <paramref name="value"/>, then calls <paramref name="asyncFunc"/> with the errors on failure, awaits it, and returns the result unchanged. Nothing is called on a success.</summary>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="asyncFunc">Called with the errors.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── TeeErrorAsync(log) ──▶ Ok                   (log not called)
        /// Fail ["sold out"] ── TeeErrorAsync(log) ──▶ Fail ["sold out"]    (await log(["sold out"]))
        /// </code>
        /// </remarks>
        public static Task<VoidResult> TeeErrorAsync(this Task<VoidResult> value, Func<IEnumerable<string>, Task> asyncFunc)
            => value.Tee(item => item.TeeErrorAsync(asyncFunc).Discard());


        //FlattenAsync on VoidResult<T>
        /// <summary>Awaits <paramref name="value"/>, then returns the inner result if the outer result is a success, or the outer error if it is a failure.</summary>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <remarks>
        /// <code>
        /// Ok                     ── Flatten() ──▶ Ok
        /// Fail (Ok)              ── Flatten() ──▶ Ok    (the outer error is itself a result)
        /// Fail (Fail "sold out") ── Flatten() ──▶ Fail "sold out"
        /// </code>
        /// </remarks>
        public static Task<VoidResult<TError>> Flatten<TError>(this Task<VoidResult<VoidResult<TError>>> value)
            => value.Map(item => item.Flatten());
    }
}
