using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Resultful.Utils;
using OneOf.Types;
using OneOf;

namespace Resultful
{
    /// <summary>A success holding a <typeparamref name="T"/> value, or a failure holding a <typeparamref name="TError"/> error.</summary>
    /// <typeparam name="T">The type of the success value.</typeparam>
    /// <typeparam name="TError">The type of the error.</typeparam>
    /// <remarks>
    /// The zero value (<c>default</c>) is a success holding <c>default(T)</c>.
    /// <code>
    /// Ok 3              a success holding a value
    /// Fail "sold out"   a failure holding an error
    /// default           Ok default(T)
    /// </code>
    /// </remarks>
    public struct Result<T, TError>
    {
        //Private Members
        private OneOf<T, TError> _value;

        //Constructors
        internal Result(T value)
            => _value = value;

        internal Result(TError value)
            => _value = value;

        //Implicit Converters
        /// <summary>Converts an error to a failure.</summary>
        /// <param name="value">The error.</param>
        /// <remarks>
        /// <code>
        /// "sold out" ──▶ Fail "sold out"
        /// </code>
        /// </remarks>
        public static implicit operator Result<T, TError>(TError value)
            => value.Fail<T, TError>();

        /// <summary>Converts a value to a success.</summary>
        /// <param name="value">The value.</param>
        /// <remarks>
        /// <code>
        /// 1 ──▶ Ok 1
        /// </code>
        /// </remarks>
        public static implicit operator Result<T, TError>(T value)
            => value.Ok<T, TError>();

        //Local Methods
        /// <summary>Calls <paramref name="successfulFunc"/> with the success value on success, or <paramref name="errorFunc"/> with the error on failure.</summary>
        /// <param name="successfulFunc">Called with the value on success.</param>
        /// <param name="errorFunc">Called with the error on failure.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── Switch(successfulFunc, errorFunc) ──▶ successfulFunc(1) runs        (errorFunc not called)
        /// Fail "sold out" ── Switch(successfulFunc, errorFunc) ──▶ errorFunc("sold out") runs    (successfulFunc not called)
        /// </code>
        /// </remarks>
        public void Switch(Action<T> successfulFunc, Action<TError> errorFunc)
            => _value.Switch(
                successfulFunc.ThrowIfDefault(nameof(successfulFunc)),
                errorFunc.ThrowIfDefault(nameof(errorFunc)));

        /// <summary>Calls <paramref name="successfulFunc"/> with the success value on success, or <paramref name="errorFunc"/> with the error on failure, and returns what it returns.</summary>
        /// <typeparam name="TResult">The type both functions return.</typeparam>
        /// <param name="successfulFunc">Called with the value on success.</param>
        /// <param name="errorFunc">Called with the error on failure.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── Match(successfulFunc, errorFunc) ──▶ successfulFunc(1)        (errorFunc not called)
        /// Fail "sold out" ── Match(successfulFunc, errorFunc) ──▶ errorFunc("sold out")    (successfulFunc not called)
        /// </code>
        /// </remarks>
        public TResult Match<TResult>(Func<T, TResult> successfulFunc, Func<TError, TResult> errorFunc) =>
            _value.Match(
                successfulFunc.ThrowIfDefault(nameof(successfulFunc)),
                errorFunc.ThrowIfDefault(nameof(errorFunc)));

        /// <summary>Calls <paramref name="successfulFunc"/> with the success value on success, or <paramref name="errorFunc"/> with the error on failure, and returns its task.</summary>
        /// <param name="successfulFunc">Called with the value on success.</param>
        /// <param name="errorFunc">Called with the error on failure.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── SwitchAsync(successfulFunc, errorFunc) ──▶ successfulFunc(1)'s task
        /// Fail "sold out" ── SwitchAsync(successfulFunc, errorFunc) ──▶ errorFunc("sold out")'s task
        /// </code>
        /// </remarks>
        public Task SwitchAsync(Func<T, Task> successfulFunc, Func<TError, Task> errorFunc)
            => _value.Match(
                successfulFunc.ThrowIfDefault(nameof(successfulFunc)),
                errorFunc.ThrowIfDefault(nameof(errorFunc)));

