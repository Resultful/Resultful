using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Resultful.Utils;
using OneOf;

namespace Resultful
{
    /// <summary>A success with no value, or a failure holding a <typeparamref name="TError"/> error.</summary>
    /// <typeparam name="TError">The type of the error.</typeparam>
    /// <remarks>
    /// The zero value (<c>default</c>) is a success whose <see cref="Unit"/> is <c>null</c>, not <see cref="Unit.Value"/>.
    /// <code>
    /// Ok                a success with no value
    /// Fail "sold out"   a failure holding an error
    /// default           Ok    (its Unit is null)
    /// </code>
    /// </remarks>
    public struct VoidResult<TError>
    {
        //Private Members
        private OneOf<Unit, TError> _value;

        //Constructors
        internal VoidResult(Unit value)
            => _value = value;

        internal VoidResult(TError value)
            => _value = value;

        //Implicit Converters
        /// <summary>Converts a result whose value is <see cref="Unit"/> to a result with no value. Errors are kept.</summary>
        /// <param name="value">The result to convert.</param>
        /// <remarks>
        /// <code>
        /// Ok Unit.Value   ──▶ Ok
        /// Fail "sold out" ──▶ Fail "sold out"
        /// </code>
        /// </remarks>
        public static implicit operator VoidResult<TError>(Result<Unit, TError> value)
            => value.Match(
                result => Result.Ok<TError>(),
                error => error.Fail());

        /// <summary>Converts an error to a failure.</summary>
        /// <param name="value">The error.</param>
        /// <remarks>
        /// <code>
        /// "sold out" ──▶ Fail "sold out"
        /// </code>
        /// </remarks>
        public static implicit operator VoidResult<TError>(TError value)
            => value.Fail();

        /// <summary>Converts <see cref="Unit"/> to a success.</summary>
        /// <param name="value">The unit value. <c>null</c> also gives a success.</param>
        /// <remarks>
        /// <code>
        /// Unit.Value ──▶ Ok
        /// null       ──▶ Ok
        /// </code>
        /// </remarks>
        public static implicit operator VoidResult<TError>(Unit? value)
            => Result.Ok<TError>();

        //Local Methods
        // A success always passes Unit.Value, even for a default value whose stored Unit is null.
        private static Func<Unit, TResult> WithUnit<TResult>(Func<Unit, TResult> func) => _ => func(Unit.Value);

        private static Action<Unit> WithUnit(Action<Unit> action) => _ => action(Unit.Value);

        /// <summary>Calls <paramref name="successfulFunc"/> with <see cref="Unit.Value"/> on success, or <paramref name="errorFunc"/> with the error on failure, and returns what it returns.</summary>
        /// <typeparam name="TResult">The type both functions return.</typeparam>
        /// <param name="successfulFunc">Called on success.</param>
        /// <param name="errorFunc">Called with the error on failure.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── Match(successfulFunc, errorFunc) ──▶ successfulFunc(Unit.Value)    (errorFunc not called)
        /// Fail "sold out" ── Match(successfulFunc, errorFunc) ──▶ errorFunc("sold out")         (successfulFunc not called)
        /// </code>
        /// </remarks>
        public TResult Match<TResult>(Func<Unit, TResult> successfulFunc, Func<TError, TResult> errorFunc)
            => _value.Match(
                WithUnit(successfulFunc.ThrowIfDefault(nameof(successfulFunc))),
                errorFunc.ThrowIfDefault(nameof(errorFunc)));

        /// <summary>Calls <paramref name="successfulFunc"/> with <see cref="Unit.Value"/> on success, or <paramref name="errorFunc"/> with the error on failure.</summary>
        /// <param name="successfulFunc">Called on success.</param>
        /// <param name="errorFunc">Called with the error on failure.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── Switch(successfulFunc, errorFunc) ──▶ successfulFunc(Unit.Value) runs    (errorFunc not called)
        /// Fail "sold out" ── Switch(successfulFunc, errorFunc) ──▶ errorFunc("sold out") runs         (successfulFunc not called)
        /// </code>
        /// </remarks>
        public void Switch(Action<Unit> successfulFunc, Action<TError> errorFunc)
            => _value.Switch(
                WithUnit(successfulFunc.ThrowIfDefault(nameof(successfulFunc))),
                errorFunc.ThrowIfDefault(nameof(errorFunc)));

