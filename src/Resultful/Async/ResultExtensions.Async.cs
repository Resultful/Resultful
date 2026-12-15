using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using OneOf;
using Resultful.Utils;
using TaskExt;

namespace Resultful
{

    public static partial class Result
    {
        //ToOneOf
        /// <summary>Awaits <paramref name="value"/>, then returns the result as a <c>OneOf</c>: <c>T0</c> is the success value, <c>T1</c> is the errors.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── ToOneOf() ──▶ T0 1
        /// Fail ["sold out"] ── ToOneOf() ──▶ T1 ["sold out"]
        /// </code>
        /// </remarks>
        public static Task<OneOf<T, IEnumerable<string>>> ToOneOf<T>(this Task<Result<T>> value)
            => value.Map(x => x.ToOneOf());

        /// <summary>Awaits <paramref name="value"/>, then returns the result as a <c>OneOf</c>: <c>T0</c> is the success value, <c>T1</c> is the error.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── ToOneOf() ──▶ T0 1
        /// Fail "sold out" ── ToOneOf() ──▶ T1 "sold out"
        /// </code>
        /// </remarks>
        public static Task<OneOf<T, TError>> ToOneOf<T, TError>(this Task<Result<T, TError>> value)
            => value.Map(x => x.ToOneOf());

        //Switch on Task<Result<T>>
        /// <summary>Awaits <paramref name="value"/>, then calls <paramref name="successFunc"/> with the success value on success, or <paramref name="errorFunc"/> with the errors on failure.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="successFunc">Called with the value on success.</param>
        /// <param name="errorFunc">Called with the errors on failure.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── Switch(successFunc, errorFunc) ──▶ successFunc(1) runs             (errorFunc not called)
        /// Fail ["sold out"] ── Switch(successFunc, errorFunc) ──▶ errorFunc(["sold out"]) runs    (successFunc not called)
        /// </code>
        /// </remarks>
        public static Task Switch<T>(this Task<Result<T>> value, Action<T> successFunc, Action<IEnumerable<string>> errorFunc)
            => value.Discard(item => item.Switch(
                successFunc.ThrowIfDefault(nameof(successFunc)),
                errorFunc.ThrowIfDefault(nameof(errorFunc))));

        /// <summary>Awaits <paramref name="value"/>, then calls <paramref name="successFunc"/> with the success value on success, or <paramref name="errorFunc"/> with the errors on failure, and returns a task that completes when the call's task does.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="successFunc">Called with the value on success.</param>
        /// <param name="errorFunc">Called with the errors on failure.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── SwitchAsync(successFunc, errorFunc) ──▶ await successFunc(1)             (errorFunc not called)
        /// Fail ["sold out"] ── SwitchAsync(successFunc, errorFunc) ──▶ await errorFunc(["sold out"])    (successFunc not called)
        /// </code>
        /// </remarks>
        public static Task SwitchAsync<T>(this Task<Result<T>> value, Func<T, Task> successFunc, Func<IEnumerable<string>, Task> errorFunc)
            => value.DiscardAsync(item => item.Match(
                successFunc.ThrowIfDefault(nameof(successFunc)),
                errorFunc.ThrowIfDefault(nameof(errorFunc))));

        //Match on Task<Option<T>>
        /// <summary>Awaits <paramref name="value"/>, then calls <paramref name="successFunc"/> with the success value on success, or <paramref name="errorFunc"/> with the errors on failure, and returns its task.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TResult">The type both functions return.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="successFunc">Called with the value on success.</param>
        /// <param name="errorFunc">Called with the errors on failure.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── MatchAsync(successFunc, errorFunc) ──▶ await successFunc(1)             (errorFunc not called)
        /// Fail ["sold out"] ── MatchAsync(successFunc, errorFunc) ──▶ await errorFunc(["sold out"])    (successFunc not called)
        /// </code>
        /// </remarks>
        public static Task<TResult> MatchAsync<T, TResult>(this Task<Result<T>> value, Func<T, Task<TResult>> successFunc, Func<IEnumerable<string>, Task<TResult>> errorFunc)
            => value.Bind(item => item.Match(
                successFunc.ThrowIfDefault(nameof(successFunc)),
                errorFunc.ThrowIfDefault(nameof(errorFunc))));

        /// <summary>Awaits <paramref name="value"/>, then calls <paramref name="successFunc"/> with the success value on success, or <paramref name="errorFunc"/> with the errors on failure, and returns what it returns.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TResult">The type both functions return.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="successFunc">Called with the value on success.</param>
        /// <param name="errorFunc">Called with the errors on failure.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── Match(successFunc, errorFunc) ──▶ successFunc(1)             (errorFunc not called)
        /// Fail ["sold out"] ── Match(successFunc, errorFunc) ──▶ errorFunc(["sold out"])    (successFunc not called)
        /// </code>
        /// </remarks>
        public static Task<TResult> Match<T, TResult>(this Task<Result<T>> value, Func<T, TResult> successFunc, Func<IEnumerable<string>, TResult> errorFunc)
            => value.Map(item => item.Match(
                successFunc.ThrowIfDefault(nameof(successFunc)),
                errorFunc.ThrowIfDefault(nameof(errorFunc))));

        //Switch on Task<Result<T, TError>>
        /// <summary>Awaits <paramref name="value"/>, then calls <paramref name="successFunc"/> with the success value on success, or <paramref name="errorFunc"/> with the error on failure.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="successFunc">Called with the value on success.</param>
        /// <param name="errorFunc">Called with the error on failure.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── Switch(successFunc, errorFunc) ──▶ successFunc(1) runs           (errorFunc not called)
        /// Fail "sold out" ── Switch(successFunc, errorFunc) ──▶ errorFunc("sold out") runs    (successFunc not called)
        /// </code>
        /// </remarks>
        public static Task Switch<T, TError>(this Task<Result<T, TError>> value, Action<T> successFunc, Action<TError> errorFunc)
            => value.Discard(item => item.Switch(
                successFunc.ThrowIfDefault(nameof(successFunc)),
                errorFunc.ThrowIfDefault(nameof(errorFunc))));

        /// <summary>Awaits <paramref name="value"/>, then calls <paramref name="successFunc"/> with the success value on success, or <paramref name="errorFunc"/> with the error on failure, and returns a task that completes when the call's task does.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="successFunc">Called with the value on success.</param>
        /// <param name="errorFunc">Called with the error on failure.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── SwitchAsync(successFunc, errorFunc) ──▶ await successFunc(1)           (errorFunc not called)
        /// Fail "sold out" ── SwitchAsync(successFunc, errorFunc) ──▶ await errorFunc("sold out")    (successFunc not called)
        /// </code>
        /// </remarks>
        public static Task SwitchAsync<T, TError>(this Task<Result<T, TError>> value, Func<T, Task> successFunc, Func<TError, Task> errorFunc)
            => value.DiscardAsync(item => item.Match(
                successFunc.ThrowIfDefault(nameof(successFunc)),
                errorFunc.ThrowIfDefault(nameof(errorFunc))));

        //Match on Task<Result<T, TError>>
        /// <summary>Awaits <paramref name="value"/>, then calls <paramref name="successFunc"/> with the success value on success, or <paramref name="errorFunc"/> with the error on failure, and returns its task.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <typeparam name="TResult">The type both functions return.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="successFunc">Called with the value on success.</param>
        /// <param name="errorFunc">Called with the error on failure.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── MatchAsync(successFunc, errorFunc) ──▶ await successFunc(1)           (errorFunc not called)
        /// Fail "sold out" ── MatchAsync(successFunc, errorFunc) ──▶ await errorFunc("sold out")    (successFunc not called)
        /// </code>
        /// </remarks>
        public static Task<TResult> MatchAsync<T, TError, TResult>(this Task<Result<T, TError>> value, Func<T, Task<TResult>> successFunc, Func<TError, Task<TResult>> errorFunc)
            => value.Bind(item => item.MatchAsync(
                successFunc.ThrowIfDefault(nameof(successFunc)),
                errorFunc.ThrowIfDefault(nameof(errorFunc))));

        /// <summary>Awaits <paramref name="value"/>, then calls <paramref name="successFunc"/> with the success value on success, or <paramref name="errorFunc"/> with the error on failure, and returns what it returns.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <typeparam name="TResult">The type both functions return.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="successFunc">Called with the value on success.</param>
        /// <param name="errorFunc">Called with the error on failure.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── Match(successFunc, errorFunc) ──▶ successFunc(1)           (errorFunc not called)
        /// Fail "sold out" ── Match(successFunc, errorFunc) ──▶ errorFunc("sold out")    (successFunc not called)
        /// </code>
        /// </remarks>
        public static Task<TResult> Match<T, TError, TResult>(this Task<Result<T, TError>> value, Func<T, TResult> successFunc, Func<TError, TResult> errorFunc)
            => value.Map(item => item.Match(
                successFunc.ThrowIfDefault(nameof(successFunc)),
                errorFunc.ThrowIfDefault(nameof(errorFunc))));

        //BindAsync on Result<T, TError>
        /// <summary>Awaits <paramref name="value"/>, then: on success, returns what <paramref name="bindFunc"/> returns for the value. A failure keeps the error and <paramref name="bindFunc"/> isn't called.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="bindFunc">Returns the next result from the value.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── Bind(x =&gt; Ok (x + 1))      ──▶ Ok 2
        /// Ok 1            ── Bind(x =&gt; Fail "declined") ──▶ Fail "declined"
        /// Fail "sold out" ── Bind(x =&gt; Ok (x + 1))      ──▶ Fail "sold out"    (bindFunc not called)
        /// </code>
        /// </remarks>
        public static Task<Result<TResult, TError>> Bind<TResult, T, TError>(this Task<Result<T, TError>> value, Func<T, Result<TResult, TError>> bindFunc)
            => value.Map(item => item.Bind(bindFunc));