        /// <summary>Calls <paramref name="successfulFunc"/> with the success value on success, or <paramref name="errorFunc"/> with the error on failure, and returns its task.</summary>
        /// <typeparam name="TResult">The type both functions return.</typeparam>
        /// <param name="successfulFunc">Called with the value on success.</param>
        /// <param name="errorFunc">Called with the error on failure.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── MatchAsync(successfulFunc, errorFunc) ──▶ await successfulFunc(1)        (errorFunc not called)
        /// Fail "sold out" ── MatchAsync(successfulFunc, errorFunc) ──▶ await errorFunc("sold out")    (successfulFunc not called)
        /// </code>
        /// </remarks>
        public Task<TResult> MatchAsync<TResult>(Func<T, Task<TResult>> successfulFunc, Func<TError, Task<TResult>> errorFunc) =>
            _value.Match(
                successfulFunc.ThrowIfDefault(nameof(successfulFunc)),
                errorFunc.ThrowIfDefault(nameof(errorFunc)));

        /// <summary>Returns the result as a <c>OneOf</c>: <c>T0</c> is the success value, <c>T1</c> is the error.</summary>
        /// <remarks>
        /// <code>
        /// Ok 1            ── ToOneOf() ──▶ T0 1
        /// Fail "sold out" ── ToOneOf() ──▶ T1 "sold out"
        /// </code>
        /// </remarks>
        public OneOf<T, TError> ToOneOf() => _value;

        /// <summary>On success, returns what <paramref name="bindFunc"/> returns for the value. A failure keeps the error and <paramref name="bindFunc"/> isn't called.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <param name="bindFunc">Returns the next result from the value.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── Bind(x =&gt; Ok (x + 1))      ──▶ Ok 2
        /// Ok 1            ── Bind(x =&gt; Fail "declined") ──▶ Fail "declined"
        /// Fail "sold out" ── Bind(x =&gt; Ok (x + 1))      ──▶ Fail "sold out"    (bindFunc not called)
        /// </code>
        /// </remarks>
        public Result<TResult, TError> Bind<TResult>(Func<T, Result<TResult, TError>> bindFunc)
            => Match(bindFunc.ThrowIfDefault(nameof(bindFunc)), Result.Fail<TResult, TError>);

        /// <summary>On success, returns what <paramref name="bindFunc"/> returns for the value. A failure keeps the error and <paramref name="bindFunc"/> isn't called.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <param name="bindFunc">Returns the next result from the value.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── BindAsync(async x =&gt; Ok (x + 1))      ──▶ Ok 2
        /// Ok 1            ── BindAsync(async x =&gt; Fail "declined") ──▶ Fail "declined"
        /// Fail "sold out" ── BindAsync(async x =&gt; Ok (x + 1))      ──▶ Fail "sold out"    (bindFunc not called)
        /// </code>
        /// </remarks>
        public Task<Result<TResult, TError>> BindAsync<TResult>(Func<T, Task<Result<TResult, TError>>> bindFunc)
            => Match(bindFunc.ThrowIfDefault(nameof(bindFunc)), errors => Task.FromResult(errors.Fail<TResult, TError>()));

        /// <summary>On success, returns the value <paramref name="mapFunc"/> gives for the value, as a success. A failure keeps the error and <paramref name="mapFunc"/> isn't called.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <param name="mapFunc">Maps the value.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── Map(x =&gt; x + 1) ──▶ Ok 2
        /// Fail "sold out" ── Map(x =&gt; x + 1) ──▶ Fail "sold out"    (mapFunc not called)
        /// </code>
        /// </remarks>
        public Result<TResult, TError> Map<TResult>(Func<T, TResult> mapFunc)
            => Map2(Result.Id, mapFunc);

        /// <summary>On success, returns the value <paramref name="mapFunc"/> gives for the value, as a success. A failure keeps the error and <paramref name="mapFunc"/> isn't called.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <param name="mapFunc">Maps the value.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── MapAsync(async x =&gt; x + 1) ──▶ Ok 2
        /// Fail "sold out" ── MapAsync(async x =&gt; x + 1) ──▶ Fail "sold out"    (mapFunc not called)
        /// </code>
        /// </remarks>
        public Task<Result<TResult, TError>> MapAsync<TResult>(Func<T, Task<TResult>> mapFunc)
            => Map2Async(Task.FromResult, mapFunc);

        /// <summary>On failure, returns the error <paramref name="errorMapFunc"/> gives for the error. A success keeps its value and <paramref name="errorMapFunc"/> isn't called.</summary>
        /// <typeparam name="TErrorResult">The type of the new error.</typeparam>
        /// <param name="errorMapFunc">Maps the error.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── MapError(f) ──▶ Ok 1    (f not called)
        /// Fail "sold out" ── MapError(f) ──▶ Fail f("sold out")
        /// </code>
        /// </remarks>
        public Result<T, TErrorResult> MapError<TErrorResult>(Func<TError, TErrorResult> errorMapFunc)
            => Map2(errorMapFunc, Result.Id);