        /// <summary>Calls <paramref name="successfulFunc"/> with <see cref="Unit.Value"/> on success, or <paramref name="errorFunc"/> with the error on failure, and returns its task.</summary>
        /// <param name="successfulFunc">Called on success.</param>
        /// <param name="errorFunc">Called with the error on failure.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── SwitchAsync(successfulFunc, errorFunc) ──▶ successfulFunc(Unit.Value)'s task
        /// Fail "sold out" ── SwitchAsync(successfulFunc, errorFunc) ──▶ errorFunc("sold out")'s task
        /// </code>
        /// </remarks>
        public Task SwitchAsync(Func<Unit, Task> successfulFunc, Func<TError, Task> errorFunc)
            => _value.Match(
                WithUnit(successfulFunc.ThrowIfDefault(nameof(successfulFunc))),
                errorFunc.ThrowIfDefault(nameof(errorFunc)));

        /// <summary>Calls <paramref name="successfulFunc"/> with <see cref="Unit.Value"/> on success, or <paramref name="errorFunc"/> with the error on failure, and returns its task.</summary>
        /// <typeparam name="TResult">The type both functions return.</typeparam>
        /// <param name="successfulFunc">Called on success.</param>
        /// <param name="errorFunc">Called with the error on failure.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── MatchAsync(successfulFunc, errorFunc) ──▶ await successfulFunc(Unit.Value)    (errorFunc not called)
        /// Fail "sold out" ── MatchAsync(successfulFunc, errorFunc) ──▶ await errorFunc("sold out")         (successfulFunc not called)
        /// </code>
        /// </remarks>
        public Task<TResult> MatchAsync<TResult>(Func<Unit, Task<TResult>> successfulFunc, Func<TError, Task<TResult>> errorFunc) =>
            _value.Match(
                WithUnit(successfulFunc.ThrowIfDefault(nameof(successfulFunc))),
                errorFunc.ThrowIfDefault(nameof(errorFunc)));

        /// <summary>Returns the result as a <c>OneOf</c>: <c>T0</c> is the <see cref="Unit"/> of a success, <c>T1</c> is the error.</summary>
        /// <remarks>
        /// <code>
        /// Ok              ── ToOneOf() ──▶ T0 Unit.Value
        /// Fail "sold out" ── ToOneOf() ──▶ T1 "sold out"
        /// </code>
        /// </remarks>
        public OneOf<Unit, TError> ToOneOf() => _value;

        /// <summary>On success, returns the value <paramref name="mapFunc"/> gives as a success. A failure keeps the error and <paramref name="mapFunc"/> isn't called.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <param name="mapFunc">Gives the new value. Its argument is the success's <see cref="Unit"/>.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── Map(_ =&gt; 3) ──▶ Ok 3
        /// Fail "sold out" ── Map(_ =&gt; 3) ──▶ Fail "sold out"    (mapFunc not called)
        /// </code>
        /// </remarks>
        public Result<TResult, TError> Map<TResult>(Func<Unit, TResult> mapFunc)
            => Map2(Result.Id, mapFunc);

        /// <summary>On success, returns the value <paramref name="mapFunc"/> gives as a success. A failure keeps the error and <paramref name="mapFunc"/> isn't called.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <param name="mapFunc">Gives the new value. Its argument is the success's <see cref="Unit"/>.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── MapAsync(async _ =&gt; 3) ──▶ Ok 3
        /// Fail "sold out" ── MapAsync(async _ =&gt; 3) ──▶ Fail "sold out"    (mapFunc not called)
        /// </code>
        /// </remarks>
        public Task<Result<TResult, TError>> MapAsync<TResult>(Func<Unit, Task<TResult>> mapFunc)
            => BindValueAsync(async _ => (await mapFunc.ThrowIfDefault(nameof(mapFunc))(_).ConfigureAwait(false)).Ok<TResult, TError>());

        /// <summary>On success, returns <paramref name="value"/> as the success value. A failure keeps the error.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The new value.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── Map(3) ──▶ Ok 3
        /// Fail "sold out" ── Map(3) ──▶ Fail "sold out"
        /// </code>
        /// </remarks>
        public Result<T, TError> Map<T>(T value)
            => Map(_ => value);