        /// <summary>Awaits <paramref name="value"/>, then: on success, returns what <paramref name="bindFunc"/> returns for the value. A failure keeps the error and <paramref name="bindFunc"/> isn't called.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="bindFunc">Returns the next result from the value.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── BindAsync(async x =&gt; Ok (x + 1))      ──▶ Ok 2
        /// Ok 1            ── BindAsync(async x =&gt; Fail "declined") ──▶ Fail "declined"
        /// Fail "sold out" ── BindAsync(async x =&gt; Ok (x + 1))      ──▶ Fail "sold out"    (bindFunc not called)
        /// </code>
        /// </remarks>
        public static Task<Result<TResult, TError>> BindAsync<TResult, T, TError>(this Task<Result<T, TError>> value, Func<T, Task<Result<TResult, TError>>> bindFunc)
            => value.Bind(item => item.BindAsync(bindFunc));

        //BindAsync on Result<T>
        /// <summary>Awaits <paramref name="value"/>, then: on success, returns what <paramref name="bindFunc"/> returns for the value. A failure keeps the errors and <paramref name="bindFunc"/> isn't called.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="bindFunc">Returns the next result from the value.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── Bind(x =&gt; Ok (x + 1))        ──▶ Ok 2
        /// Ok 1              ── Bind(x =&gt; Fail ["declined"]) ──▶ Fail ["declined"]
        /// Fail ["sold out"] ── Bind(x =&gt; Ok (x + 1))        ──▶ Fail ["sold out"]    (bindFunc not called)
        /// </code>
        /// </remarks>
        public static Task<Result<TResult>> Bind<TResult, T>(this Task<Result<T>> value, Func<T, Result<TResult>> bindFunc)
            => value.Map(item => item.Bind(bindFunc));

        /// <summary>Awaits <paramref name="value"/>, then: on success, returns what <paramref name="bindFunc"/> returns for the value. A failure keeps the errors and <paramref name="bindFunc"/> isn't called.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="bindFunc">Returns the next result from the value.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── BindAsync(async x =&gt; Ok (x + 1))        ──▶ Ok 2
        /// Ok 1              ── BindAsync(async x =&gt; Fail ["declined"]) ──▶ Fail ["declined"]
        /// Fail ["sold out"] ── BindAsync(async x =&gt; Ok (x + 1))        ──▶ Fail ["sold out"]    (bindFunc not called)
        /// </code>
        /// </remarks>
        public static Task<Result<TResult>> BindAsync<TResult, T>(this Task<Result<T>> value, Func<T, Task<Result<TResult>>> bindFunc)
            => value.Bind(item => item.BindAsync(bindFunc));

        //MapAsync on Result<T, TError>
        /// <summary>Awaits <paramref name="value"/>, then: on success, returns the value <paramref name="mapFunc"/> gives for the value, as a success. A failure keeps the error and <paramref name="mapFunc"/> isn't called.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="mapFunc">Maps the value.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── Map(x =&gt; x + 1) ──▶ Ok 2
        /// Fail "sold out" ── Map(x =&gt; x + 1) ──▶ Fail "sold out"    (mapFunc not called)
        /// </code>
        /// </remarks>
        public static Task<Result<TResult, TError>> Map<TResult, T, TError>(this Task<Result<T, TError>> value, Func<T, TResult> mapFunc)
            => value.Map(item => item.Map(mapFunc));

        /// <summary>Awaits <paramref name="value"/>, then maps both sides: the value with <paramref name="mapFunc"/> on success, or the error with <paramref name="errorMapFunc"/> on failure.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <typeparam name="TErrorResult">The type of the new error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="errorMapFunc">Maps the error.</param>
        /// <param name="mapFunc">Maps the value.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── Map2(f, x =&gt; x + 1) ──▶ Ok 2                  (f not called)
        /// Fail "sold out" ── Map2(f, x =&gt; x + 1) ──▶ Fail f("sold out")    (mapFunc not called)
        /// </code>
        /// </remarks>
        public static Task<Result<TResult, TErrorResult>> Map2<TResult, T, TError, TErrorResult>(this Task<Result<T, TError>> value, Func<TError, TErrorResult> errorMapFunc, Func<T, TResult> mapFunc)
            => value.Map(item => item.Map2(errorMapFunc, mapFunc));

        /// <summary>Awaits <paramref name="value"/>, then: on success, returns the value <paramref name="mapFunc"/> gives for the value, as a success. A failure keeps the error and <paramref name="mapFunc"/> isn't called.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="mapFunc">Maps the value.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── MapAsync(async x =&gt; x + 1) ──▶ Ok 2
        /// Fail "sold out" ── MapAsync(async x =&gt; x + 1) ──▶ Fail "sold out"    (mapFunc not called)
        /// </code>
        /// </remarks>
        public static Task<Result<TResult, TError>> MapAsync<TResult, T, TError>(this Task<Result<T, TError>> value, Func<T, Task<TResult>> mapFunc)
            => value.Bind(item => item.MapAsync(mapFunc));

        /// <summary>Awaits <paramref name="value"/>, then maps both sides: the value with <paramref name="mapFunc"/> on success, or the error with <paramref name="errorMapFunc"/> on failure.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <typeparam name="TErrorResult">The type of the new error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="errorMapFunc">Maps the error.</param>
        /// <param name="mapFunc">Maps the value.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── Map2Async(f, async x =&gt; x + 1) ──▶ Ok 2                          (f not called)
        /// Fail "sold out" ── Map2Async(f, async x =&gt; x + 1) ──▶ Fail (await f("sold out"))    (mapFunc not called)
        /// </code>
        /// </remarks>
        public static Task<Result<TResult, TErrorResult>> Map2Async<TResult, T, TError, TErrorResult>(
            this Task<Result<T, TError>> value, Func<TError, Task<TErrorResult>> errorMapFunc, Func<T, Task<TResult>> mapFunc)
            => value.Bind(item => item.Map2Async(errorMapFunc, mapFunc));

        //MapAsync on Result<T>
        /// <summary>Awaits <paramref name="value"/>, then: on success, returns the value <paramref name="mapFunc"/> gives for the value, as a success. A failure keeps the errors and <paramref name="mapFunc"/> isn't called.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="mapFunc">Maps the value.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── Map(x =&gt; x + 1) ──▶ Ok 2
        /// Fail ["sold out"] ── Map(x =&gt; x + 1) ──▶ Fail ["sold out"]    (mapFunc not called)
        /// </code>
        /// </remarks>
        public static Task<Result<TResult>> Map<T, TResult>(this Task<Result<T>> value, Func<T, TResult> mapFunc)
            => value.Map(item => item.Map(mapFunc));

        /// <summary>Awaits <paramref name="value"/>, then maps both sides: the value with <paramref name="mapFunc"/> on success, or the errors with <paramref name="errorMapFunc"/> on failure.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="errorMapFunc">Maps the errors.</param>
        /// <param name="mapFunc">Maps the value.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── Map2(f, x =&gt; x + 1) ──▶ Ok 2                    (f not called)
        /// Fail ["sold out"] ── Map2(f, x =&gt; x + 1) ──▶ Fail f(["sold out"])    (mapFunc not called)
        /// </code>
        /// </remarks>
        public static Task<Result<TResult, TError>> Map2<TResult, T, TError>(this Task<Result<T>> value, Func<IEnumerable<string>, TError> errorMapFunc, Func<T, TResult> mapFunc)
            => value.Map(item => item.Map2(errorMapFunc, mapFunc));

        /// <summary>Awaits <paramref name="value"/>, then: on success, returns the value <paramref name="mapFunc"/> gives for the value, as a success. A failure keeps the errors and <paramref name="mapFunc"/> isn't called.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="mapFunc">Maps the value.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── MapAsync(async x =&gt; x + 1) ──▶ Ok 2
        /// Fail ["sold out"] ── MapAsync(async x =&gt; x + 1) ──▶ Fail ["sold out"]    (mapFunc not called)
        /// </code>
        /// </remarks>
        public static Task<Result<TResult>> MapAsync<T, TResult>(this Task<Result<T>> value, Func<T, Task<TResult>> mapFunc)
            => value.Bind(item => item.MapAsync(mapFunc));

        /// <summary>Awaits <paramref name="value"/>, then maps both sides: the value with <paramref name="mapFunc"/> on success, or the errors with <paramref name="errorMapFunc"/> on failure.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="errorMapFunc">Maps the errors.</param>
        /// <param name="mapFunc">Maps the value.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── Map2Async(f, async x =&gt; x + 1) ──▶ Ok 2                            (f not called)
        /// Fail ["sold out"] ── Map2Async(f, async x =&gt; x + 1) ──▶ Fail (await f(["sold out"]))    (mapFunc not called)
        /// </code>
        /// </remarks>
        public static Task<Result<TResult, TError>> Map2Async<TResult, T, TError>(this Task<Result<T>> value, Func<IEnumerable<string>, Task<TError>> errorMapFunc, Func<T, Task<TResult>> mapFunc)
            => value.Bind(item => item.Map2Async(errorMapFunc, mapFunc));

        //MapErrorAsync on Result<T, TError>
        /// <summary>Awaits <paramref name="value"/>, then: on failure, returns the error <paramref name="errorMapFunc"/> gives for the error. A success keeps its value and <paramref name="errorMapFunc"/> isn't called.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <typeparam name="TErrorResult">The type of the new error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="errorMapFunc">Maps the error.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── MapError(f) ──▶ Ok 1    (f not called)
        /// Fail "sold out" ── MapError(f) ──▶ Fail f("sold out")
        /// </code>
        /// </remarks>
        public static Task<Result<T, TErrorResult>> MapError<T, TError, TErrorResult>(this Task<Result<T, TError>> value, Func<TError, TErrorResult> errorMapFunc)
            => value.Map(item => item.MapError(errorMapFunc));

