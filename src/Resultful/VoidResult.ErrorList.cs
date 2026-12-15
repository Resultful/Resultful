using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Resultful.Utils;
using OneOf;

namespace Resultful
{
    /// <summary>A success with no value, or a failure holding a list of error messages.</summary>
    /// <remarks>
    /// The zero value (<c>default</c>) is a success whose <see cref="Unit"/> is <c>null</c>, not <see cref="Unit.Value"/>.
    /// <code>
    /// Ok                             a success with no value
    /// Fail ["sold out", "declined"]  a failure holding error messages
    /// default                        Ok    (its Unit is null)
    /// </code>
    /// </remarks>
    public struct VoidResult
    {
        //Private Members
        private OneOf<Unit, IEnumerable<string>> _value;

        //Constructors
        internal VoidResult(Unit value)
            => _value = value;

        internal VoidResult(IEnumerable<string> value)
            => _value = OneOf<Unit, IEnumerable<string>>.FromT1(value);

        //Implicit Converters
        /// <summary>Converts a result whose value is <see cref="Unit"/> to a result with no value. Errors are kept.</summary>
        /// <param name="value">The result to convert.</param>
        /// <remarks>
        /// <code>
        /// Ok Unit.Value     ──▶ Ok
        /// Fail ["sold out"] ──▶ Fail ["sold out"]
        /// </code>
        /// </remarks>
        public static implicit operator VoidResult(Result<Unit, IEnumerable<string>> value)
            => value.Match(_ => Result.Ok(), Result.Fail);

        /// <summary>Converts a result whose value is <see cref="Unit"/> to a result with no value. Errors are kept.</summary>
        /// <param name="value">The result to convert.</param>
        /// <remarks>
        /// <code>
        /// Ok Unit.Value     ──▶ Ok
        /// Fail ["sold out"] ──▶ Fail ["sold out"]
        /// </code>
        /// </remarks>
        public static implicit operator VoidResult(Result<Unit> value)
            => value.Match(_ => Result.Ok(), Result.Fail);

        /// <summary>Converts a result whose error is a list of messages to a <c>VoidResult</c>. Errors are kept.</summary>
        /// <param name="value">The result to convert.</param>
        /// <remarks>
        /// <code>
        /// Ok                ──▶ Ok
        /// Fail ["sold out"] ──▶ Fail ["sold out"]
        /// </code>
        /// </remarks>
        public static implicit operator VoidResult(VoidResult<IEnumerable<string>> value)
            => value.Match(_ => Result.Ok(), Result.Fail);

        /// <summary>Converts an array of messages to a failure with those errors.</summary>
        /// <param name="value">The error messages.</param>
        /// <remarks>
        /// Throws <see cref="System.ArgumentNullException"/> if the array is <c>null</c>.
        /// <code>
        /// new[] { "sold out", "declined" } ──▶ Fail ["sold out", "declined"]
        /// null                             ──▶ throws ArgumentNullException
        /// </code>
        /// </remarks>
        public static implicit operator VoidResult(string[] value)
            => Result.Fail(value.ThrowIfDefault(nameof(value)));

        /// <summary>Converts a list of messages to a failure with those errors.</summary>
        /// <param name="value">The error messages. They are copied.</param>
        /// <remarks>
        /// Throws <see cref="System.ArgumentNullException"/> if the list is <c>null</c>.
        /// <code>
        /// new List { "sold out", "declined" } ──▶ Fail ["sold out", "declined"]    (copied)
        /// null                                ──▶ throws ArgumentNullException
        /// </code>
        /// </remarks>
        public static implicit operator VoidResult(List<string> value)
            => Result.Fail(value.ThrowIfDefault(nameof(value)).ToArray());

        /// <summary>Converts a message to a failure with that one error.</summary>
        /// <param name="value">The error message.</param>
        /// <remarks>
        /// <code>
        /// "sold out" ──▶ Fail ["sold out"]
        /// </code>
        /// </remarks>
        public static implicit operator VoidResult(string value)
            => Result.Fail(value);

        /// <summary>Converts <see cref="Unit"/> to a success.</summary>
        /// <param name="value">The unit value. <c>null</c> also gives a success.</param>
        /// <remarks>
        /// <code>
        /// Unit.Value ──▶ Ok
        /// null       ──▶ Ok
        /// </code>
        /// </remarks>
        public static implicit operator VoidResult(Unit? value)
            => value!.Ok(); // null is accepted: the conversion to VoidResult gives a success holding Unit.Value.