        /// <summary>On failure, returns the error <paramref name="errorMapFunc"/> gives for the error. A success keeps its value and <paramref name="errorMapFunc"/> isn't called.</summary>
        /// <typeparam name="TErrorResult">The type of the new error.</typeparam>
        /// <param name="errorMapFunc">Maps the error.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── MapErrorAsync(f) ──▶ Ok 1    (f not called)
        /// Fail "sold out" ── MapErrorAsync(f) ──▶ Fail (await f("sold out"))
        /// </code>
        /// </remarks>
        public Task<Result<T, TErrorResult>> MapErrorAsync<TErrorResult>(Func<TError, Task<TErrorResult>> errorMapFunc)
            => Map2Async(errorMapFunc, Task.FromResult);

        /// <summary>On failure, maps the error to a list of error messages. A success keeps its value.</summary>
        /// <param name="errorMapFunc">Maps the error.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── MapError(e =&gt; ["sold out", "declined"]) ──▶ Ok 1    (errorMapFunc not called)
        /// Fail "sold out" ── MapError(e =&gt; ["sold out", "declined"]) ──▶ Fail ["sold out", "declined"]
        /// </code>
        /// </remarks>
        public Result<T> MapError(Func<TError, IEnumerable<string>> errorMapFunc)
            => Map2(errorMapFunc, Result.Id);

        /// <summary>On failure, maps the error to a list of error messages. A success keeps its value.</summary>
        /// <param name="errorMapFunc">Maps the error.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── MapErrorAsync(async e =&gt; ["sold out", "declined"]) ──▶ Ok 1    (errorMapFunc not called)
        /// Fail "sold out" ── MapErrorAsync(async e =&gt; ["sold out", "declined"]) ──▶ Fail ["sold out", "declined"]
        /// </code>
        /// </remarks>
        public Task<Result<T>> MapErrorAsync(Func<TError, Task<IEnumerable<string>>> errorMapFunc)
            => Match(
                item => Task.FromResult(item.Ok()),
                async error => (await errorMapFunc.ThrowIfDefault(nameof(errorMapFunc))(error).ConfigureAwait(false)).Fail<T>());

        /// <summary>Maps both sides: the value with <paramref name="mapFunc"/> on success, or the error with <paramref name="errorMapFunc"/> on failure.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <typeparam name="TErrorResult">The type of the new error.</typeparam>
        /// <param name="errorMapFunc">Maps the error.</param>
        /// <param name="mapFunc">Maps the value.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── Map2(f, x =&gt; x + 1) ──▶ Ok 2                  (f not called)
        /// Fail "sold out" ── Map2(f, x =&gt; x + 1) ──▶ Fail f("sold out")    (mapFunc not called)
        /// </code>
        /// </remarks>
        public Result<TResult, TErrorResult> Map2<TResult, TErrorResult>(Func<TError, TErrorResult> errorMapFunc, Func<T, TResult> mapFunc)
            => Match(
                success => mapFunc.ThrowIfDefault(nameof(mapFunc))(success).Ok<TResult, TErrorResult>(),
                errors => errorMapFunc.ThrowIfDefault(nameof(errorMapFunc))(errors).Fail<TResult, TErrorResult>());

        /// <summary>Maps both sides: the value with <paramref name="mapFunc"/> on success, or the error with <paramref name="errorMapFunc"/> on failure.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <typeparam name="TErrorResult">The type of the new error.</typeparam>
        /// <param name="errorMapFunc">Maps the error.</param>
        /// <param name="mapFunc">Maps the value.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── Map2Async(f, async x =&gt; x + 1) ──▶ Ok 2                          (f not called)
        /// Fail "sold out" ── Map2Async(f, async x =&gt; x + 1) ──▶ Fail (await f("sold out"))    (mapFunc not called)
        /// </code>
        /// </remarks>
        public Task<Result<TResult, TErrorResult>> Map2Async<TResult, TErrorResult>(
            Func<TError, Task<TErrorResult>> errorMapFunc, Func<T, Task<TResult>> mapFunc)
            => Match(
                async success => (await mapFunc.ThrowIfDefault(nameof(mapFunc))(success).ConfigureAwait(false)).Ok<TResult, TErrorResult>(),
                async error => (await errorMapFunc.ThrowIfDefault(nameof(errorMapFunc))(error).ConfigureAwait(false)).Fail<TResult, TErrorResult>());

        /// <summary>Calls <paramref name="teeAction"/> with the value on success, and returns the result unchanged. Nothing is called on a failure.</summary>
        /// <param name="teeAction">Called with the value.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── Tee(log) ──▶ Ok 1               (log(1) runs)
        /// Fail "sold out" ── Tee(log) ──▶ Fail "sold out"    (log not called)
        /// </code>
        /// </remarks>
        public Result<T, TError> Tee(Action<T> teeAction)
            => Map(x =>
            {
                teeAction.ThrowIfDefault(nameof(teeAction))(x);
                return x;
            });