        /// <summary>Awaits <paramref name="value"/>, then: on failure, returns the error <paramref name="errorMapFunc"/> gives for the error. A success keeps its value and <paramref name="errorMapFunc"/> isn't called.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <typeparam name="TErrorResult">The type of the new error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="errorMapFunc">Maps the error.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── MapErrorAsync(f) ──▶ Ok 1    (f not called)
        /// Fail "sold out" ── MapErrorAsync(f) ──▶ Fail (await f("sold out"))
        /// </code>
        /// </remarks>
        public static Task<Result<T, TErrorResult>> MapErrorAsync<T, TError, TErrorResult>(this Task<Result<T, TError>> value, Func<TError, Task<TErrorResult>> errorMapFunc)
            => value.Bind(item => item.MapErrorAsync(errorMapFunc));

        /// <summary>Awaits <paramref name="value"/>, then: on failure, maps the error to a list of error messages. A success keeps its value.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="errorMapFunc">Maps the error.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── MapError(e =&gt; ["sold out", "declined"]) ──▶ Ok 1    (errorMapFunc not called)
        /// Fail "sold out" ── MapError(e =&gt; ["sold out", "declined"]) ──▶ Fail ["sold out", "declined"]
        /// </code>
        /// </remarks>
        public static Task<Result<T>> MapError<T, TError>(this Task<Result<T, TError>> value, Func<TError, IEnumerable<string>> errorMapFunc)
            => value.Map(item => item.MapError(errorMapFunc));

        /// <summary>Awaits <paramref name="value"/>, then: on failure, maps the error to a list of error messages. A success keeps its value.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="errorMapFunc">Maps the error.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── MapErrorAsync(async e =&gt; ["sold out", "declined"]) ──▶ Ok 1    (errorMapFunc not called)
        /// Fail "sold out" ── MapErrorAsync(async e =&gt; ["sold out", "declined"]) ──▶ Fail ["sold out", "declined"]
        /// </code>
        /// </remarks>
        public static Task<Result<T>> MapErrorAsync<T, TError>(this Task<Result<T, TError>> value, Func<TError, Task<IEnumerable<string>>> errorMapFunc)
            => value.Bind(item => item.MapErrorAsync(errorMapFunc));

        //MapError on Result<T>
        /// <summary>Awaits <paramref name="value"/>, then: on failure, returns the error <paramref name="errorMapFunc"/> gives for the errors. A success keeps its value and <paramref name="errorMapFunc"/> isn't called.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the new error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="errorMapFunc">Maps the errors.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── MapError(f) ──▶ Ok 1    (f not called)
        /// Fail ["sold out"] ── MapError(f) ──▶ Fail f(["sold out"])
        /// </code>
        /// </remarks>
        public static Task<Result<T, TError>> MapError<T, TError>(this Task<Result<T>> value, Func<IEnumerable<string>, TError> errorMapFunc)
            => value.Map(item => item.MapError(errorMapFunc));

        /// <summary>Awaits <paramref name="value"/>, then: on failure, returns the error <paramref name="errorMapFunc"/> gives for the errors. A success keeps its value and <paramref name="errorMapFunc"/> isn't called.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the new error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="errorMapFunc">Maps the errors.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── MapErrorAsync(f) ──▶ Ok 1    (f not called)
        /// Fail ["sold out"] ── MapErrorAsync(f) ──▶ Fail (await f(["sold out"]))
        /// </code>
        /// </remarks>
        public static Task<Result<T, TError>> MapErrorAsync<T, TError>(this Task<Result<T>> value, Func<IEnumerable<string>, Task<TError>> errorMapFunc)
            => value.Bind(item => item.MapErrorAsync(errorMapFunc));

        //TeeAsync on Result<T, TError>
        /// <summary>Awaits <paramref name="value"/>, then calls <paramref name="action"/> with the value on success, and returns the result unchanged. Nothing is called on a failure.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="action">Called with the value.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── Tee(log) ──▶ Ok 1               (log(1) runs)
        /// Fail "sold out" ── Tee(log) ──▶ Fail "sold out"    (log not called)
        /// </code>
        /// </remarks>
        public static Task<Result<T, TError>> Tee<T, TError>(this Task<Result<T, TError>> value, Action<T> action)
            => value.Map(item => item.Tee(action));

        /// <summary>Awaits <paramref name="value"/>, then calls <paramref name="asyncFunc"/> with the value on success, awaits it, and returns the result unchanged. Nothing is called on a failure.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="asyncFunc">Called with the value.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── TeeAsync(log) ──▶ Ok 1               (await log(1))
        /// Fail "sold out" ── TeeAsync(log) ──▶ Fail "sold out"    (log not called)
        /// </code>
        /// </remarks>
        public static Task<Result<T, TError>> TeeAsync<T, TError>(this Task<Result<T, TError>> value, Func<T, Task> asyncFunc)
            => value.Bind(item => item.TeeAsync(asyncFunc));

        //TeeAsync on Result<T>
        /// <summary>Awaits <paramref name="value"/>, then calls <paramref name="action"/> with the value on success, and returns the result unchanged. Nothing is called on a failure.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="action">Called with the value.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── Tee(log) ──▶ Ok 1                 (log(1) runs)
        /// Fail ["sold out"] ── Tee(log) ──▶ Fail ["sold out"]    (log not called)
        /// </code>
        /// </remarks>
        public static Task<Result<T>> Tee<T>(this Task<Result<T>> value, Action<T> action)
            => value.Map(item => item.Tee(action));

        /// <summary>Awaits <paramref name="value"/>, then calls <paramref name="asyncFunc"/> with the value on success, awaits it, and returns the result unchanged. Nothing is called on a failure.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="asyncFunc">Called with the value.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── TeeAsync(log) ──▶ Ok 1                 (await log(1))
        /// Fail ["sold out"] ── TeeAsync(log) ──▶ Fail ["sold out"]    (log not called)
        /// </code>
        /// </remarks>
        public static Task<Result<T>> TeeAsync<T>(this Task<Result<T>> value, Func<T, Task> asyncFunc)
            => value.Tee(item => item.TeeAsync(asyncFunc).Discard());

        //TeeErrorAsync on Result<T, TError>
        /// <summary>Awaits <paramref name="value"/>, then calls <paramref name="action"/> with the error on failure, and returns the result unchanged. Nothing is called on a success.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="action">Called with the error.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── TeeError(log) ──▶ Ok 1               (log not called)
        /// Fail "sold out" ── TeeError(log) ──▶ Fail "sold out"    (log("sold out") runs)
        /// </code>
        /// </remarks>
        public static Task<Result<T, TError>> TeeError<T, TError>(this Task<Result<T, TError>> value, Action<TError> action)
            => value.Map(item => item.TeeError(action));

        /// <summary>Awaits <paramref name="value"/>, then calls <paramref name="asyncFunc"/> with the error on failure, awaits it, and returns the result unchanged. Nothing is called on a success.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="asyncFunc">Called with the error.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── TeeErrorAsync(log) ──▶ Ok 1               (log not called)
        /// Fail "sold out" ── TeeErrorAsync(log) ──▶ Fail "sold out"    (await log("sold out"))
        /// </code>
        /// </remarks>
        public static Task<Result<T, TError>> TeeErrorAsync<T, TError>(this Task<Result<T, TError>> value, Func<TError, Task> asyncFunc)
            => value.Tee(item => item.TeeErrorAsync(asyncFunc).Discard());

        //TeeErrorAsync on Result<T>
        /// <summary>Awaits <paramref name="value"/>, then calls <paramref name="action"/> with the errors on failure, and returns the result unchanged. Nothing is called on a success.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="action">Called with the errors.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── TeeError(log) ──▶ Ok 1                 (log not called)
        /// Fail ["sold out"] ── TeeError(log) ──▶ Fail ["sold out"]    (log(["sold out"]) runs)
        /// </code>
        /// </remarks>
        public static Task<Result<T>> TeeError<T>(this Task<Result<T>> value, Action<IEnumerable<string>> action)
            => value.Map(item => item.TeeError(action));

        /// <summary>Awaits <paramref name="value"/>, then calls <paramref name="asyncFunc"/> with the errors on failure, awaits it, and returns the result unchanged. Nothing is called on a success.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="asyncFunc">Called with the errors.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── TeeErrorAsync(log) ──▶ Ok 1                 (log not called)
        /// Fail ["sold out"] ── TeeErrorAsync(log) ──▶ Fail ["sold out"]    (await log(["sold out"]))
        /// </code>
        /// </remarks>
        public static Task<Result<T>> TeeErrorAsync<T>(this Task<Result<T>> value, Func<IEnumerable<string>, Task> asyncFunc)
            => value.Tee(item => item.TeeErrorAsync(asyncFunc).Discard());


        //FlattenAsync on Result<T, TError>
        /// <summary>Awaits <paramref name="value"/>, then returns the inner result if the outer result is a success, or the outer error if it is a failure.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <remarks>
        /// <code>
        /// Ok (Ok 1)            ── Flatten() ──▶ Ok 1
        /// Ok (Fail "declined") ── Flatten() ──▶ Fail "declined"
        /// Fail "sold out"      ── Flatten() ──▶ Fail "sold out"
        /// </code>
        /// </remarks>
        public static Task<Result<T, TError>> Flatten<T, TError>(this Task<Result<Result<T, TError>, TError>> value)
            => value.Map(item => item.Flatten());

        /// <summary>Awaits <paramref name="value"/>, then returns the inner result if the outer result is a success, or the outer error if it is a failure.</summary>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <remarks>
        /// <code>
        /// Ok (Ok)              ── Flatten() ──▶ Ok
        /// Ok (Fail "declined") ── Flatten() ──▶ Fail "declined"
        /// Fail "sold out"      ── Flatten() ──▶ Fail "sold out"
        /// </code>
        /// </remarks>
        public static Task<VoidResult<TError>> Flatten<TError>(this Task<Result<VoidResult<TError>, TError>> value)
            => value.Map(item => item.Flatten());