        //Local Methods
        // A success always passes Unit.Value, even for a default value whose stored Unit is null.
        private static Func<Unit, TResult> WithUnit<TResult>(Func<Unit, TResult> func) => _ => func(Unit.Value);

        private static Action<Unit> WithUnit(Action<Unit> action) => _ => action(Unit.Value);

        /// <summary>Calls <paramref name="successfulFunc"/> with <see cref="Unit.Value"/> on success, or <paramref name="errorFunc"/> with the errors on failure, and returns what it returns.</summary>
        /// <typeparam name="TResult">The type both functions return.</typeparam>
        /// <param name="successfulFunc">Called on success.</param>
        /// <param name="errorFunc">Called with the errors on failure.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── Match(successfulFunc, errorFunc) ──▶ successfulFunc(Unit.Value)    (errorFunc not called)
        /// Fail ["sold out"] ── Match(successfulFunc, errorFunc) ──▶ errorFunc(["sold out"])       (successfulFunc not called)
        /// </code>
        /// </remarks>
        public TResult Match<TResult>(Func<Unit, TResult> successfulFunc, Func<IEnumerable<string>, TResult> errorFunc)
            => _value.Match(
                WithUnit(successfulFunc.ThrowIfDefault(nameof(successfulFunc))),
                errorFunc.ThrowIfDefault(nameof(errorFunc)));

        /// <summary>Calls <paramref name="successfulFunc"/> with <see cref="Unit.Value"/> on success, or <paramref name="errorFunc"/> with the errors on failure.</summary>
        /// <param name="successfulFunc">Called on success.</param>
        /// <param name="errorFunc">Called with the errors on failure.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── Switch(successfulFunc, errorFunc) ──▶ successfulFunc(Unit.Value) runs    (errorFunc not called)
        /// Fail ["sold out"] ── Switch(successfulFunc, errorFunc) ──▶ errorFunc(["sold out"]) runs       (successfulFunc not called)
        /// </code>
        /// </remarks>
        public void Switch(Action<Unit> successfulFunc, Action<IEnumerable<string>> errorFunc)
            => _value.Switch(
                WithUnit(successfulFunc.ThrowIfDefault(nameof(successfulFunc))),
                errorFunc.ThrowIfDefault(nameof(errorFunc)));

        /// <summary>Calls <paramref name="successfulFunc"/> with <see cref="Unit.Value"/> on success, or <paramref name="errorFunc"/> with the errors on failure, and returns its task.</summary>
        /// <param name="successfulFunc">Called on success.</param>
        /// <param name="errorFunc">Called with the errors on failure.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── SwitchAsync(successfulFunc, errorFunc) ──▶ successfulFunc(Unit.Value)'s task
        /// Fail ["sold out"] ── SwitchAsync(successfulFunc, errorFunc) ──▶ errorFunc(["sold out"])'s task
        /// </code>
        /// </remarks>
        public Task SwitchAsync(Func<Unit, Task> successfulFunc, Func<IEnumerable<string>, Task> errorFunc)
            => _value.Match(
                WithUnit(successfulFunc.ThrowIfDefault(nameof(successfulFunc))),
                errorFunc.ThrowIfDefault(nameof(errorFunc)));

        /// <summary>Calls <paramref name="successfulFunc"/> with <see cref="Unit.Value"/> on success, or <paramref name="errorFunc"/> with the errors on failure, and returns its task.</summary>
        /// <typeparam name="TResult">The type both functions return.</typeparam>
        /// <param name="successfulFunc">Called on success.</param>
        /// <param name="errorFunc">Called with the errors on failure.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── MatchAsync(successfulFunc, errorFunc) ──▶ await successfulFunc(Unit.Value)    (errorFunc not called)
        /// Fail ["sold out"] ── MatchAsync(successfulFunc, errorFunc) ──▶ await errorFunc(["sold out"])       (successfulFunc not called)
        /// </code>
        /// </remarks>
        public Task<TResult> MatchAsync<TResult>(Func<Unit, Task<TResult>> successfulFunc, Func<IEnumerable<string>, Task<TResult>> errorFunc) =>
            _value.Match(
                WithUnit(successfulFunc.ThrowIfDefault(nameof(successfulFunc))),
                errorFunc.ThrowIfDefault(nameof(errorFunc)));

        /// <summary>Returns the result as a <c>OneOf</c>: <c>T0</c> is the <see cref="Unit"/> of a success, <c>T1</c> is the errors.</summary>
        /// <remarks>
        /// <code>
        /// Ok                ── ToOneOf() ──▶ T0 Unit.Value
        /// Fail ["sold out"] ── ToOneOf() ──▶ T1 ["sold out"]
        /// </code>
        /// </remarks>
        public OneOf<Unit, IEnumerable<string>> ToOneOf() => _value;

