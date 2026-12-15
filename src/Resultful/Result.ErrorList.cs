using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Resultful.Utils;
using OneOf.Types;
using OneOf;

namespace Resultful
{
    /// <summary>A success holding a <typeparamref name="T"/> value, or a failure holding a list of error messages.</summary>
    /// <typeparam name="T">The type of the success value.</typeparam>
    /// <remarks>
    /// The zero value (<c>default</c>) is a success holding <c>default(T)</c>. A bare <see cref="string"/> converts to a failure, even when <typeparamref name="T"/> is <see cref="string"/>.
    /// <code>
    /// Ok 3                          a success holding a value
    /// Fail ["sold out", "declined"]  a failure holding error messages
    /// default                       Ok default(T)
    /// "sold out"                    Fail ["sold out"]    (even for a Result of string)
    /// </code>
    /// </remarks>
    public struct Result<T>
    {
        //Private Members
        private OneOf<T, IEnumerable<string>> _value;

        //Constructors
        internal Result(T value)
            => _value = value;

        internal Result(IEnumerable<string> value)
            => _value = OneOf<T, IEnumerable<string>>.FromT1(value);

        //Implicit Converters
        /// <summary>Converts a result whose error is a list of messages to a <c>Result&lt;T&gt;</c>. The value or errors are kept.</summary>
        /// <param name="value">The result to convert.</param>
        /// <remarks>
        /// <code>
        /// Ok 1                          ──▶ Ok 1
        /// Fail ["sold out", "declined"]  ──▶ Fail ["sold out", "declined"]
        /// </code>
        /// </remarks>
        public static implicit operator Result<T>(Result<T, IEnumerable<string>> value)
            => value.Match(
                result => result.Ok(),
                errors => errors.Fail<T>());

        /// <summary>Converts an array of messages to a failure with those errors.</summary>
        /// <param name="value">The error messages.</param>
        /// <remarks>
        /// <code>
        /// new[] { "sold out", "declined" } ──▶ Fail ["sold out", "declined"]
        /// </code>
        /// </remarks>
        public static implicit operator Result<T>(string[] value)
            => value.Fail<T>();

        /// <summary>Converts a list of messages to a failure with those errors.</summary>
        /// <param name="value">The error messages.</param>
        /// <remarks>
        /// <code>
        /// new List { "sold out", "declined" } ──▶ Fail ["sold out", "declined"]
        /// </code>
        /// </remarks>
        public static implicit operator Result<T>(List<string> value)
            => value.Fail<T>();

        /// <summary>Converts a message to a failure with that one error.</summary>
        /// <param name="value">The error message.</param>
        /// <remarks>
        /// This applies wherever a <c>Result&lt;T&gt;</c> is expected, even for <c>Result&lt;string&gt;</c>: a bare string is always an error.
        /// <code>
        /// "sold out" ──▶ Fail ["sold out"]
        /// </code>
        /// </remarks>
        public static implicit operator Result<T>(string value)
            => Result.Fail<T>(value);

        //Local Methods
        /// <summary>Calls <paramref name="successfulFunc"/> with the success value on success, or <paramref name="errorFunc"/> with the errors on failure.</summary>
        /// <param name="successfulFunc">Called with the value on success.</param>
        /// <param name="errorFunc">Called with the errors on failure.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── Switch(successfulFunc, errorFunc) ──▶ successfulFunc(1) runs          (errorFunc not called)
        /// Fail ["sold out"] ── Switch(successfulFunc, errorFunc) ──▶ errorFunc(["sold out"]) runs    (successfulFunc not called)
        /// </code>
        /// </remarks>
        public void Switch(Action<T> successfulFunc, Action<IEnumerable<string>> errorFunc)
            => _value.Switch(
                successfulFunc.ThrowIfDefault(nameof(successfulFunc)),
                errorFunc.ThrowIfDefault(nameof(errorFunc)));

        /// <summary>Calls <paramref name="successfulFunc"/> with the success value on success, or <paramref name="errorFunc"/> with the errors on failure, and returns what it returns.</summary>
        /// <typeparam name="TResult">The type both functions return.</typeparam>
        /// <param name="successfulFunc">Called with the value on success.</param>
        /// <param name="errorFunc">Called with the errors on failure.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── Match(successfulFunc, errorFunc) ──▶ successfulFunc(1)          (errorFunc not called)
        /// Fail ["sold out"] ── Match(successfulFunc, errorFunc) ──▶ errorFunc(["sold out"])    (successfulFunc not called)
        /// </code>
        /// </remarks>
        public TResult Match<TResult>(Func<T, TResult> successfulFunc, Func<IEnumerable<string>, TResult> errorFunc) =>
            _value.Match(
                successfulFunc.ThrowIfDefault(nameof(successfulFunc)),
                errorFunc.ThrowIfDefault(nameof(errorFunc)));