        //FlattenAsync on Result<T>
        /// <summary>Awaits <paramref name="value"/>, then returns the inner result if the outer result is a success, or the outer errors if it is a failure.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <remarks>
        /// <code>
        /// Ok (Ok 1)              ── Flatten() ──▶ Ok 1
        /// Ok (Fail ["declined"]) ── Flatten() ──▶ Fail ["declined"]
        /// Fail ["sold out"]      ── Flatten() ──▶ Fail ["sold out"]
        /// </code>
        /// </remarks>
        public static Task<Result<T>> Flatten<T>(this Task<Result<Result<T>>> value)
            => value.Map(item => item.Flatten());

        /// <summary>Awaits <paramref name="value"/>, then returns the inner result if the outer result is a success, or the outer errors if it is a failure.</summary>
        /// <param name="value">The task that produces the result.</param>
        /// <remarks>
        /// <code>
        /// Ok (Ok)                ── Flatten() ──▶ Ok
        /// Ok (Fail ["declined"]) ── Flatten() ──▶ Fail ["declined"]
        /// Fail ["sold out"]      ── Flatten() ──▶ Fail ["sold out"]
        /// </code>
        /// </remarks>
        public static Task<VoidResult> Flatten(this Task<Result<VoidResult>> value)
            => value.Map(item => item.Flatten());

        //UnwrapAsync on Result<T, TError>
        /// <summary>On success, awaits the task the result holds and returns its value as a success. A failure keeps the error.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The result.</param>
        /// <remarks>
        /// <code>
        /// Ok (task of 1)  ── UnwrapAsync() ──▶ Ok 1    (task awaited)
        /// Fail "sold out" ── UnwrapAsync() ──▶ Fail "sold out"
        /// </code>
        /// </remarks>
        public static Task<Result<T, TError>> UnwrapAsync<T, TError>(this Result<Task<T>, TError> value)
            => value.Match(
                async item => (await item.ConfigureAwait(false)).Ok<T, TError>(),
                errors => Task.FromResult(errors.Fail<T, TError>()));

        /// <summary>On failure, awaits the task that holds the error and returns its error as a failure. A success keeps its value.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The result.</param>
        /// <remarks>
        /// <code>
        /// Ok 1                      ── UnwrapAsync() ──▶ Ok 1
        /// Fail (task of "sold out") ── UnwrapAsync() ──▶ Fail "sold out"    (task awaited)
        /// </code>
        /// </remarks>
        public static Task<Result<T, TError>> UnwrapAsync<T, TError>(this Result<T, Task<TError>> value)
            => value.Match(
                item => Task.FromResult(item.Ok<T, TError>()),
                async errors => (await errors.ConfigureAwait(false)).Fail<T, TError>());

        /// <summary>On success, awaits the task the result holds and returns a success with no value. A failure keeps the error.</summary>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The result.</param>
        /// <remarks>
        /// <code>
        /// Ok (task)       ── UnwrapAsync() ──▶ Ok    (task awaited)
        /// Fail "sold out" ── UnwrapAsync() ──▶ Fail "sold out"
        /// </code>
        /// </remarks>
        public static Task<VoidResult<TError>> UnwrapAsync<TError>(this Result<Task, TError> value)
            => value.Match(
                async item =>
                {
                    await item.ConfigureAwait(false);
                    return Ok<TError>();
                },
                errors => Task.FromResult(errors.Fail()));

        //UnwrapAsync on Result<T>
        /// <summary>On success, awaits the task the result holds and returns its value as a success. A failure keeps the errors.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The result.</param>
        /// <remarks>
        /// <code>
        /// Ok (task of 1)    ── UnwrapAsync() ──▶ Ok 1    (task awaited)
        /// Fail ["sold out"] ── UnwrapAsync() ──▶ Fail ["sold out"]
        /// </code>
        /// </remarks>
        public static Task<Result<T>> UnwrapAsync<T>(this Result<Task<T>> value)
            => value.Match(
                async item => (await item.ConfigureAwait(false)).Ok(),
                errors => Task.FromResult(errors.Fail<T>()));

        /// <summary>On success, awaits the task the result holds and returns a success with no value. A failure keeps the errors.</summary>
        /// <param name="value">The result.</param>
        /// <remarks>
        /// <code>
        /// Ok (task)         ── UnwrapAsync() ──▶ Ok    (task awaited)
        /// Fail ["sold out"] ── UnwrapAsync() ──▶ Fail ["sold out"]
        /// </code>
        /// </remarks>
        public static Task<VoidResult> UnwrapAsync(this Result<Task> value)
            => value.Match(
                async item =>
                {
                    await item.ConfigureAwait(false);
                    return Ok();
                },
                errors => Task.FromResult(errors.Fail()));

        /// <summary>Awaits <paramref name="value"/>, then converts to an option: the value on success, or None on failure, after calling <paramref name="errorAction"/> with the error.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="errorAction">Called with the error before it is dropped.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── DiscardError(log) ──▶ Some 1    (log not called)
        /// Fail "sold out" ── DiscardError(log) ──▶ None      (log("sold out") runs)
        /// </code>
        /// </remarks>
        public static Task<Option<T>> DiscardError<T, TError>(this Task<Result<T, TError>> value, Action<TError> errorAction)
            => value.Map(item => item.DiscardError(errorAction));

        /// <summary>Awaits <paramref name="value"/>, then converts to an option: the value on success, or None on failure, after calling <paramref name="errorAction"/> with the error.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="errorAction">Called with the error before it is dropped.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── DiscardErrorAsync(log) ──▶ Some 1    (log not called)
        /// Fail "sold out" ── DiscardErrorAsync(log) ──▶ None      (await log("sold out"))
        /// </code>
        /// </remarks>
        public static Task<Option<T>> DiscardErrorAsync<T, TError>(this Task<Result<T, TError>> value, Func<TError, Task> errorAction)
            => value.Bind(item => item.DiscardErrorAsync(errorAction));

        /// <summary>Awaits <paramref name="value"/>, then converts to an option: the value on success, or None on failure. The error is dropped.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── DiscardError() ──▶ Some 1
        /// Fail "sold out" ── DiscardError() ──▶ None
        /// </code>
        /// </remarks>
        public static Task<Option<T>> DiscardError<T, TError>(this Task<Result<T, TError>> value)
            => value.Map(x => x.DiscardError());

        //DiscardErrorAsync on Result<T>
        /// <summary>Awaits <paramref name="value"/>, then converts to an option: the value on success, or None on failure, after calling <paramref name="errorAction"/> with the errors.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="errorAction">Called with the errors before they are dropped.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── DiscardError(log) ──▶ Some 1    (log not called)
        /// Fail ["sold out"] ── DiscardError(log) ──▶ None      (log(["sold out"]) runs)
        /// </code>
        /// </remarks>
        public static Task<Option<T>> DiscardError<T>(this Task<Result<T>> value, Action<IEnumerable<string>> errorAction)
            => value.Map(item => item.DiscardError(errorAction));

        /// <summary>Awaits <paramref name="value"/>, then converts to an option: the value on success, or None on failure, after calling <paramref name="errorAction"/> with the errors.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="errorAction">Called with the errors before they are dropped.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── DiscardErrorAsync(log) ──▶ Some 1    (log not called)
        /// Fail ["sold out"] ── DiscardErrorAsync(log) ──▶ None      (await log(["sold out"]))
        /// </code>
        /// </remarks>
        public static Task<Option<T>> DiscardErrorAsync<T>(this Task<Result<T>> value, Func<IEnumerable<string>, Task> errorAction)
            => value.Bind(item => item.DiscardErrorAsync(errorAction));

        /// <summary>Awaits <paramref name="value"/>, then converts to an option: the value on success, or None on failure. The errors are dropped.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── DiscardError() ──▶ Some 1
        /// Fail ["sold out"] ── DiscardError() ──▶ None
        /// </code>
        /// </remarks>
        public static Task<Option<T>> DiscardError<T>(this Task<Result<T>> value)
            => value.Map(item => item.DiscardError());

        //DiscardValueAsync on Result<T, TError>
        /// <summary>Awaits <paramref name="value"/>, then: drops the value: a success becomes a success with no value, and a failure keeps the error.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── DiscardValue() ──▶ Ok
        /// Fail "sold out" ── DiscardValue() ──▶ Fail "sold out"
        /// </code>
        /// </remarks>
        public static Task<VoidResult<TError>> DiscardValue<T, TError>(this Task<Result<T, TError>> value)
            => value.Map(item => item.DiscardValue());

        /// <summary>Awaits <paramref name="value"/>, then: on success, returns the result <paramref name="bindFunc"/> gives for the value, without a value. A failure keeps the error.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="bindFunc">Returns a result without a value from the value.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── DiscardValue(x =&gt; Ok)              ──▶ Ok
        /// Ok 1            ── DiscardValue(x =&gt; Fail "declined") ──▶ Fail "declined"
        /// Fail "sold out" ── DiscardValue(x =&gt; Ok)              ──▶ Fail "sold out"    (bindFunc not called)
        /// </code>
        /// </remarks>
        public static Task<VoidResult<TError>> DiscardValue<T, TError>(this Task<Result<T, TError>> value, Func<T, VoidResult<TError>> bindFunc)
            => value.Map(x => x.DiscardValue(bindFunc));

        /// <summary>Awaits <paramref name="value"/>, then: on success, returns the result <paramref name="bindFunc"/> gives for the value, without a value. A failure keeps the error.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="bindFunc">Returns a result without a value from the value.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── DiscardValueAsync(async x =&gt; Ok)              ──▶ Ok
        /// Ok 1            ── DiscardValueAsync(async x =&gt; Fail "declined") ──▶ Fail "declined"
        /// Fail "sold out" ── DiscardValueAsync(async x =&gt; Ok)              ──▶ Fail "sold out"    (bindFunc not called)
        /// </code>
        /// </remarks>
        public static Task<VoidResult<TError>> DiscardValueAsync<T, TError>(this Task<Result<T, TError>> value, Func<T, Task<VoidResult<TError>>> bindFunc)
            => value.Bind(x => x.DiscardValueAsync(bindFunc));