        /// <summary>On success, returns the value <paramref name="mapFunc"/> gives as a success. A failure keeps the errors and <paramref name="mapFunc"/> isn't called.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <param name="mapFunc">Gives the new value. Its argument is the success's <see cref="Unit"/>.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── Map(_ =&gt; 3) ──▶ Ok 3
        /// Fail ["sold out"] ── Map(_ =&gt; 3) ──▶ Fail ["sold out"]    (mapFunc not called)
        /// </code>
        /// </remarks>
        public Result<TResult> Map<TResult>(Func<Unit, TResult> mapFunc)
            => Map2(Result.Id, mapFunc);

        /// <summary>On success, returns the value <paramref name="mapFunc"/> gives as a success. A failure keeps the errors and <paramref name="mapFunc"/> isn't called.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <param name="mapFunc">Gives the new value. Its argument is the success's <see cref="Unit"/>.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── MapAsync(async _ =&gt; 3) ──▶ Ok 3
        /// Fail ["sold out"] ── MapAsync(async _ =&gt; 3) ──▶ Fail ["sold out"]    (mapFunc not called)
        /// </code>
        /// </remarks>
        public Task<Result<TResult>> MapAsync<TResult>(Func<Unit, Task<TResult>> mapFunc)
            => BindValueAsync(async _ => (await mapFunc.ThrowIfDefault(nameof(mapFunc))(_).ConfigureAwait(false)).Ok());

        /// <summary>On success, returns <paramref name="value"/> as the success value. A failure keeps the errors.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The new value.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── Map(3) ──▶ Ok 3
        /// Fail ["sold out"] ── Map(3) ──▶ Fail ["sold out"]
        /// </code>
        /// </remarks>
        public Result<T> Map<T>(T value)
            => Map(_ => value);

        /// <summary>On success, awaits <paramref name="value"/> and returns its value as a success. A failure keeps the errors, and <paramref name="value"/> isn't awaited.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The task that gives the new value.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── MapAsync(task of 3) ──▶ Ok 3
        /// Fail ["sold out"] ── MapAsync(task of 3) ──▶ Fail ["sold out"]    (task not awaited)
        /// </code>
        /// </remarks>
        public Task<Result<T>> MapAsync<T>(Task<T> value)
            => MapAsync(_ => value);

        /// <summary>Maps both sides: the value with <paramref name="mapFunc"/> on success, or the errors with <paramref name="errorMapFunc"/> on failure.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="errorMapFunc">Maps the errors.</param>
        /// <param name="mapFunc">Gives the new value.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── Map2(f, _ =&gt; 3) ──▶ Ok 3                    (f not called)
        /// Fail ["sold out"] ── Map2(f, _ =&gt; 3) ──▶ Fail f(["sold out"])    (mapFunc not called)
        /// </code>
        /// </remarks>
        public Result<TResult, TError> Map2<TResult, TError>(Func<IEnumerable<string>, TError> errorMapFunc, Func<Unit, TResult> mapFunc)
            => Match(
                success => mapFunc.ThrowIfDefault(nameof(mapFunc))(success).Ok<TResult, TError>(),
                errors => errorMapFunc.ThrowIfDefault(nameof(errorMapFunc))(errors).Fail<TResult, TError>());

        /// <summary>Maps both sides: the value with <paramref name="mapFunc"/> on success, or the errors with <paramref name="errorMapFunc"/> on failure.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="errorMapFunc">Maps the errors.</param>
        /// <param name="mapFunc">Gives the new value.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── Map2Async(f, async _ =&gt; 3) ──▶ Ok 3                            (f not called)
        /// Fail ["sold out"] ── Map2Async(f, async _ =&gt; 3) ──▶ Fail (await f(["sold out"]))    (mapFunc not called)
        /// </code>
        /// </remarks>
        public Task<Result<TResult, TError>> Map2Async<TResult, TError>(Func<IEnumerable<string>, Task<TError>> errorMapFunc, Func<Unit, Task<TResult>> mapFunc)
            => Match(
                async success => (await mapFunc.ThrowIfDefault(nameof(mapFunc))(success).ConfigureAwait(false)).Ok<TResult, TError>(),
                async errors => (await errorMapFunc.ThrowIfDefault(nameof(errorMapFunc))(errors).ConfigureAwait(false)).Fail<TResult, TError>());

