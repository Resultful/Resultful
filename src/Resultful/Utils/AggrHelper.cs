using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace Resultful.Utils
{
    internal static class AggrHelper
    {
        //Normal for Option<T>
        internal static Option<TResult> Func<TResult, T>(
            Option<TResult> acc,
            Option<T> value,
            Func<TResult, T, TResult> aggrFunc) =>
            acc.Plus(value)
                .Map(x =>
                {
                    var (finalAcc, finalVal) = x;
                    return aggrFunc.ThrowIfDefault(nameof(aggrFunc))(finalAcc, finalVal);
                });

        internal static Option<Option<TResult>> FuncUntil<TResult, T>(
            Option<TResult> acc,
            Option<T> value,
            Func<TResult, T, Option<TResult>> aggrFunc) =>
            acc.Match(
                x => value.Match(
                    y => aggrFunc.ThrowIfDefault(nameof(aggrFunc))(x, y).Some(),
                    _ => Option<TResult>.None.Some()),
                _ => Option<Option<TResult>>.None);

        // One FoldUntil step over options: a None item makes the result None; aggrFunc returning None stops and keeps acc.
        internal static Option<Option<TResult>> FoldUntilStep<TResult, T>(
            Option<TResult> acc,
            Option<T> value,
            Func<TResult, T, Option<TResult>> aggrFunc) =>
            acc.Match(
                x => value.Match(
                    y => aggrFunc.ThrowIfDefault(nameof(aggrFunc))(x, y).Map(next => next.Some()),
                    _ => Option<TResult>.None.Some()),
                _ => Option<Option<TResult>>.None);

        //Async for Option<T>

        internal static Task<Option<TResult>> FuncAsync<TResult, T>(
            Option<TResult> acc,
            Option<T> value,
            Func<TResult, T, Task<TResult>> aggrFunc) =>
            acc.Plus(value)
                .MapAsync(async x =>
                {
                    var (finalAcc, finalVal) = x;
                    return await aggrFunc.ThrowIfDefault(nameof(aggrFunc))(finalAcc, finalVal).ConfigureAwait(false);
                });

        internal static Task<Option<Option<TResult>>> FuncUntilAsync<TResult, T>(
            Option<TResult> acc,
            Option<T> value,
            Func<TResult, T, Task<Option<TResult>>> aggrFunc) =>
            acc.Match(
                x => value.Match(
                    async y => (await aggrFunc.ThrowIfDefault(nameof(aggrFunc))(x, y).ConfigureAwait(false)).Some(),
                    _ => Task.FromResult(Option<TResult>.None.Some())),
                _ => Task.FromResult(Option<Option<TResult>>.None));

        internal static Task<Option<Option<TResult>>> FoldUntilStepAsync<TResult, T>(
            Option<TResult> acc,
            Option<T> value,
            Func<TResult, T, Task<Option<TResult>>> aggrFunc) =>
            acc.Match(
                x => value.Match(
                    async y => (await aggrFunc.ThrowIfDefault(nameof(aggrFunc))(x, y).ConfigureAwait(false)).Map(next => next.Some()),
                    _ => Task.FromResult(Option<TResult>.None.Some())),
                _ => Task.FromResult(Option<Option<TResult>>.None));

        //Normal for Result<T>
        internal static Result<TResult> Func<TResult, T>(
            Result<TResult> acc,
            Result<T> value,
            Func<TResult, T, TResult> aggrFunc) =>
            acc.Plus(value)
                .Map(x =>
                {
                    var (finalAcc, finalVal) = x;
                    return aggrFunc.ThrowIfDefault(nameof(aggrFunc))(finalAcc, finalVal);
                });

        internal static Option<Result<TResult>> FuncUntil<TResult, T>(
            Result<TResult> acc,
            Result<T> value,
            Func<TResult, T, TResult> aggrFunc)
            => acc.Match(v =>
            {
                var result = value.Map(y => aggrFunc.ThrowIfDefault(nameof(aggrFunc))(v, y));
                return result.Some();
            }, _ => Option<Result<TResult>>.None);



        //Async for Result<T>
        internal static Task<Result<TResult>> FuncAsync<TResult, T>(
            Result<TResult> acc,
            Result<T> value,
            Func<TResult, T, Task<TResult>> aggrFunc) =>
            acc.Plus(value)
                .MapAsync(async x =>
                {
                    var (finalAcc, finalVal) = x;
                    return await aggrFunc.ThrowIfDefault(nameof(aggrFunc))(finalAcc, finalVal)
                        .ConfigureAwait(false);
                });

        internal static Task<Option<Result<TResult>>> FuncUntilAsync<TResult, T>(
            Result<TResult> acc,
            Result<T> value,
            Func<TResult, T, Task<TResult>> aggrFunc)
            => acc.MatchAsync(async v =>
            {
                var result = await value.MapAsync(
                        async y => await aggrFunc.ThrowIfDefault(nameof(aggrFunc))(v, y)
                            .ConfigureAwait(false))
                    .ConfigureAwait(false);
                return result.Some();
            }, _ => Task.FromResult(Option<Result<TResult>>.None));

        //Normal for Result<T, TError>
        internal static Result<TResult, TError> Func<TResult, T, TError>(
            Result<TResult, TError> acc,
            Result<T, TError> value,
            Func<TResult, T, TResult> aggrFunc, Func<TError, TError, TError> mergeError) =>
            acc.Plus(value, mergeError)
                .Map(x =>
                {
                    var (finalAcc, finalVal) = x;
                    return aggrFunc.ThrowIfDefault(nameof(aggrFunc))(finalAcc, finalVal);
                });

        internal static Option<Result<TResult, TError>> FuncUntil<TResult, T, TError>(
            Result<TResult, TError> acc,
            Result<T, TError> value,
            Func<TResult, T, TResult> aggrFunc)
            => acc.Match(v =>
            {
                var result = value.Map(y => aggrFunc.ThrowIfDefault(nameof(aggrFunc))(v, y));
                return result.Some();
            }, _ => Option<Result<TResult, TError>>.None);

        //Async for Result<T, TError>
        internal static Task<Result<TResult, TError>> FuncAsync<TResult, T, TError>(
            Result<TResult, TError> acc,
            Result<T, TError> value,
            Func<TResult, T, Task<TResult>> aggrFunc,
            Func<TError, TError, TError> mergeError) =>
            acc.Plus(value, mergeError)
                .MapAsync(async x =>
                {
                    var (finalAcc, finalVal) = x;
                    return await aggrFunc.ThrowIfDefault(nameof(aggrFunc))(finalAcc, finalVal)
                        .ConfigureAwait(false);
                });

        internal static Task<Option<Result<TResult, TError>>> FuncUntilAsync<TResult, T, TError>(
            Result<TResult, TError> acc,
            Result<T, TError> value,
            Func<TResult, T, Task<TResult>> aggrFunc)
            => acc.MatchAsync(async v =>
            {
                var result = await value.MapAsync(
                        async y => await aggrFunc.ThrowIfDefault(nameof(aggrFunc))(v, y)
                            .ConfigureAwait(false))
                    .ConfigureAwait(false);
                return result.Some();
            }, _ => Task.FromResult(Option<Result<TResult, TError>>.None));
    }
}