        //DiscardValueAsync on Result<T>
        /// <summary>Awaits <paramref name="value"/>, then: drops the value: a success becomes a success with no value, and a failure keeps the errors.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── DiscardValue() ──▶ Ok
        /// Fail ["sold out"] ── DiscardValue() ──▶ Fail ["sold out"]
        /// </code>
        /// </remarks>
        public static Task<VoidResult> DiscardValue<T>(this Task<Result<T>> value)
            => value.Map(item => item.DiscardValue());

        /// <summary>Awaits <paramref name="value"/>, then: on success, returns the result <paramref name="bindFunc"/> gives for the value, without a value. A failure keeps the errors.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="bindFunc">Returns a result without a value from the value.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── DiscardValue(x =&gt; Ok)                ──▶ Ok
        /// Ok 1              ── DiscardValue(x =&gt; Fail ["declined"]) ──▶ Fail ["declined"]
        /// Fail ["sold out"] ── DiscardValue(x =&gt; Ok)                ──▶ Fail ["sold out"]    (bindFunc not called)
        /// </code>
        /// </remarks>
        public static Task<VoidResult> DiscardValue<T>(this Task<Result<T>> value, Func<T, VoidResult> bindFunc)
            => value.Map(x => x.DiscardValue(bindFunc));

        /// <summary>Awaits <paramref name="value"/>, then: on success, returns the result <paramref name="bindFunc"/> gives for the value, without a value. A failure keeps the errors.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="bindFunc">Returns a result without a value from the value.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── DiscardValueAsync(async x =&gt; Ok)                ──▶ Ok
        /// Ok 1              ── DiscardValueAsync(async x =&gt; Fail ["declined"]) ──▶ Fail ["declined"]
        /// Fail ["sold out"] ── DiscardValueAsync(async x =&gt; Ok)                ──▶ Fail ["sold out"]    (bindFunc not called)
        /// </code>
        /// </remarks>
        public static Task<VoidResult> DiscardValueAsync<T>(this Task<Result<T>> value, Func<T, Task<VoidResult>> bindFunc)
            => value.Bind(x => x.DiscardValueAsync(bindFunc));


        //ReturnOrValue on Result<T>
        /// <summary>Awaits <paramref name="value"/>, then returns the value on success, or the value <paramref name="func"/> gives for the errors on failure.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="func">Gives a value from the errors.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── ReturnOrValue(errors =&gt; 0) ──▶ 1    (func not called)
        /// Fail ["sold out"] ── ReturnOrValue(errors =&gt; 0) ──▶ 0
        /// </code>
        /// </remarks>
        public static Task<T> ReturnOrValue<T>(this Task<Result<T>> value, Func<IEnumerable<string>, T> func)
            => value.Map(x => x.ReturnOrValue(func));

        /// <summary>Awaits <paramref name="value"/>, then returns the value on success, or the value <paramref name="func"/> gives for the errors on failure.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="func">Gives a value from the errors.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── ReturnOrValueAsync(async errors =&gt; 0) ──▶ 1    (func not called)
        /// Fail ["sold out"] ── ReturnOrValueAsync(async errors =&gt; 0) ──▶ 0
        /// </code>
        /// </remarks>
        public static Task<T> ReturnOrValueAsync<T>(this Task<Result<T>> value, Func<IEnumerable<string>, Task<T>> func)
            => value.Bind(x => x.ReturnOrValueAsync(func));

        //ReturnOrFail on Result<T>
        /// <summary>Awaits <paramref name="value"/>, then returns the value on success. On failure, throws the exception <paramref name="func"/> builds from the errors.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TExn">The type of the exception.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="func">Builds the exception to throw from the errors.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── ReturnOrFail(func) ──▶ 1    (func not called)
        /// Fail ["sold out"] ── ReturnOrFail(func) ──▶ throws func(["sold out"])
        /// </code>
        /// </remarks>
        public static Task<T> ReturnOrFail<T, TExn>(this Task<Result<T>> value, Func<IEnumerable<string>, TExn> func) where TExn : Exception
            => value.Map(x => x.ReturnOrFail(func));

        //ReturnOrValue on Result<T, TError>
        /// <summary>Awaits <paramref name="value"/>, then returns the value on success, or the value <paramref name="func"/> gives for the error on failure.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="func">Gives a value from the error.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── ReturnOrValue(e =&gt; 0) ──▶ 1    (func not called)
        /// Fail "sold out" ── ReturnOrValue(e =&gt; 0) ──▶ 0
        /// </code>
        /// </remarks>
        public static Task<T> ReturnOrValue<T, TError>(this Task<Result<T, TError>> value, Func<TError, T> func)
            => value.Map(x => x.ReturnOrValue(func));

        /// <summary>Awaits <paramref name="value"/>, then returns the value on success, or the value <paramref name="func"/> gives for the error on failure.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="func">Gives a value from the error.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── ReturnOrValueAsync(async e =&gt; 0) ──▶ 1    (func not called)
        /// Fail "sold out" ── ReturnOrValueAsync(async e =&gt; 0) ──▶ 0
        /// </code>
        /// </remarks>
        public static Task<T> ReturnOrValueAsync<T, TError>(this Task<Result<T, TError>> value, Func<TError, Task<T>> func)
            => value.Bind(x => x.ReturnOrValueAsync(func));

        //ReturnOrFail on Result<T, TError>
        /// <summary>Awaits <paramref name="value"/>, then returns the value on success. On failure, throws the exception <paramref name="func"/> builds from the error.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <typeparam name="TExn">The type of the exception.</typeparam>
        /// <param name="value">The task that produces the result.</param>
        /// <param name="func">Builds the exception to throw from the error.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── ReturnOrFail(func) ──▶ 1    (func not called)
        /// Fail "sold out" ── ReturnOrFail(func) ──▶ throws func("sold out")
        /// </code>
        /// </remarks>
        public static Task<T> ReturnOrFail<T, TError, TExn>(this Task<Result<T, TError>> value, Func<TError, TExn> func) where TExn : Exception
            => value.Map(x => x.ReturnOrFail(func));

        //Fold on Result<T>
        /// <summary>Combines <paramref name="seed"/> and the values in order with <paramref name="aggrFunc"/>. If any result fails, returns a failure with the errors of every failed result, in order.</summary>
        /// <typeparam name="TResult">The type of the accumulated value.</typeparam>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="values">The results.</param>
        /// <param name="seed">The task that gives the starting value. It is awaited first.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// <code>
        /// seed (task of Ok 0), [Ok 1, Ok 2, Ok 3]                                 ── FoldAsync(async (a, b) =&gt; a + b) ──▶ Ok 6
        /// seed (task of Ok 0), [Ok 1, Fail ["sold out"], Ok 3, Fail ["declined"]] ── FoldAsync(async (a, b) =&gt; a + b) ──▶ Fail ["sold out", "declined"]    every failure kept
        /// seed (task of Ok 0), []                                                 ── FoldAsync(async (a, b) =&gt; a + b) ──▶ Ok 0
        /// seed (task of Fail ["no address"]), [Ok 1, Fail ["sold out"]]           ── FoldAsync(async (a, b) =&gt; a + b) ──▶ Fail ["no address", "sold out"]
        /// </code>
        /// </remarks>
        public static async Task<Result<TResult>> FoldAsync<TResult, T>(this IEnumerable<Result<T>> values,
            Task<Result<TResult>> seed, Func<TResult, T, Task<TResult>> aggrFunc)
        {
            var seedVal = await seed.ThrowIfDefault(nameof(seed)).ConfigureAwait(false);
            return await FoldAsync(values, seedVal, aggrFunc).ConfigureAwait(false);
        }

        /// <summary>Combines <paramref name="seed"/> and the values in order with <paramref name="aggrFunc"/>. If any result fails, returns a failure with the errors of every failed result, in order.</summary>
        /// <typeparam name="TResult">The type of the accumulated value.</typeparam>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="values">The results.</param>
        /// <param name="seed">The starting value. If it is a failure, its errors are kept.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// <code>
        /// seed Ok 0, [Ok 1, Ok 2, Ok 3]                                 ── FoldAsync(async (a, b) =&gt; a + b) ──▶ Ok 6
        /// seed Ok 0, [Ok 1, Fail ["sold out"], Ok 3, Fail ["declined"]] ── FoldAsync(async (a, b) =&gt; a + b) ──▶ Fail ["sold out", "declined"]    every failure kept
        /// seed Ok 0, []                                                 ── FoldAsync(async (a, b) =&gt; a + b) ──▶ Ok 0
        /// seed Fail ["no address"], [Ok 1, Fail ["sold out"]]           ── FoldAsync(async (a, b) =&gt; a + b) ──▶ Fail ["no address", "sold out"]
        /// </code>
        /// </remarks>
        public static async Task<Result<TResult>> FoldAsync<TResult, T>(this IEnumerable<Result<T>> values,
            Result<TResult> seed, Func<TResult, T, Task<TResult>> aggrFunc) =>
            await values.FoldAsync(seed,
                    (acc, value) => AggrHelper.FuncAsync(acc, value, aggrFunc))
                .ConfigureAwait(false);

        /// <summary>Combines <paramref name="seed"/> and the values in order with <paramref name="aggrFunc"/>. If any result fails, returns a failure with the errors of every failed result, in order.</summary>
        /// <typeparam name="TResult">The type of the accumulated value.</typeparam>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="values">The results.</param>
        /// <param name="seed">The starting value.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// <code>
        /// seed 0, [Ok 1, Ok 2, Ok 3]                                 ── FoldAsync(async (a, b) =&gt; a + b) ──▶ Ok 6
        /// seed 0, [Ok 1, Fail ["sold out"], Ok 3, Fail ["declined"]] ── FoldAsync(async (a, b) =&gt; a + b) ──▶ Fail ["sold out", "declined"]    every failure kept
        /// seed 0, []                                                 ── FoldAsync(async (a, b) =&gt; a + b) ──▶ Ok 0
        /// </code>
        /// </remarks>
        public static Task<Result<TResult>> FoldAsync<TResult, T>(this IEnumerable<Result<T>> values,
            TResult seed, Func<TResult, T, Task<TResult>> aggrFunc)
            => values.FoldAsync(Task.FromResult(seed.Ok()), aggrFunc);