        /// <summary>Calls <paramref name="successfulFunc"/> with the success value on success, or <paramref name="errorFunc"/> with the errors on failure, and returns its task.</summary>
        /// <param name="successfulFunc">Called with the value on success.</param>
        /// <param name="errorFunc">Called with the errors on failure.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── SwitchAsync(successfulFunc, errorFunc) ──▶ successfulFunc(1)'s task
        /// Fail ["sold out"] ── SwitchAsync(successfulFunc, errorFunc) ──▶ errorFunc(["sold out"])'s task
        /// </code>
        /// </remarks>
        public Task SwitchAsync(Func<T, Task> successfulFunc, Func<IEnumerable<string>, Task> errorFunc)
            => _value.Match(
                successfulFunc.ThrowIfDefault(nameof(successfulFunc)),
                errorFunc.ThrowIfDefault(nameof(errorFunc)));

        /// <summary>Calls <paramref name="successfulFunc"/> with the success value on success, or <paramref name="errorFunc"/> with the errors on failure, and returns its task.</summary>
        /// <typeparam name="TResult">The type both functions return.</typeparam>
        /// <param name="successfulFunc">Called with the value on success.</param>
        /// <param name="errorFunc">Called with the errors on failure.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── MatchAsync(successfulFunc, errorFunc) ──▶ await successfulFunc(1)          (errorFunc not called)
        /// Fail ["sold out"] ── MatchAsync(successfulFunc, errorFunc) ──▶ await errorFunc(["sold out"])    (successfulFunc not called)
        /// </code>
        /// </remarks>
        public Task<TResult> MatchAsync<TResult>(Func<T, Task<TResult>> successfulFunc, Func<IEnumerable<string>, Task<TResult>> errorFunc) =>
            _value.Match(
                successfulFunc.ThrowIfDefault(nameof(successfulFunc)),
                errorFunc.ThrowIfDefault(nameof(errorFunc)));

        /// <summary>Returns the result as a <c>OneOf</c>: <c>T0</c> is the success value, <c>T1</c> is the errors.</summary>
        /// <remarks>
        /// <code>
        /// Ok 1              ── ToOneOf() ──▶ T0 1
        /// Fail ["sold out"] ── ToOneOf() ──▶ T1 ["sold out"]
        /// </code>
        /// </remarks>
        public OneOf<T, IEnumerable<string>> ToOneOf() => _value;

        /// <summary>On success, returns what <paramref name="bindFunc"/> returns for the value. A failure keeps the errors and <paramref name="bindFunc"/> isn't called.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <param name="bindFunc">Returns the next result from the value.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── Bind(x =&gt; Ok (x + 1))        ──▶ Ok 2
        /// Ok 1              ── Bind(x =&gt; Fail ["declined"]) ──▶ Fail ["declined"]
        /// Fail ["sold out"] ── Bind(x =&gt; Ok (x + 1))        ──▶ Fail ["sold out"]    (bindFunc not called)
        /// </code>
        /// </remarks>
        public Result<TResult> Bind<TResult>(Func<T, Result<TResult>> bindFunc)
            => Match(
                bindFunc.ThrowIfDefault(nameof(bindFunc)),
                errors => errors.Fail<TResult>());

        /// <summary>On success, returns what <paramref name="bindFunc"/> returns for the value. A failure keeps the errors and <paramref name="bindFunc"/> isn't called.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <param name="bindFunc">Returns the next result from the value.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── BindAsync(async x =&gt; Ok (x + 1))        ──▶ Ok 2
        /// Ok 1              ── BindAsync(async x =&gt; Fail ["declined"]) ──▶ Fail ["declined"]
        /// Fail ["sold out"] ── BindAsync(async x =&gt; Ok (x + 1))        ──▶ Fail ["sold out"]    (bindFunc not called)
        /// </code>
        /// </remarks>
        public Task<Result<TResult>> BindAsync<TResult>(Func<T, Task<Result<TResult>>> bindFunc)
            => Match(
                bindFunc.ThrowIfDefault(nameof(bindFunc)),
                error => Task.FromResult(error.Fail<TResult>()));