        /// <summary>On success, awaits <paramref name="value"/> and returns its value as a success. A failure keeps the error, and <paramref name="value"/> isn't awaited.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The task that gives the new value.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── MapAsync(task of 3) ──▶ Ok 3
        /// Fail "sold out" ── MapAsync(task of 3) ──▶ Fail "sold out"    (task not awaited)
        /// </code>
        /// </remarks>
        public Task<Result<T, TError>> MapAsync<T>(Task<T> value)
            => MapAsync(_ => value);

        /// <summary>Maps both sides: the value with <paramref name="mapFunc"/> on success, or the error with <paramref name="errorMapFunc"/> on failure.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <typeparam name="TErrorResult">The type of the new error.</typeparam>
        /// <param name="errorMapFunc">Maps the error.</param>
        /// <param name="mapFunc">Gives the new value.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── Map2(f, _ =&gt; 3) ──▶ Ok 3                  (f not called)
        /// Fail "sold out" ── Map2(f, _ =&gt; 3) ──▶ Fail f("sold out")    (mapFunc not called)
        /// </code>
        /// </remarks>
        public Result<TResult, TErrorResult> Map2<TResult, TErrorResult>(Func<TError, TErrorResult> errorMapFunc, Func<Unit, TResult> mapFunc)
            => Match(
                success => mapFunc.ThrowIfDefault(nameof(mapFunc))(success).Ok<TResult, TErrorResult>(),
                errors => errorMapFunc.ThrowIfDefault(nameof(errorMapFunc))(errors).Fail<TResult, TErrorResult>());

        /// <summary>Maps both sides: the value with <paramref name="mapFunc"/> on success, or the error with <paramref name="errorMapFunc"/> on failure.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <typeparam name="TErrorResult">The type of the new error.</typeparam>
        /// <param name="errorMapFunc">Maps the error.</param>
        /// <param name="mapFunc">Gives the new value.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── Map2Async(f, async _ =&gt; 3) ──▶ Ok 3                          (f not called)
        /// Fail "sold out" ── Map2Async(f, async _ =&gt; 3) ──▶ Fail (await f("sold out"))    (mapFunc not called)
        /// </code>
        /// </remarks>
        public Task<Result<TResult, TErrorResult>> Map2Async<TResult, TErrorResult>(Func<TError, Task<TErrorResult>> errorMapFunc, Func<Unit, Task<TResult>> mapFunc)
            => Match(
                async success => (await mapFunc.ThrowIfDefault(nameof(mapFunc))(success).ConfigureAwait(false)).Ok<TResult, TErrorResult>(),
                async errors => (await errorMapFunc.ThrowIfDefault(nameof(errorMapFunc))(errors).ConfigureAwait(false)).Fail<TResult, TErrorResult>());


        /// <summary>On failure, returns the error <paramref name="errorMapFunc"/> gives for the error. A success keeps its value and <paramref name="errorMapFunc"/> isn't called.</summary>
        /// <typeparam name="TErrorResult">The type of the new error.</typeparam>
        /// <param name="errorMapFunc">Maps the error.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── MapError(f) ──▶ Ok    (f not called)
        /// Fail "sold out" ── MapError(f) ──▶ Fail f("sold out")
        /// </code>
        /// </remarks>
        public VoidResult<TErrorResult> MapError<TErrorResult>(Func<TError, TErrorResult> errorMapFunc)
            => Map2(errorMapFunc, Result.Id);

        /// <summary>On failure, returns the error <paramref name="errorMapFunc"/> gives for the error. A success keeps its value and <paramref name="errorMapFunc"/> isn't called.</summary>
        /// <typeparam name="TErrorResult">The type of the new error.</typeparam>
        /// <param name="errorMapFunc">Maps the error.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── MapErrorAsync(f) ──▶ Ok    (f not called)
        /// Fail "sold out" ── MapErrorAsync(f) ──▶ Fail (await f("sold out"))
        /// </code>
        /// </remarks>
        public Task<VoidResult<TErrorResult>> MapErrorAsync<TErrorResult>(Func<TError, Task<TErrorResult>> errorMapFunc)
            => Match(
                success => Task.FromResult(Result.Ok<TErrorResult>()),
                async errors => (await errorMapFunc.ThrowIfDefault(nameof(errorMapFunc))(errors).ConfigureAwait(false)).Fail());