        /// <summary>On failure, returns the error <paramref name="errorMapFunc"/> gives for the errors. A success keeps its value and <paramref name="errorMapFunc"/> isn't called.</summary>
        /// <typeparam name="TErrorResult">The type of the new error.</typeparam>
        /// <param name="errorMapFunc">Maps the errors.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── MapError(f) ──▶ Ok    (f not called)
        /// Fail ["sold out"] ── MapError(f) ──▶ Fail f(["sold out"])
        /// </code>
        /// </remarks>
        public VoidResult<TErrorResult> MapError<TErrorResult>(Func<IEnumerable<string>, TErrorResult> errorMapFunc)
            => Map2(errorMapFunc, Result.Id);

        /// <summary>On failure, returns the error <paramref name="errorMapFunc"/> gives for the errors. A success keeps its value and <paramref name="errorMapFunc"/> isn't called.</summary>
        /// <typeparam name="TErrorResult">The type of the new error.</typeparam>
        /// <param name="errorMapFunc">Maps the errors.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── MapErrorAsync(f) ──▶ Ok    (f not called)
        /// Fail ["sold out"] ── MapErrorAsync(f) ──▶ Fail (await f(["sold out"]))
        /// </code>
        /// </remarks>
        public Task<VoidResult<TErrorResult>> MapErrorAsync<TErrorResult>(Func<IEnumerable<string>, Task<TErrorResult>> errorMapFunc)
            => Match(
                success => Task.FromResult(Result.Ok<TErrorResult>()),
                async errors => (await errorMapFunc.ThrowIfDefault(nameof(errorMapFunc))(errors).ConfigureAwait(false)).Fail());

        /// <summary>On failure, returns the error <paramref name="errorMapFunc"/> gives for the errors. A success keeps its value and <paramref name="errorMapFunc"/> isn't called.</summary>
        /// <param name="errorMapFunc">Maps the errors.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── MapError(f) ──▶ Ok    (f not called)
        /// Fail ["sold out"] ── MapError(f) ──▶ Fail f(["sold out"])
        /// </code>
        /// </remarks>
        public VoidResult MapError(Func<IEnumerable<string>, IEnumerable<string>> errorMapFunc)
            => Map2(errorMapFunc, Result.Id);

        /// <summary>On failure, returns the error <paramref name="errorMapFunc"/> gives for the errors. A success keeps its value and <paramref name="errorMapFunc"/> isn't called.</summary>
        /// <param name="errorMapFunc">Maps the errors.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── MapErrorAsync(f) ──▶ Ok    (f not called)
        /// Fail ["sold out"] ── MapErrorAsync(f) ──▶ Fail (await f(["sold out"]))
        /// </code>
        /// </remarks>
        public Task<VoidResult> MapErrorAsync(Func<IEnumerable<string>, Task<IEnumerable<string>>> errorMapFunc)
            => Match(
                success => Task.FromResult(Result.Ok()),
                async errors => (await errorMapFunc.ThrowIfDefault(nameof(errorMapFunc))(errors).ConfigureAwait(false)).Fail());



        /// <summary>On success, returns what <paramref name="bindFunc"/> returns. A failure keeps the errors and <paramref name="bindFunc"/> isn't called.</summary>
        /// <param name="bindFunc">Returns the next result. Its argument is the success's <see cref="Unit"/>.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── Bind(_ =&gt; Ok)                ──▶ Ok
        /// Ok                ── Bind(_ =&gt; Fail ["declined"]) ──▶ Fail ["declined"]
        /// Fail ["sold out"] ── Bind(_ =&gt; Ok)                ──▶ Fail ["sold out"]    (bindFunc not called)
        /// </code>
        /// </remarks>
        public VoidResult Bind(Func<Unit, VoidResult> bindFunc)
            => Match(bindFunc.ThrowIfDefault(nameof(bindFunc)), Result.Fail);

        /// <summary>On success, returns what <paramref name="bindFunc"/> returns. A failure keeps the errors and <paramref name="bindFunc"/> isn't called.</summary>
        /// <param name="bindFunc">Returns the next result. Its argument is the success's <see cref="Unit"/>.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── BindAsync(async _ =&gt; Ok)                ──▶ Ok
        /// Ok                ── BindAsync(async _ =&gt; Fail ["declined"]) ──▶ Fail ["declined"]
        /// Fail ["sold out"] ── BindAsync(async _ =&gt; Ok)                ──▶ Fail ["sold out"]    (bindFunc not called)
        /// </code>
        /// </remarks>
        public Task<VoidResult> BindAsync(Func<Unit, Task<VoidResult>> bindFunc)
            => Match(
                x => bindFunc.ThrowIfDefault(nameof(bindFunc))(Unit.Value),
                error => Task.FromResult(error.Fail()));