        /// <summary>On success, returns the value <paramref name="mapFunc"/> gives for the value, as a success. A failure keeps the errors and <paramref name="mapFunc"/> isn't called.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <param name="mapFunc">Maps the value.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── Map(x =&gt; x + 1) ──▶ Ok 2
        /// Fail ["sold out"] ── Map(x =&gt; x + 1) ──▶ Fail ["sold out"]    (mapFunc not called)
        /// </code>
        /// </remarks>
        public Result<TResult> Map<TResult>(Func<T, TResult> mapFunc)
            => Map2(Result.Id, mapFunc);

        /// <summary>On success, returns the value <paramref name="mapFunc"/> gives for the value, as a success. A failure keeps the errors and <paramref name="mapFunc"/> isn't called.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <param name="mapFunc">Maps the value.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── MapAsync(async x =&gt; x + 1) ──▶ Ok 2
        /// Fail ["sold out"] ── MapAsync(async x =&gt; x + 1) ──▶ Fail ["sold out"]    (mapFunc not called)
        /// </code>
        /// </remarks>
        public async Task<Result<TResult>> MapAsync<TResult>(Func<T, Task<TResult>> mapFunc)
            => await Map2Async(Task.FromResult, mapFunc).ConfigureAwait(false);

        /// <summary>On failure, returns the error <paramref name="errorMapFunc"/> gives for the errors. A success keeps its value and <paramref name="errorMapFunc"/> isn't called.</summary>
        /// <typeparam name="TError">The type of the new error.</typeparam>
        /// <param name="errorMapFunc">Maps the errors.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── MapError(f) ──▶ Ok 1    (f not called)
        /// Fail ["sold out"] ── MapError(f) ──▶ Fail f(["sold out"])
        /// </code>
        /// </remarks>
        public Result<T, TError> MapError<TError>(Func<IEnumerable<string>, TError> errorMapFunc)
            => Map2(errorMapFunc, Result.Id);

        /// <summary>On failure, returns the error <paramref name="errorMapFunc"/> gives for the errors. A success keeps its value and <paramref name="errorMapFunc"/> isn't called.</summary>
        /// <typeparam name="TError">The type of the new error.</typeparam>
        /// <param name="errorMapFunc">Maps the errors.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── MapErrorAsync(f) ──▶ Ok 1    (f not called)
        /// Fail ["sold out"] ── MapErrorAsync(f) ──▶ Fail (await f(["sold out"]))
        /// </code>
        /// </remarks>
        public Task<Result<T, TError>> MapErrorAsync<TError>(Func<IEnumerable<string>, Task<TError>> errorMapFunc)
            => Match(
                item => Task.FromResult(item.Ok<T, TError>()),
                async error => (await errorMapFunc.ThrowIfDefault(nameof(errorMapFunc))(error).ConfigureAwait(false)).Fail<T, TError>());


        /// <summary>Maps both sides: the value with <paramref name="mapFunc"/> on success, or the errors with <paramref name="errorMapFunc"/> on failure.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="errorMapFunc">Maps the errors.</param>
        /// <param name="mapFunc">Maps the value.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── Map2(f, x =&gt; x + 1) ──▶ Ok 2                    (f not called)
        /// Fail ["sold out"] ── Map2(f, x =&gt; x + 1) ──▶ Fail f(["sold out"])    (mapFunc not called)
        /// </code>
        /// </remarks>
        public Result<TResult, TError> Map2<TResult, TError>(Func<IEnumerable<string>, TError> errorMapFunc, Func<T, TResult> mapFunc)
            => Match(
                success => mapFunc.ThrowIfDefault(nameof(mapFunc))(success).Ok<TResult, TError>(),
                errors => errorMapFunc.ThrowIfDefault(nameof(errorMapFunc))(errors).Fail<TResult, TError>());

        /// <summary>Maps both sides: the value with <paramref name="mapFunc"/> on success, or the errors with <paramref name="errorMapFunc"/> on failure.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="errorMapFunc">Maps the errors.</param>
        /// <param name="mapFunc">Maps the value.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── Map2Async(f, async x =&gt; x + 1) ──▶ Ok 2                            (f not called)
        /// Fail ["sold out"] ── Map2Async(f, async x =&gt; x + 1) ──▶ Fail (await f(["sold out"]))    (mapFunc not called)
        /// </code>
        /// </remarks>
        public Task<Result<TResult, TError>> Map2Async<TResult, TError>(Func<IEnumerable<string>, Task<TError>> errorMapFunc, Func<T, Task<TResult>> mapFunc)
            => Match(
                async success => (await mapFunc.ThrowIfDefault(nameof(mapFunc))(success).ConfigureAwait(false)).Ok<TResult, TError>(),
                async errors => (await errorMapFunc.ThrowIfDefault(nameof(errorMapFunc))(errors).ConfigureAwait(false)).Fail<TResult, TError>());