        /// <summary>On failure, maps the error to a list of error messages. A success keeps its value.</summary>
        /// <param name="errorMapFunc">Maps the error.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── MapError(e =&gt; ["sold out", "declined"]) ──▶ Ok    (errorMapFunc not called)
        /// Fail "sold out" ── MapError(e =&gt; ["sold out", "declined"]) ──▶ Fail ["sold out", "declined"]
        /// </code>
        /// </remarks>
        public VoidResult MapError(Func<TError, IEnumerable<string>> errorMapFunc)
            => Map2(errorMapFunc, Result.Id);

        /// <summary>On failure, maps the error to a list of error messages. A success keeps its value.</summary>
        /// <param name="errorMapFunc">Maps the error.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── MapErrorAsync(async e =&gt; ["sold out", "declined"]) ──▶ Ok    (errorMapFunc not called)
        /// Fail "sold out" ── MapErrorAsync(async e =&gt; ["sold out", "declined"]) ──▶ Fail ["sold out", "declined"]
        /// </code>
        /// </remarks>
        public Task<VoidResult> MapErrorAsync(Func<TError, Task<IEnumerable<string>>> errorMapFunc)
            => Match(
                success => Task.FromResult(Result.Ok()),
                async errors => (await errorMapFunc.ThrowIfDefault(nameof(errorMapFunc))(errors).ConfigureAwait(false)).Fail());

        /// <summary>On success, returns what <paramref name="bindFunc"/> returns. A failure keeps the error and <paramref name="bindFunc"/> isn't called.</summary>
        /// <param name="bindFunc">Returns the next result. Its argument is the success's <see cref="Unit"/>.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── Bind(_ =&gt; Ok)              ──▶ Ok
        /// Ok              ── Bind(_ =&gt; Fail "declined") ──▶ Fail "declined"
        /// Fail "sold out" ── Bind(_ =&gt; Ok)              ──▶ Fail "sold out"    (bindFunc not called)
        /// </code>
        /// </remarks>
        public VoidResult<TError> Bind(Func<Unit, VoidResult<TError>> bindFunc)
            => Match(
                bindFunc.ThrowIfDefault(nameof(bindFunc)),
                Result.Fail);

        /// <summary>On success, returns what <paramref name="bindFunc"/> returns. A failure keeps the error and <paramref name="bindFunc"/> isn't called.</summary>
        /// <param name="bindFunc">Returns the next result. Its argument is the success's <see cref="Unit"/>.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── BindAsync(async _ =&gt; Ok)              ──▶ Ok
        /// Ok              ── BindAsync(async _ =&gt; Fail "declined") ──▶ Fail "declined"
        /// Fail "sold out" ── BindAsync(async _ =&gt; Ok)              ──▶ Fail "sold out"    (bindFunc not called)
        /// </code>
        /// </remarks>
        public Task<VoidResult<TError>> BindAsync(Func<Unit, Task<VoidResult<TError>>> bindFunc)
            => Match(
                bindFunc.ThrowIfDefault(nameof(bindFunc)),
                error => Task.FromResult(error.Fail()));

        /// <summary>On success, returns what <paramref name="bindFunc"/> returns. A failure keeps the error and <paramref name="bindFunc"/> isn't called.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="bindFunc">Returns the next result. Its argument is the success's <see cref="Unit"/>.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── BindValue(_ =&gt; Ok 3)            ──▶ Ok 3
        /// Ok              ── BindValue(_ =&gt; Fail "declined") ──▶ Fail "declined"
        /// Fail "sold out" ── BindValue(_ =&gt; Ok 3)            ──▶ Fail "sold out"    (bindFunc not called)
        /// </code>
        /// </remarks>
        public Result<T, TError> BindValue<T>(Func<Unit, Result<T, TError>> bindFunc)
            => Match(
                bindFunc.ThrowIfDefault(nameof(bindFunc)),
                Result.Fail<T, TError>);