        /// <summary>Calls <paramref name="asyncFunc"/> with the value on success, awaits it, and returns the result unchanged. Nothing is called on a failure.</summary>
        /// <param name="asyncFunc">Called with the value.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── TeeAsync(log) ──▶ Ok 1               (await log(1))
        /// Fail "sold out" ── TeeAsync(log) ──▶ Fail "sold out"    (log not called)
        /// </code>
        /// </remarks>
        public async Task<Result<T, TError>> TeeAsync(Func<T, Task> asyncFunc)
            => await MapAsync(async item =>
            {
                await asyncFunc.ThrowIfDefault(nameof(asyncFunc))(item).ConfigureAwait(false);
                return item;
            }).ConfigureAwait(false);

        /// <summary>Calls <paramref name="teeAction"/> with the error on failure, and returns the result unchanged. Nothing is called on a success.</summary>
        /// <param name="teeAction">Called with the error.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── TeeError(log) ──▶ Ok 1               (log not called)
        /// Fail "sold out" ── TeeError(log) ──▶ Fail "sold out"    (log("sold out") runs)
        /// </code>
        /// </remarks>
        public Result<T, TError> TeeError(Action<TError> teeAction)
            => MapError(x =>
            {
                teeAction.ThrowIfDefault(nameof(teeAction))(x);
                return x;
            });

        /// <summary>Calls <paramref name="asyncFunc"/> with the error on failure, awaits it, and returns the result unchanged. Nothing is called on a success.</summary>
        /// <param name="asyncFunc">Called with the error.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── TeeErrorAsync(log) ──▶ Ok 1               (log not called)
        /// Fail "sold out" ── TeeErrorAsync(log) ──▶ Fail "sold out"    (await log("sold out"))
        /// </code>
        /// </remarks>
        public async Task<Result<T, TError>> TeeErrorAsync(Func<TError, Task> asyncFunc)
            => await MapErrorAsync(async item =>
            {
                await asyncFunc.ThrowIfDefault(nameof(asyncFunc))(item).ConfigureAwait(false);
                return item;
            }).ConfigureAwait(false);

        /// <summary>Converts to an option: the value on success, or None on failure, after calling <paramref name="errorAction"/> with the error.</summary>
        /// <param name="errorAction">Called with the error before it is dropped.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── DiscardError(log) ──▶ Some 1    (log not called)
        /// Fail "sold out" ── DiscardError(log) ──▶ None      (log("sold out") runs)
        /// </code>
        /// </remarks>
        public Option<T> DiscardError(Action<TError> errorAction)
            => Match(Option.Some, errors =>
            {
                errorAction.ThrowIfDefault(nameof(errorAction))(errors);
                return new None();
            });

        /// <summary>Converts to an option: the value on success, or None on failure, after calling <paramref name="errorAction"/> with the error.</summary>
        /// <param name="errorAction">Called with the error before it is dropped.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── DiscardErrorAsync(log) ──▶ Some 1    (log not called)
        /// Fail "sold out" ── DiscardErrorAsync(log) ──▶ None      (await log("sold out"))
        /// </code>
        /// </remarks>
        public Task<Option<T>> DiscardErrorAsync(Func<TError, Task> errorAction)
            => Match(
                item => Task.FromResult(item.Some()),
                async errors =>
                {
                    await errorAction.ThrowIfDefault(nameof(errorAction))(errors).ConfigureAwait(false);
                    return Option<T>.None;
                });

        /// <summary>Converts to an option: the value on success, or None on failure. The error is dropped.</summary>
        /// <remarks>
        /// <code>
        /// Ok 1            ── DiscardError() ──▶ Some 1
        /// Fail "sold out" ── DiscardError() ──▶ None
        /// </code>
        /// </remarks>
        public Option<T> DiscardError()
            => Match(Option.Some, _ => Option<T>.None);

        /// <summary>On success, returns the result <paramref name="bindFunc"/> gives for the value, without a value. A failure keeps the error.</summary>
        /// <param name="bindFunc">Returns a result without a value from the value.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── DiscardValue(x =&gt; Ok)              ──▶ Ok
        /// Ok 1            ── DiscardValue(x =&gt; Fail "declined") ──▶ Fail "declined"
        /// Fail "sold out" ── DiscardValue(x =&gt; Ok)              ──▶ Fail "sold out"    (bindFunc not called)
        /// </code>
        /// </remarks>
        public VoidResult<TError> DiscardValue(Func<T, VoidResult<TError>> bindFunc)
            => Match(bindFunc.ThrowIfDefault(nameof(bindFunc)), Result.Fail);