        /// <summary>On success, returns what <paramref name="bindFunc"/> returns. A failure keeps the errors and <paramref name="bindFunc"/> isn't called.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="bindFunc">Returns the next result. Its argument is the success's <see cref="Unit"/>.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── BindValue(_ =&gt; Ok 3)              ──▶ Ok 3
        /// Ok                ── BindValue(_ =&gt; Fail ["declined"]) ──▶ Fail ["declined"]
        /// Fail ["sold out"] ── BindValue(_ =&gt; Ok 3)              ──▶ Fail ["sold out"]    (bindFunc not called)
        /// </code>
        /// </remarks>
        public Result<T> BindValue<T>(Func<Unit, Result<T>> bindFunc)
            => Match(bindFunc.ThrowIfDefault(nameof(bindFunc)), Result.Fail<T>);

        /// <summary>On success, returns what <paramref name="bindFunc"/> returns. A failure keeps the errors and <paramref name="bindFunc"/> isn't called.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="bindFunc">Returns the next result. Its argument is the success's <see cref="Unit"/>.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── BindValueAsync(async _ =&gt; Ok 3)              ──▶ Ok 3
        /// Ok                ── BindValueAsync(async _ =&gt; Fail ["declined"]) ──▶ Fail ["declined"]
        /// Fail ["sold out"] ── BindValueAsync(async _ =&gt; Ok 3)              ──▶ Fail ["sold out"]    (bindFunc not called)
        /// </code>
        /// </remarks>
        public Task<Result<T>> BindValueAsync<T>(Func<Unit, Task<Result<T>>> bindFunc)
            => Match(
                bindFunc.ThrowIfDefault(nameof(bindFunc)),
                error => Task.FromResult(error.Fail<T>()));

        /// <summary>Calls <paramref name="action"/> on success, and returns the result unchanged. Nothing is called on a failure.</summary>
        /// <param name="action">Called on success.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── Tee(log) ──▶ Ok                   (log(Unit.Value) runs)
        /// Fail ["sold out"] ── Tee(log) ──▶ Fail ["sold out"]    (log not called)
        /// </code>
        /// </remarks>
        public VoidResult Tee(Action<Unit> action)
            => Map(_ =>
            {
                action.ThrowIfDefault(nameof(action))(_);
                return _;
            });

        /// <summary>Calls <paramref name="asyncFunc"/> on success, awaits it, and returns the result unchanged. Nothing is called on a failure.</summary>
        /// <param name="asyncFunc">Called on success.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── TeeAsync(log) ──▶ Ok                   (await log(Unit.Value))
        /// Fail ["sold out"] ── TeeAsync(log) ──▶ Fail ["sold out"]    (log not called)
        /// </code>
        /// </remarks>
        public async Task<VoidResult> TeeAsync(Func<Unit, Task> asyncFunc)
            => await MapAsync(async _ =>
            {
                await asyncFunc.ThrowIfDefault(nameof(asyncFunc))(_).ConfigureAwait(false);
                return Unit.Value;
            }).ConfigureAwait(false);

        /// <summary>Calls <paramref name="action"/> with the errors on failure, and returns the result unchanged. Nothing is called on a success.</summary>
        /// <param name="action">Called with the errors.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── TeeError(log) ──▶ Ok                   (log not called)
        /// Fail ["sold out"] ── TeeError(log) ──▶ Fail ["sold out"]    (log(["sold out"]) runs)
        /// </code>
        /// </remarks>
        public VoidResult TeeError(Action<IEnumerable<string>> action)
            => MapError(error =>
            {
                action.ThrowIfDefault(nameof(action))(error);
                return error;
            });

        /// <summary>Calls <paramref name="asyncFunc"/> with the errors on failure, awaits it, and returns the result unchanged. Nothing is called on a success.</summary>
        /// <param name="asyncFunc">Called with the errors.</param>
        /// <remarks>
        /// <code>
        /// Ok                ── TeeErrorAsync(log) ──▶ Ok                   (log not called)
        /// Fail ["sold out"] ── TeeErrorAsync(log) ──▶ Fail ["sold out"]    (await log(["sold out"]))
        /// </code>
        /// </remarks>
        public async Task<VoidResult> TeeErrorAsync(Func<IEnumerable<string>, Task> asyncFunc)
            => await MapErrorAsync(async error =>
            {
                await asyncFunc.ThrowIfDefault(nameof(asyncFunc))(error).ConfigureAwait(false);
                return error;
            }).ConfigureAwait(false);
    }
}