        //FoldUntilAsync on Result<T>
        /// <summary>Combines <paramref name="seed"/> and the values in order with <paramref name="aggrFunc"/>. Stops after the first failure, which is returned. At most one more result is read.</summary>
        /// <typeparam name="TResult">The type of the accumulated value.</typeparam>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="values">The results.</param>
        /// <param name="seed">The starting value.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// <code>
        /// seed 0, [Ok 1, Ok 2, Ok 3]                                 ── FoldUntilAsync(async (a, b) =&gt; a + b) ──▶ Ok 6
        /// seed 0, [Ok 1, Fail ["sold out"], Ok 3, Fail ["declined"]] ── FoldUntilAsync(async (a, b) =&gt; a + b) ──▶ Fail ["sold out"]    stops at the first failure
        /// seed 0, []                                                 ── FoldUntilAsync(async (a, b) =&gt; a + b) ──▶ Ok 0
        /// </code>
        /// </remarks>
        public static Task<Result<TResult>> FoldUntilAsync<TResult, T>(this IEnumerable<Result<T>> values,
            TResult seed, Func<TResult, T, Task<TResult>> aggrFunc)
            => values.ThrowIfDefault(nameof(values)).FoldUntilAsync(seed.Ok(), aggrFunc);

        /// <summary>Combines <paramref name="seed"/> and the values in order with <paramref name="aggrFunc"/>. Stops after the first failure, which is returned. At most one more result is read.</summary>
        /// <typeparam name="TResult">The type of the accumulated value.</typeparam>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="values">The results.</param>
        /// <param name="seed">The starting value. If it is a failure, its errors are kept.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// <code>
        /// seed Ok 0, [Ok 1, Ok 2, Ok 3]                                 ── FoldUntilAsync(async (a, b) =&gt; a + b) ──▶ Ok 6
        /// seed Ok 0, [Ok 1, Fail ["sold out"], Ok 3, Fail ["declined"]] ── FoldUntilAsync(async (a, b) =&gt; a + b) ──▶ Fail ["sold out"]    stops at the first failure
        /// seed Ok 0, []                                                 ── FoldUntilAsync(async (a, b) =&gt; a + b) ──▶ Ok 0
        /// seed Fail ["no address"], [Ok 1, Ok 2]                        ── FoldUntilAsync(async (a, b) =&gt; a + b) ──▶ Fail ["no address"]
        /// </code>
        /// </remarks>
        public static async Task<Result<TResult>> FoldUntilAsync<TResult, T>(this IEnumerable<Result<T>> values,
            Result<TResult> seed, Func<TResult, T, Task<TResult>> aggrFunc) =>
            await values.FoldUntilAsync(seed,
                    (acc, value) => AggrHelper.FuncUntilAsync(acc, value, aggrFunc))
                .ConfigureAwait(false);

        /// <summary>Combines <paramref name="seed"/> and the values in order with <paramref name="aggrFunc"/>. Stops after the first failure, which is returned. At most one more result is read.</summary>
        /// <typeparam name="TResult">The type of the accumulated value.</typeparam>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="values">The results.</param>
        /// <param name="seed">The task that gives the starting value. It is awaited first.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// <code>
        /// seed (task of Ok 0), [Ok 1, Ok 2, Ok 3]                                 ── FoldUntilAsync(async (a, b) =&gt; a + b) ──▶ Ok 6
        /// seed (task of Ok 0), [Ok 1, Fail ["sold out"], Ok 3, Fail ["declined"]] ── FoldUntilAsync(async (a, b) =&gt; a + b) ──▶ Fail ["sold out"]    stops at the first failure
        /// seed (task of Ok 0), []                                                 ── FoldUntilAsync(async (a, b) =&gt; a + b) ──▶ Ok 0
        /// seed (task of Fail ["no address"]), [Ok 1, Ok 2]                        ── FoldUntilAsync(async (a, b) =&gt; a + b) ──▶ Fail ["no address"]
        /// </code>
        /// </remarks>
        public static async Task<Result<TResult>> FoldUntilAsync<TResult, T>(this IEnumerable<Result<T>> values,
            Task<Result<TResult>> seed, Func<TResult, T, Task<TResult>> aggrFunc)
        {
            var seedValue = await seed.ThrowIfDefault(nameof(seed)).ConfigureAwait(false);
            return await values.FoldUntilAsync(seedValue, aggrFunc)
                .ConfigureAwait(false);
        }

        //ReduceAsync on Result<T>
        /// <summary>Combines the values in order with <paramref name="aggrFunc"/>. If any result fails, returns a failure with the errors of every failed result, in order.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="values">The results.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// Throws <see cref="System.ArgumentException"/> if there are no items.
        /// <code>
        /// [Ok 1, Ok 2, Ok 3]                                 ── ReduceAsync(async (a, b) =&gt; a + b) ──▶ Ok 6
        /// [Ok 1, Fail ["sold out"], Ok 3, Fail ["declined"]] ── ReduceAsync(async (a, b) =&gt; a + b) ──▶ Fail ["sold out", "declined"]    every failure kept
        /// []                                                 ── ReduceAsync(async (a, b) =&gt; a + b) ──▶ throws ArgumentException
        /// </code>
        /// </remarks>
        public static Task<Result<T>> ReduceAsync<T>(this IEnumerable<Result<T>> values,
            Func<T, T, Task<T>> aggrFunc)
            => values.ThrowIfDefault(nameof(values)).ReduceAsync(
                (acc, val) => AggrHelper.FuncAsync(acc, val, aggrFunc));

        //ReduceUntil on Result<T>
        /// <summary>Combines the values in order with <paramref name="aggrFunc"/>. Stops after the first failure, which is returned. At most one more result is read.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="values">The results.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// Throws <see cref="System.ArgumentException"/> if there are no items.
        /// <code>
        /// [Ok 1, Ok 2, Ok 3]                                 ── ReduceUntilAsync(async (a, b) =&gt; a + b) ──▶ Ok 6
        /// [Ok 1, Fail ["sold out"], Ok 3, Fail ["declined"]] ── ReduceUntilAsync(async (a, b) =&gt; a + b) ──▶ Fail ["sold out"]    stops at the first failure
        /// []                                                 ── ReduceUntilAsync(async (a, b) =&gt; a + b) ──▶ throws ArgumentException
        /// </code>
        /// </remarks>
        public static Task<Result<T>> ReduceUntilAsync<T>(this IEnumerable<Result<T>> values,
            Func<T, T, Task<T>> aggrFunc)
            => values.ThrowIfDefault(nameof(values)).ReduceUntilAsync(
                (acc, val) => AggrHelper.FuncUntilAsync(acc, val, aggrFunc));

        //TryReduce on Result<T>
        /// <summary>Combines the values in order with <paramref name="aggrFunc"/>. If any result fails, returns a failure with the errors of every failed result, in order. Returns None if there are no items.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="values">The results.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// <code>
        /// [Ok 1, Ok 2, Ok 3]                                 ── TryReduceAsync(async (a, b) =&gt; a + b) ──▶ Some (Ok 6)
        /// [Ok 1, Fail ["sold out"], Ok 3, Fail ["declined"]] ── TryReduceAsync(async (a, b) =&gt; a + b) ──▶ Some (Fail ["sold out", "declined"])    every failure kept
        /// []                                                 ── TryReduceAsync(async (a, b) =&gt; a + b) ──▶ None
        /// </code>
        /// </remarks>
        public static Task<Option<Result<T>>> TryReduceAsync<T>(this IEnumerable<Result<T>> values,
            Func<T, T, Task<T>> aggrFunc)
            => values.ThrowIfDefault(nameof(values)).TryReduceAsync(
                (acc, val) => AggrHelper.FuncAsync(acc, val, aggrFunc));

        //TryReduceUntilAsync on Result<T>
        /// <summary>Combines the values in order with <paramref name="aggrFunc"/>, stopping at the first failure, which is returned. Returns None if there are no items.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="values">The results.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// <code>
        /// [Ok 1, Ok 2, Ok 3]                                 ── TryReduceUntilAsync(async (a, b) =&gt; a + b) ──▶ Some (Ok 6)
        /// [Ok 1, Fail ["sold out"], Ok 3, Fail ["declined"]] ── TryReduceUntilAsync(async (a, b) =&gt; a + b) ──▶ Some (Fail ["sold out"])    stops at the first failure
        /// []                                                 ── TryReduceUntilAsync(async (a, b) =&gt; a + b) ──▶ None
        /// </code>
        /// </remarks>
        public static Task<Option<Result<T>>> TryReduceUntilAsync<T>(this IEnumerable<Result<T>> values,
            Func<T, T, Task<T>> aggrFunc)
            => values.ThrowIfDefault(nameof(values)).TryReduceUntilAsync(
                (acc, val) => AggrHelper.FuncUntilAsync(acc, val, aggrFunc));

        //FoldAsync on Result<T, TError>
        /// <summary>Combines <paramref name="seed"/> and the values in order with <paramref name="aggrFunc"/>. If any result fails, returns a failure with the errors of every failed result, merged with <paramref name="mergeFunc"/>.</summary>
        /// <typeparam name="TResult">The type of the accumulated value.</typeparam>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="values">The results.</param>
        /// <param name="seed">The task that gives the starting value. It is awaited first.</param>
        /// <param name="mergeFunc">Merges two errors into one.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// <code>
        /// seed (task of Ok 0), [Ok 1, Ok 2, Ok 3]                             ── FoldAsync(merge, async (a, b) =&gt; a + b) ──▶ Ok 6
        /// seed (task of Ok 0), [Ok 1, Fail "sold out", Ok 3, Fail "declined"] ── FoldAsync(merge, async (a, b) =&gt; a + b) ──▶ Fail merge("sold out", "declined")    every failure kept
        /// seed (task of Ok 0), []                                             ── FoldAsync(merge, async (a, b) =&gt; a + b) ──▶ Ok 0
        /// seed (task of Fail "no address"), [Ok 1, Fail "sold out"]           ── FoldAsync(merge, async (a, b) =&gt; a + b) ──▶ Fail merge("no address", "sold out")
        /// </code>
        /// </remarks>
        public static async Task<Result<TResult, TError>> FoldAsync<TResult, T, TError>(
            this IEnumerable<Result<T, TError>> values,
            Task<Result<TResult, TError>> seed,
            Func<TError, TError, TError> mergeFunc,
            Func<TResult, T, Task<TResult>> aggrFunc)
        {
            var seedVal = await seed.ThrowIfDefault(nameof(seed)).ConfigureAwait(false);
            return await values.FoldAsync(seedVal, mergeFunc, aggrFunc).ConfigureAwait(false);
        }