        /// <summary>On success, returns what <paramref name="bindFunc"/> returns. A failure keeps the error and <paramref name="bindFunc"/> isn't called.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="bindFunc">Returns the next result. Its argument is the success's <see cref="Unit"/>.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── BindValueAsync(async _ =&gt; Ok 3)            ──▶ Ok 3
        /// Ok              ── BindValueAsync(async _ =&gt; Fail "declined") ──▶ Fail "declined"
        /// Fail "sold out" ── BindValueAsync(async _ =&gt; Ok 3)            ──▶ Fail "sold out"    (bindFunc not called)
        /// </code>
        /// </remarks>
        public Task<Result<T, TError>> BindValueAsync<T>(Func<Unit, Task<Result<T, TError>>> bindFunc)
            => Match(
                bindFunc.ThrowIfDefault(nameof(bindFunc)),
                error => Task.FromResult(error.Fail<T, TError>()));

        /// <summary>Calls <paramref name="action"/> on success, and returns the result unchanged. Nothing is called on a failure.</summary>
        /// <param name="action">Called on success.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── Tee(log) ──▶ Ok                 (log(Unit.Value) runs)
        /// Fail "sold out" ── Tee(log) ──▶ Fail "sold out"    (log not called)
        /// </code>
        /// </remarks>
        public VoidResult<TError> Tee(Action<Unit> action)
            => Map(_ =>
            {
                action.ThrowIfDefault(nameof(action))(_);
                return _;
            });

        /// <summary>Calls <paramref name="asyncFunc"/> on success, awaits it, and returns the result unchanged. Nothing is called on a failure.</summary>
        /// <param name="asyncFunc">Called on success.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── TeeAsync(log) ──▶ Ok                 (await log(Unit.Value))
        /// Fail "sold out" ── TeeAsync(log) ──▶ Fail "sold out"    (log not called)
        /// </code>
        /// </remarks>
        public async Task<VoidResult<TError>> TeeAsync(Func<Unit, Task> asyncFunc)
            => await MapAsync(async _ =>
            {
                await asyncFunc.ThrowIfDefault(nameof(asyncFunc))(_).ConfigureAwait(false);
                return Unit.Value;
            }).ConfigureAwait(false);


        /// <summary>Calls <paramref name="action"/> with the error on failure, and returns the result unchanged. Nothing is called on a success.</summary>
        /// <param name="action">Called with the error.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── TeeError(log) ──▶ Ok                 (log not called)
        /// Fail "sold out" ── TeeError(log) ──▶ Fail "sold out"    (log("sold out") runs)
        /// </code>
        /// </remarks>
        public VoidResult<TError> TeeError(Action<TError> action)
            => MapError(error =>
            {
                action.ThrowIfDefault(nameof(action))(error);
                return error;
            });

        /// <summary>Calls <paramref name="asyncFunc"/> with the error on failure, awaits it, and returns the result unchanged. Nothing is called on a success.</summary>
        /// <param name="asyncFunc">Called with the error.</param>
        /// <remarks>
        /// <code>
        /// Ok              ── TeeErrorAsync(log) ──▶ Ok                 (log not called)
        /// Fail "sold out" ── TeeErrorAsync(log) ──▶ Fail "sold out"    (await log("sold out"))
        /// </code>
        /// </remarks>
        public async Task<VoidResult<TError>> TeeErrorAsync(Func<TError, Task> asyncFunc)
            => await MapErrorAsync(async error =>
            {
                await asyncFunc.ThrowIfDefault(nameof(asyncFunc))(error).ConfigureAwait(false);
                return error;
            }).ConfigureAwait(false);

        /// <summary>On failure, casts the error to <typeparamref name="TCast"/>. A success stays a success.</summary>
        /// <typeparam name="TCast">The type to cast the error to.</typeparam>
        /// <remarks>
        /// Throws <see cref="System.InvalidCastException"/> if the error isn't a <typeparamref name="TCast"/>.
        /// <code>
        /// Ok              ── CastError() ──▶ Ok
        /// Fail "sold out" ── CastError() ──▶ Fail (TCast)"sold out"    (throws if the error isn't a TCast)
        /// </code>
        /// </remarks>
        public VoidResult<TCast> CastError<TCast>() => MapError(x => (TCast)(object)x!);

    }

}