        /// <summary>Calls <paramref name="teeAction"/> with the value on success, and returns the result unchanged. Nothing is called on a failure.</summary>
        /// <param name="teeAction">Called with the value.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── Tee(log) ──▶ Ok 1                 (log(1) runs)
        /// Fail ["sold out"] ── Tee(log) ──▶ Fail ["sold out"]    (log not called)
        /// </code>
        /// </remarks>
        public Result<T> Tee(Action<T> teeAction)
            => Map(x =>
            {
                teeAction.ThrowIfDefault(nameof(teeAction))(x);
                return x;
            });

        /// <summary>Calls <paramref name="asyncFunc"/> with the value on success, awaits it, and returns the result unchanged. Nothing is called on a failure.</summary>
        /// <param name="asyncFunc">Called with the value.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── TeeAsync(log) ──▶ Ok 1                 (await log(1))
        /// Fail ["sold out"] ── TeeAsync(log) ──▶ Fail ["sold out"]    (log not called)
        /// </code>
        /// </remarks>
        public async Task<Result<T>> TeeAsync(Func<T, Task> asyncFunc)
            => await MapAsync(async item =>
            {
                await asyncFunc.ThrowIfDefault(nameof(asyncFunc))(item).ConfigureAwait(false);
                return item;
            }).ConfigureAwait(false);

        /// <summary>Calls <paramref name="teeAction"/> with the errors on failure, and returns the result unchanged. Nothing is called on a success.</summary>
        /// <param name="teeAction">Called with the errors.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── TeeError(log) ──▶ Ok 1                 (log not called)
        /// Fail ["sold out"] ── TeeError(log) ──▶ Fail ["sold out"]    (log(["sold out"]) runs)
        /// </code>
        /// </remarks>
        public Result<T> TeeError(Action<IEnumerable<string>> teeAction)
            => MapError(x =>
            {
                teeAction.ThrowIfDefault(nameof(teeAction))(x);
                return x;
            });

        /// <summary>Calls <paramref name="asyncFunc"/> with the errors on failure, awaits it, and returns the result unchanged. Nothing is called on a success.</summary>
        /// <param name="asyncFunc">Called with the errors.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── TeeErrorAsync(log) ──▶ Ok 1                 (log not called)
        /// Fail ["sold out"] ── TeeErrorAsync(log) ──▶ Fail ["sold out"]    (await log(["sold out"]))
        /// </code>
        /// </remarks>
        public async Task<Result<T>> TeeErrorAsync(Func<IEnumerable<string>, Task> asyncFunc)
            => await MapErrorAsync(async item =>
            {
                await asyncFunc.ThrowIfDefault(nameof(asyncFunc))(item).ConfigureAwait(false);
                return item;
            }).ConfigureAwait(false);

        /// <summary>Converts to an option: the value on success, or None on failure, after calling <paramref name="errorAction"/> with the errors.</summary>
        /// <param name="errorAction">Called with the errors before they are dropped.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── DiscardError(log) ──▶ Some 1    (log not called)
        /// Fail ["sold out"] ── DiscardError(log) ──▶ None      (log(["sold out"]) runs)
        /// </code>
        /// </remarks>
        public Option<T> DiscardError(Action<IEnumerable<string>> errorAction)
            => Match(Option.Some, errors =>
            {
                errorAction.ThrowIfDefault(nameof(errorAction))(errors);
                return new None();
            });

        /// <summary>Converts to an option: the value on success, or None on failure, after calling <paramref name="errorAction"/> with the errors.</summary>
        /// <param name="errorAction">Called with the errors before they are dropped.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── DiscardErrorAsync(log) ──▶ Some 1    (log not called)
        /// Fail ["sold out"] ── DiscardErrorAsync(log) ──▶ None      (await log(["sold out"]))
        /// </code>
        /// </remarks>
        public Task<Option<T>> DiscardErrorAsync(Func<IEnumerable<string>, Task> errorAction)
            => Match(
                item => Task.FromResult(item.Some()),
                async errors =>
                {
                    await errorAction.ThrowIfDefault(nameof(errorAction))(errors).ConfigureAwait(false);
                    return Option<T>.None;
                });

        /// <summary>Converts to an option: the value on success, or None on failure. The errors are dropped.</summary>
        /// <remarks>
        /// <code>
        /// Ok 1              ── DiscardError() ──▶ Some 1
        /// Fail ["sold out"] ── DiscardError() ──▶ None
        /// </code>
        /// </remarks>
        public Option<T> DiscardError()
            => Match(Option.Some, _ => Option<T>.None);