        /// <summary>On success, returns the result <paramref name="bindFunc"/> gives for the value, without a value. A failure keeps the error.</summary>
        /// <param name="bindFunc">Returns a result without a value from the value.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── DiscardValueAsync(async x =&gt; Ok)              ──▶ Ok
        /// Ok 1            ── DiscardValueAsync(async x =&gt; Fail "declined") ──▶ Fail "declined"
        /// Fail "sold out" ── DiscardValueAsync(async x =&gt; Ok)              ──▶ Fail "sold out"    (bindFunc not called)
        /// </code>
        /// </remarks>
        public Task<VoidResult<TError>> DiscardValueAsync(Func<T, Task<VoidResult<TError>>> bindFunc)
            => Match(
                bindFunc.ThrowIfDefault(nameof(bindFunc)),
                error => Task.FromResult(error.Fail()));


        /// <summary>Drops the value: a success becomes a success with no value, and a failure keeps the error.</summary>
        /// <remarks>
        /// <code>
        /// Ok 1            ── DiscardValue() ──▶ Ok
        /// Fail "sold out" ── DiscardValue() ──▶ Fail "sold out"
        /// </code>
        /// </remarks>
        public VoidResult<TError> DiscardValue()
            => DiscardValue(_ => Result.Ok<TError>());


        /// <summary>Returns the value on success, or the value <paramref name="func"/> gives for the error on failure.</summary>
        /// <param name="func">Gives a value from the error.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── ReturnOrValue(e =&gt; 0) ──▶ 1    (func not called)
        /// Fail "sold out" ── ReturnOrValue(e =&gt; 0) ──▶ 0
        /// </code>
        /// </remarks>
        public T ReturnOrValue(Func<TError, T> func)
            => Match(Result.Id, func);

        /// <summary>Returns the value on success, or the value <paramref name="func"/> gives for the error on failure.</summary>
        /// <param name="func">Gives a value from the error.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── ReturnOrValueAsync(async e =&gt; 0) ──▶ 1    (func not called)
        /// Fail "sold out" ── ReturnOrValueAsync(async e =&gt; 0) ──▶ 0
        /// </code>
        /// </remarks>
        public Task<T> ReturnOrValueAsync(Func<TError, Task<T>> func)
            => Match(Result.IdAsync, func);

        /// <summary>Returns the value on success. On failure, throws the exception <paramref name="failFunc"/> builds from the error.</summary>
        /// <typeparam name="TExn">The type of the exception.</typeparam>
        /// <param name="failFunc">Builds the exception to throw from the error.</param>
        /// <remarks>
        /// <code>
        /// Ok 1            ── ReturnOrFail(f) ──▶ 1    (f not called)
        /// Fail "sold out" ── ReturnOrFail(f) ──▶ throws f("sold out")
        /// </code>
        /// </remarks>
        public T ReturnOrFail<TExn>(Func<TError, TExn> failFunc) where TExn : Exception
            => Match(Result.Id, err => throw failFunc.ThrowIfDefault(nameof(failFunc))(err));

        /// <summary>On failure, casts the error to <typeparamref name="TCast"/>. A success keeps its value.</summary>
        /// <typeparam name="TCast">The type to cast the error to.</typeparam>
        /// <remarks>
        /// Throws <see cref="System.InvalidCastException"/> if the error isn't a <typeparamref name="TCast"/>.
        /// <code>
        /// Ok 1            ── CastError() ──▶ Ok 1
        /// Fail "sold out" ── CastError() ──▶ Fail (TCast)"sold out"    (throws if the error isn't a TCast)
        /// </code>
        /// </remarks>
        public Result<T, TCast> CastError<TCast>() => MapError(x => (TCast)(object)x!);

        /// <summary>On success, casts the value to <typeparamref name="TCast"/>. A failure keeps the error.</summary>
        /// <typeparam name="TCast">The type to cast the value to.</typeparam>
        /// <remarks>
        /// Throws <see cref="System.InvalidCastException"/> if the value isn't a <typeparamref name="TCast"/>.
        /// <code>
        /// Ok 1            ── Cast() ──▶ Ok (TCast)1    (throws if the value isn't a TCast)
        /// Fail "sold out" ── Cast() ──▶ Fail "sold out"
        /// </code>
        /// </remarks>
        public Result<TCast, TError> Cast<TCast>() => Map(x => (TCast)(object)x!);
    }
}