        /// <summary>Combines <paramref name="seed"/> and the values in order with <paramref name="aggrFunc"/>. If any result fails, returns a failure with the errors of every failed result, merged with <paramref name="mergeFunc"/>.</summary>
        /// <typeparam name="TResult">The type of the accumulated value.</typeparam>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="values">The results.</param>
        /// <param name="seed">The starting value. If it is a failure, its errors are kept.</param>
        /// <param name="mergeFunc">Merges two errors into one.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// <code>
        /// seed Ok 0, [Ok 1, Ok 2, Ok 3]                             ── FoldAsync(merge, async (a, b) =&gt; a + b) ──▶ Ok 6
        /// seed Ok 0, [Ok 1, Fail "sold out", Ok 3, Fail "declined"] ── FoldAsync(merge, async (a, b) =&gt; a + b) ──▶ Fail merge("sold out", "declined")    every failure kept
        /// seed Ok 0, []                                             ── FoldAsync(merge, async (a, b) =&gt; a + b) ──▶ Ok 0
        /// seed Fail "no address", [Ok 1, Fail "sold out"]           ── FoldAsync(merge, async (a, b) =&gt; a + b) ──▶ Fail merge("no address", "sold out")
        /// </code>
        /// </remarks>
        public static async Task<Result<TResult, TError>> FoldAsync<TResult, T, TError>(
            this IEnumerable<Result<T, TError>> values,
            Result<TResult, TError> seed, Func<TError, TError, TError> mergeFunc,
            Func<TResult, T, Task<TResult>> aggrFunc)
            => await EnumerableExtensions.FoldAsync(values, seed,
                    (acc, value) => AggrHelper.FuncAsync(acc, value, aggrFunc, mergeFunc))
                .ConfigureAwait(false);

        /// <summary>Combines <paramref name="seed"/> and the values in order with <paramref name="aggrFunc"/>. If any result fails, returns a failure with the errors of every failed result, merged with <paramref name="mergeFunc"/>.</summary>
        /// <typeparam name="TResult">The type of the accumulated value.</typeparam>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="values">The results.</param>
        /// <param name="seed">The starting value.</param>
        /// <param name="mergeFunc">Merges two errors into one.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// <code>
        /// seed 0, [Ok 1, Ok 2, Ok 3]                             ── FoldAsync(merge, async (a, b) =&gt; a + b) ──▶ Ok 6
        /// seed 0, [Ok 1, Fail "sold out", Ok 3, Fail "declined"] ── FoldAsync(merge, async (a, b) =&gt; a + b) ──▶ Fail merge("sold out", "declined")    every failure kept
        /// seed 0, []                                             ── FoldAsync(merge, async (a, b) =&gt; a + b) ──▶ Ok 0
        /// </code>
        /// </remarks>
        public static Task<Result<TResult, TError>> FoldAsync<TResult, T, TError>(
            this IEnumerable<Result<T, TError>> values,
            TResult seed, Func<TError, TError, TError> mergeFunc,
            Func<TResult, T, Task<TResult>> aggrFunc)
            => values.FoldAsync(seed.Ok<TResult, TError>(), mergeFunc, aggrFunc);

        /// <summary>Combines <paramref name="seed"/> and the values in order with <paramref name="aggrFunc"/>. If any result fails, returns a failure with the errors of every failed result, merged with <typeparamref name="TError"/>'s <c>Plus</c>.</summary>
        /// <typeparam name="TResult">The type of the accumulated value.</typeparam>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="values">The results.</param>
        /// <param name="seed">The starting value.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// <code>
        /// seed 0, [Ok 1, Ok 2, Ok 3]             ── FoldAsync(async (a, b) =&gt; a + b) ──▶ Ok 6
        /// seed 0, [Ok 1, Fail e1, Ok 3, Fail e2] ── FoldAsync(async (a, b) =&gt; a + b) ──▶ Fail e1.Plus(e2)    every failure kept
        /// seed 0, []                             ── FoldAsync(async (a, b) =&gt; a + b) ──▶ Ok 0
        /// </code>
        /// </remarks>
        public static Task<Result<TResult, TError>> FoldAsync<TResult, T, TError>(
            this IEnumerable<Result<T, TError>> values,
            TResult seed,
            Func<TResult, T, Task<TResult>> aggrFunc) where TError : IPlus<TError, TError>
            => values.FoldAsync(seed, PlusHelper.Plus, aggrFunc);

        /// <summary>Combines <paramref name="seed"/> and the values in order with <paramref name="aggrFunc"/>. If any result fails, returns a failure with the errors of every failed result, merged with <typeparamref name="TError"/>'s <c>Plus</c>.</summary>
        /// <typeparam name="TResult">The type of the accumulated value.</typeparam>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="values">The results.</param>
        /// <param name="seed">The starting value. If it is a failure, its errors are kept.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// <code>
        /// seed Ok 0, [Ok 1, Ok 2, Ok 3]             ── FoldAsync(async (a, b) =&gt; a + b) ──▶ Ok 6
        /// seed Ok 0, [Ok 1, Fail e1, Ok 3, Fail e2] ── FoldAsync(async (a, b) =&gt; a + b) ──▶ Fail e1.Plus(e2)    every failure kept
        /// seed Ok 0, []                             ── FoldAsync(async (a, b) =&gt; a + b) ──▶ Ok 0
        /// seed Fail e0, [Ok 1, Fail e1]             ── FoldAsync(async (a, b) =&gt; a + b) ──▶ Fail e0.Plus(e1)
        /// </code>
        /// </remarks>
        public static Task<Result<TResult, TError>> FoldAsync<TResult, T, TError>(
            this IEnumerable<Result<T, TError>> values,
            Result<TResult, TError> seed,
            Func<TResult, T, Task<TResult>> aggrFunc) where TError : IPlus<TError, TError>
            => values.FoldAsync(seed, PlusHelper.Plus, aggrFunc);

        /// <summary>Combines <paramref name="seed"/> and the values in order with <paramref name="aggrFunc"/>. If any result fails, returns a failure with the errors of every failed result, merged with <typeparamref name="TError"/>'s <c>Plus</c>.</summary>
        /// <typeparam name="TResult">The type of the accumulated value.</typeparam>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="values">The results.</param>
        /// <param name="seed">The task that gives the starting value. It is awaited first.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// <code>
        /// seed (task of Ok 0), [Ok 1, Ok 2, Ok 3]             ── FoldAsync(async (a, b) =&gt; a + b) ──▶ Ok 6
        /// seed (task of Ok 0), [Ok 1, Fail e1, Ok 3, Fail e2] ── FoldAsync(async (a, b) =&gt; a + b) ──▶ Fail e1.Plus(e2)    every failure kept
        /// seed (task of Ok 0), []                             ── FoldAsync(async (a, b) =&gt; a + b) ──▶ Ok 0
        /// seed (task of Fail e0), [Ok 1, Fail e1]             ── FoldAsync(async (a, b) =&gt; a + b) ──▶ Fail e0.Plus(e1)
        /// </code>
        /// </remarks>
        public static Task<Result<TResult, TError>> FoldAsync<TResult, T, TError>(
            this IEnumerable<Result<T, TError>> values,
            Task<Result<TResult, TError>> seed,
            Func<TResult, T, Task<TResult>> aggrFunc) where TError : IPlus<TError, TError>
            => values.FoldAsync(seed, PlusHelper.Plus, aggrFunc);


        //FoldUntil on Result<T, TError>
        /// <summary>Combines <paramref name="seed"/> and the values in order with <paramref name="aggrFunc"/>. Stops after the first failure, which is returned. At most one more result is read.</summary>
        /// <typeparam name="TResult">The type of the accumulated value.</typeparam>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="values">The results.</param>
        /// <param name="seed">The starting value.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// <code>
        /// seed 0, [Ok 1, Ok 2, Ok 3]                             ── FoldUntilAsync(async (a, b) =&gt; a + b) ──▶ Ok 6
        /// seed 0, [Ok 1, Fail "sold out", Ok 3, Fail "declined"] ── FoldUntilAsync(async (a, b) =&gt; a + b) ──▶ Fail "sold out"    stops at the first failure
        /// seed 0, []                                             ── FoldUntilAsync(async (a, b) =&gt; a + b) ──▶ Ok 0
        /// </code>
        /// </remarks>
        public static Task<Result<TResult, TError>> FoldUntilAsync<TResult, T, TError>(this IEnumerable<Result<T, TError>> values,
            TResult seed, Func<TResult, T, Task<TResult>> aggrFunc)
            => values.ThrowIfDefault(nameof(values)).FoldUntilAsync(seed.Ok<TResult, TError>(), aggrFunc);