        /// <summary>On success, returns the result <paramref name="bindFunc"/> gives for the value, without a value. A failure keeps the errors.</summary>
        /// <param name="bindFunc">Returns a result without a value from the value.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── DiscardValue(x =&gt; Ok)                ──▶ Ok
        /// Ok 1              ── DiscardValue(x =&gt; Fail ["declined"]) ──▶ Fail ["declined"]
        /// Fail ["sold out"] ── DiscardValue(x =&gt; Ok)                ──▶ Fail ["sold out"]    (bindFunc not called)
        /// </code>
        /// </remarks>
        public VoidResult DiscardValue(Func<T, VoidResult> bindFunc)
            => Match(bindFunc.ThrowIfDefault(nameof(bindFunc)), Result.Fail);

        /// <summary>On success, returns the result <paramref name="bindFunc"/> gives for the value, without a value. A failure keeps the errors.</summary>
        /// <param name="bindFunc">Returns a result without a value from the value.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── DiscardValueAsync(async x =&gt; Ok)                ──▶ Ok
        /// Ok 1              ── DiscardValueAsync(async x =&gt; Fail ["declined"]) ──▶ Fail ["declined"]
        /// Fail ["sold out"] ── DiscardValueAsync(async x =&gt; Ok)                ──▶ Fail ["sold out"]    (bindFunc not called)
        /// </code>
        /// </remarks>
        public Task<VoidResult> DiscardValueAsync(Func<T, Task<VoidResult>> bindFunc)
            => Match(
                bindFunc.ThrowIfDefault(nameof(bindFunc)),
                error => Task.FromResult(error.Fail()));

        /// <summary>Drops the value: a success becomes a success with no value, and a failure keeps the errors.</summary>
        /// <remarks>
        /// <code>
        /// Ok 1              ── DiscardValue() ──▶ Ok
        /// Fail ["sold out"] ── DiscardValue() ──▶ Fail ["sold out"]
        /// </code>
        /// </remarks>
        public VoidResult DiscardValue()
            => Match(_ => Result.Ok(), Result.Fail);

        /// <summary>Returns the value on success, or the value <paramref name="func"/> gives for the errors on failure.</summary>
        /// <param name="func">Gives a value from the errors.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── ReturnOrValue(errors =&gt; 0) ──▶ 1    (func not called)
        /// Fail ["sold out"] ── ReturnOrValue(errors =&gt; 0) ──▶ 0
        /// </code>
        /// </remarks>
        public T ReturnOrValue(Func<IEnumerable<string>, T> func)
            => Match(Result.Id, func);

        /// <summary>Returns the value on success, or the value <paramref name="func"/> gives for the errors on failure.</summary>
        /// <param name="func">Gives a value from the errors.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── ReturnOrValueAsync(async errors =&gt; 0) ──▶ 1    (func not called)
        /// Fail ["sold out"] ── ReturnOrValueAsync(async errors =&gt; 0) ──▶ 0
        /// </code>
        /// </remarks>
        public Task<T> ReturnOrValueAsync(Func<IEnumerable<string>, Task<T>> func)
            => Match(Result.IdAsync, func);

        /// <summary>Returns the value on success. On failure, throws the exception <paramref name="failFunc"/> builds from the errors.</summary>
        /// <typeparam name="TExn">The type of the exception.</typeparam>
        /// <param name="failFunc">Builds the exception to throw from the errors.</param>
        /// <remarks>
        /// <code>
        /// Ok 1              ── ReturnOrFail(f) ──▶ 1    (f not called)
        /// Fail ["sold out"] ── ReturnOrFail(f) ──▶ throws f(["sold out"])
        /// </code>
        /// </remarks>
        public T ReturnOrFail<TExn>(Func<IEnumerable<string>, TExn> failFunc) where TExn : Exception
            => Match(Result.Id, err => throw failFunc.ThrowIfDefault(nameof(failFunc))(err));

        /// <summary>On success, casts the value to <typeparamref name="TCast"/>. A failure keeps the errors.</summary>
        /// <typeparam name="TCast">The type to cast the value to.</typeparam>
        /// <remarks>
        /// Throws <see cref="System.InvalidCastException"/> if the value isn't a <typeparamref name="TCast"/>.
        /// <code>
        /// Ok 1              ── Cast() ──▶ Ok (TCast)1    (throws if the value isn't a TCast)
        /// Fail ["sold out"] ── Cast() ──▶ Fail ["sold out"]
        /// </code>
        /// </remarks>
        public Result<TCast> Cast<TCast>() => Map(x => (TCast)(object)x!);

    }
}