        /// <summary>Combines <paramref name="seed"/> and the values in order with <paramref name="aggrFunc"/>. Stops after the first failure, which is returned. At most one more result is read.</summary>
        /// <typeparam name="TResult">The type of the accumulated value.</typeparam>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="values">The results.</param>
        /// <param name="seed">The starting value. If it is a failure, its errors are kept.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// <code>
        /// seed Ok 0, [Ok 1, Ok 2, Ok 3]                             ── FoldUntilAsync(async (a, b) =&gt; a + b) ──▶ Ok 6
        /// seed Ok 0, [Ok 1, Fail "sold out", Ok 3, Fail "declined"] ── FoldUntilAsync(async (a, b) =&gt; a + b) ──▶ Fail "sold out"    stops at the first failure
        /// seed Ok 0, []                                             ── FoldUntilAsync(async (a, b) =&gt; a + b) ──▶ Ok 0
        /// seed Fail "no address", [Ok 1, Ok 2]                      ── FoldUntilAsync(async (a, b) =&gt; a + b) ──▶ Fail "no address"
        /// </code>
        /// </remarks>
        public static Task<Result<TResult, TError>> FoldUntilAsync<TResult, T, TError>(this IEnumerable<Result<T, TError>> values,
            Result<TResult, TError> seed, Func<TResult, T, Task<TResult>> aggrFunc)
            => values.ThrowIfDefault(nameof(values)).FoldUntilAsync(seed,
                (acc, value) => AggrHelper.FuncUntilAsync(acc, value, aggrFunc));

        /// <summary>Combines <paramref name="seed"/> and the values in order with <paramref name="aggrFunc"/>. Stops after the first failure, which is returned. At most one more result is read.</summary>
        /// <typeparam name="TResult">The type of the accumulated value.</typeparam>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="values">The results.</param>
        /// <param name="seed">The task that gives the starting value. It is awaited first.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// <code>
        /// seed (task of Ok 0), [Ok 1, Ok 2, Ok 3]                             ── FoldUntilAsync(async (a, b) =&gt; a + b) ──▶ Ok 6
        /// seed (task of Ok 0), [Ok 1, Fail "sold out", Ok 3, Fail "declined"] ── FoldUntilAsync(async (a, b) =&gt; a + b) ──▶ Fail "sold out"    stops at the first failure
        /// seed (task of Ok 0), []                                             ── FoldUntilAsync(async (a, b) =&gt; a + b) ──▶ Ok 0
        /// seed (task of Fail "no address"), [Ok 1, Ok 2]                      ── FoldUntilAsync(async (a, b) =&gt; a + b) ──▶ Fail "no address"
        /// </code>
        /// </remarks>
        public static async Task<Result<TResult, TError>> FoldUntilAsync<TResult, T, TError>(this IEnumerable<Result<T, TError>> values,
            Task<Result<TResult, TError>> seed, Func<TResult, T, Task<TResult>> aggrFunc)
        {
            var seedValue = await seed.ThrowIfDefault(nameof(seed)).ConfigureAwait(false);
            return await FoldUntilAsync(values.ThrowIfDefault(nameof(values)), seedValue, aggrFunc).ConfigureAwait(false);
        }

        //Reduce on Result<T, TError>
        /// <summary>Combines the values in order with <paramref name="aggrFunc"/>. If any result fails, returns a failure with the errors of every failed result, merged with <paramref name="mergeFunc"/>.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="values">The results.</param>
        /// <param name="mergeFunc">Merges two errors into one.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// Throws <see cref="System.ArgumentException"/> if there are no items.
        /// <code>
        /// [Ok 1, Ok 2, Ok 3]                             ── ReduceAsync(merge, async (a, b) =&gt; a + b) ──▶ Ok 6
        /// [Ok 1, Fail "sold out", Ok 3, Fail "declined"] ── ReduceAsync(merge, async (a, b) =&gt; a + b) ──▶ Fail merge("sold out", "declined")    every failure kept
        /// []                                             ── ReduceAsync(merge, async (a, b) =&gt; a + b) ──▶ throws ArgumentException
        /// </code>
        /// </remarks>
        public static Task<Result<T, TError>> ReduceAsync<T, TError>(this IEnumerable<Result<T, TError>> values,
            Func<TError, TError, TError> mergeFunc, Func<T, T, Task<T>> aggrFunc)
            => values.ThrowIfDefault(nameof(values)).ReduceAsync(
                (acc, value) => AggrHelper.FuncAsync(acc, value, aggrFunc, mergeFunc));

        /// <summary>Combines the values in order with <paramref name="aggrFunc"/>. If any result fails, returns a failure with the errors of every failed result, merged with <typeparamref name="TError"/>'s <c>Plus</c>.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="values">The results.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// Throws <see cref="System.ArgumentException"/> if there are no items.
        /// <code>
        /// [Ok 1, Ok 2, Ok 3]             ── ReduceAsync(async (a, b) =&gt; a + b) ──▶ Ok 6
        /// [Ok 1, Fail e1, Ok 3, Fail e2] ── ReduceAsync(async (a, b) =&gt; a + b) ──▶ Fail e1.Plus(e2)    every failure kept
        /// []                             ── ReduceAsync(async (a, b) =&gt; a + b) ──▶ throws ArgumentException
        /// </code>
        /// </remarks>
        public static Task<Result<T, TError>> ReduceAsync<T, TError>(this IEnumerable<Result<T, TError>> values,
            Func<T, T, Task<T>> aggrFunc) where TError : IPlus<TError, TError>
            => values.ThrowIfDefault(nameof(values)).ReduceAsync(
                (acc, value) => AggrHelper.FuncAsync(acc, value, aggrFunc, PlusHelper.Plus));

        //ReduceUntil on Result<T, TError>
        /// <summary>Combines the values in order with <paramref name="aggrFunc"/>. Stops after the first failure, which is returned. At most one more result is read.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="values">The results.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// Throws <see cref="System.ArgumentException"/> if there are no items.
        /// <code>
        /// [Ok 1, Ok 2, Ok 3]                             ── ReduceUntilAsync(async (a, b) =&gt; a + b) ──▶ Ok 6
        /// [Ok 1, Fail "sold out", Ok 3, Fail "declined"] ── ReduceUntilAsync(async (a, b) =&gt; a + b) ──▶ Fail "sold out"    stops at the first failure
        /// []                                             ── ReduceUntilAsync(async (a, b) =&gt; a + b) ──▶ throws ArgumentException
        /// </code>
        /// </remarks>
        public static Task<Result<T, TError>> ReduceUntilAsync<T, TError>(this IEnumerable<Result<T, TError>> values, Func<T, T, Task<T>> aggrFunc)
            => values.ThrowIfDefault(nameof(values)).ReduceUntilAsync(
                (acc, value) => AggrHelper.FuncUntilAsync(acc, value, aggrFunc));

        //TryReduce on Result<T, TError>
        /// <summary>Combines the values in order with <paramref name="aggrFunc"/>. If any result fails, returns a failure with the errors of every failed result, merged with <paramref name="mergeFunc"/>. Returns None if there are no items.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="values">The results.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <param name="mergeFunc">Merges two errors into one.</param>
        /// <remarks>
        /// <code>
        /// [Ok 1, Ok 2, Ok 3]                             ── TryReduceAsync(merge, async (a, b) =&gt; a + b) ──▶ Some (Ok 6)
        /// [Ok 1, Fail "sold out", Ok 3, Fail "declined"] ── TryReduceAsync(merge, async (a, b) =&gt; a + b) ──▶ Some (Fail merge("sold out", "declined"))    every failure kept
        /// []                                             ── TryReduceAsync(merge, async (a, b) =&gt; a + b) ──▶ None
        /// </code>
        /// </remarks>
        public static Task<Option<Result<T, TError>>> TryReduceAsync<T, TError>(this IEnumerable<Result<T, TError>> values,
            Func<TError, TError, TError> mergeFunc, Func<T, T, Task<T>> aggrFunc)
            => values.ThrowIfDefault(nameof(values)).TryReduceAsync(
                (acc, value) => AggrHelper.FuncAsync(acc, value, aggrFunc, mergeFunc));

        /// <summary>Combines the values in order with <paramref name="aggrFunc"/>. If any result fails, returns a failure with the errors of every failed result, merged with <typeparamref name="TError"/>'s <c>Plus</c>. Returns None if there are no items.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="values">The results.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// <code>
        /// [Ok 1, Ok 2, Ok 3]             ── TryReduceAsync(async (a, b) =&gt; a + b) ──▶ Some (Ok 6)
        /// [Ok 1, Fail e1, Ok 3, Fail e2] ── TryReduceAsync(async (a, b) =&gt; a + b) ──▶ Some (Fail e1.Plus(e2))    every failure kept
        /// []                             ── TryReduceAsync(async (a, b) =&gt; a + b) ──▶ None
        /// </code>
        /// </remarks>
        public static Task<Option<Result<T, TError>>> TryReduceAsync<T, TError>(this IEnumerable<Result<T, TError>> values,
            Func<T, T, Task<T>> aggrFunc) where TError : IPlus<TError, TError>
            => values.ThrowIfDefault(nameof(values)).TryReduceAsync(
                (acc, value) => AggrHelper.FuncAsync(acc, value, aggrFunc, PlusHelper.Plus));

        //TryReduceUntil on Result<T, TError>
        /// <summary>Combines the values in order with <paramref name="aggrFunc"/>, stopping at the first failure, which is returned. Returns None if there are no items.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="values">The results.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// <code>
        /// [Ok 1, Ok 2, Ok 3]                             ── TryReduceUntilAsync(async (a, b) =&gt; a + b) ──▶ Some (Ok 6)
        /// [Ok 1, Fail "sold out", Ok 3, Fail "declined"] ── TryReduceUntilAsync(async (a, b) =&gt; a + b) ──▶ Some (Fail "sold out")    stops at the first failure
        /// []                                             ── TryReduceUntilAsync(async (a, b) =&gt; a + b) ──▶ None
        /// </code>
        /// </remarks>
        public static Task<Option<Result<T, TError>>> TryReduceUntilAsync<T, TError>(this IEnumerable<Result<T, TError>> values,
            Func<T, T, Task<T>> aggrFunc)
            => values.ThrowIfDefault(nameof(values)).TryReduceUntilAsync(
                (acc, val) => AggrHelper.FuncUntilAsync(acc, val, aggrFunc));

    }
}
