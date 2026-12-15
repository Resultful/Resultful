using System;
using System.Collections.Generic;
using System.Linq;
using OneOf.Types;
using Resultful.Utils;

namespace Resultful
{
    public static partial class Result
    {
        //Builder for VoidResult<TError>
        /// <summary>Returns a failure holding <paramref name="value"/>.</summary>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The error.</param>
        /// <remarks>
        /// <code>
        /// "sold out" ── Fail() ──▶ Fail "sold out"
        /// </code>
        /// </remarks>
        public static VoidResult<TError> Fail<TError>(this TError value)
            => new VoidResult<TError>(value);

        /// <summary>Returns a failure holding <paramref name="errors"/>.</summary>
        /// <typeparam name="TError">The type of each error.</typeparam>
        /// <param name="errors">The errors. Throws <see cref="System.ArgumentNullException"/> if <c>null</c>.</param>
        /// <remarks>
        /// <code>
        /// Fail("sold out", "declined") ──▶ Fail ["sold out", "declined"]
        /// Fail(null!)                  ──▶ throws ArgumentNullException
        /// </code>
        /// </remarks>
        public static VoidResult<IEnumerable<TError>> Fail<TError>(params TError[] errors)
            => new VoidResult<IEnumerable<TError>>(errors.ThrowIfDefault(nameof(errors)));

        /// <summary>Returns a success with no value.</summary>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <remarks>
        /// <code>
        /// Ok() ──▶ Ok
        /// </code>
        /// </remarks>
        public static VoidResult<TError> Ok<TError>()
            => new VoidResult<TError>(Unit.Value);

        //Builder for VoidResult
        /// <summary>Returns a failure holding <paramref name="value"/>.</summary>
        /// <param name="value">The errors. Throws <see cref="System.ArgumentNullException"/> if <c>null</c>.</param>
        /// <remarks>
        /// <code>
        /// ["sold out", "declined"] ── Fail() ──▶ Fail ["sold out", "declined"]
        /// null                     ── Fail() ──▶ throws ArgumentNullException
        /// </code>
        /// </remarks>
        public static VoidResult Fail(this IEnumerable<string> value)
            => new VoidResult(value.ThrowIfDefault(nameof(value)));

        /// <summary>Returns a failure holding <paramref name="errors"/>.</summary>
        /// <param name="errors">The errors. Throws <see cref="System.ArgumentNullException"/> if <c>null</c>.</param>
        /// <remarks>
        /// <code>
        /// Fail("sold out", "declined") ──▶ Fail ["sold out", "declined"]
        /// Fail(null!)                  ──▶ throws ArgumentNullException
        /// </code>
        /// </remarks>
        public static VoidResult Fail(params string[] errors)
            => new VoidResult(errors.ThrowIfDefault(nameof(errors)));

        /// <summary>Returns a success with no value.</summary>
        /// <remarks>
        /// <code>
        /// Ok() ──▶ Ok
        /// </code>
        /// </remarks>
        public static VoidResult Ok()
            => new VoidResult(Unit.Value);

        //Plus on VoidResult<TError>
        /// <summary>Returns a success if both succeed. If both fail, returns a failure with the errors merged with <paramref name="mergeFunc"/>; if one fails, returns its error.</summary>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="left">The first result.</param>
        /// <param name="right">The second result.</param>
        /// <param name="mergeFunc">Merges two errors into one.</param>
        /// <remarks>
        /// <code>
        /// (Ok, Ok)                           ── Plus(merge) ──▶ Ok
        /// (Ok, Fail "declined")              ── Plus(merge) ──▶ Fail "declined"
        /// (Fail "sold out", Ok)              ── Plus(merge) ──▶ Fail "sold out"
        /// (Fail "sold out", Fail "declined") ── Plus(merge) ──▶ Fail merge("sold out", "declined")
        /// </code>
        /// </remarks>
        public static VoidResult<TError> Plus<TError>(this VoidResult<TError> left, VoidResult<TError> right, Func<TError, TError, TError> mergeFunc)
            => left.Match(
                leftValue => right.Match(
                    rightValue => Ok<TError>(), Fail
                ),
                error => right.Match(
                    rightValue => Fail(error),
                    otherError => Fail(mergeFunc.ThrowIfDefault(nameof(mergeFunc))(error, otherError))
                )
            );

        /// <summary>Returns a success if both succeed. If both fail, returns a failure with the errors merged with <typeparamref name="TError"/>'s <c>Plus</c>; if one fails, returns its error.</summary>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="left">The first result.</param>
        /// <param name="right">The second result.</param>
        /// <remarks>
        /// <code>
        /// (Ok, Ok)           ── Plus() ──▶ Ok
        /// (Ok, Fail e2)      ── Plus() ──▶ Fail e2
        /// (Fail e1, Ok)      ── Plus() ──▶ Fail e1
        /// (Fail e1, Fail e2) ── Plus() ──▶ Fail e1.Plus(e2)
        /// </code>
        /// </remarks>
        public static VoidResult<TError> Plus<TError>(this VoidResult<TError> left, VoidResult<TError> right) where TError : IPlus<TError, TError>
            => left.Plus(right, (leftError, rightError) => leftError.Plus(rightError));

        //Plus on VoidResult
        /// <summary>Returns a success if both succeed. If both fail, returns a failure with every error of both, left first; if one fails, returns its errors.</summary>
        /// <param name="left">The first result.</param>
        /// <param name="right">The second result.</param>
        /// <remarks>
        /// <code>
        /// (Ok, Ok)                               ── Plus() ──▶ Ok
        /// (Ok, Fail ["declined"])                ── Plus() ──▶ Fail ["declined"]
        /// (Fail ["sold out"], Ok)                ── Plus() ──▶ Fail ["sold out"]
        /// (Fail ["sold out"], Fail ["declined"]) ── Plus() ──▶ Fail ["sold out", "declined"]
        /// </code>
        /// </remarks>
        public static VoidResult Plus(this VoidResult left, VoidResult right)
            => left.Match(
                leftValue => right.Match(_ => Ok(), Fail),
                error => right.Match(rightValue => Fail(error), otherError => Fail(error.Concat(otherError)))
            );

        //Fold on VoidResult<TError>
        /// <summary>Returns a success if every result succeeds, otherwise a failure with the errors of every failed result, merged with <paramref name="mergeFunc"/>.</summary>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="values">The results.</param>
        /// <param name="mergeFunc">Merges two errors into one.</param>
        /// <remarks>
        /// <code>
        /// [Ok, Ok, Ok]                               ── Reduce(merge) ──▶ Ok
        /// [Ok, Fail "sold out", Ok, Fail "declined"] ── Reduce(merge) ──▶ Fail merge("sold out", "declined")    every failure kept
        /// []                                         ── Reduce(merge) ──▶ Ok
        /// (no ArgumentException when empty, unlike Result Reduce)
        /// </code>
        /// </remarks>
        public static VoidResult<TError> Reduce<TError>(this IEnumerable<VoidResult<TError>> values, Func<TError, TError, TError> mergeFunc)
            => values.Fold(Ok<TError>(), (acc, item) => acc.Plus(item, mergeFunc));

        /// <summary>Returns a success if every result succeeds, otherwise a failure with the errors of every failed result, merged with <typeparamref name="TError"/>'s <c>Plus</c>.</summary>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="values">The results.</param>
        /// <remarks>
        /// <code>
        /// [Ok, Ok, Ok]               ── Reduce() ──▶ Ok
        /// [Ok, Fail e1, Ok, Fail e2] ── Reduce() ──▶ Fail e1.Plus(e2)    every failure kept
        /// []                         ── Reduce() ──▶ Ok
        /// </code>
        /// </remarks>
        public static VoidResult<TError> Reduce<TError>(this IEnumerable<VoidResult<TError>> values) where TError : IPlus<TError, TError>
            => values.Fold(Ok<TError>(), (acc, item) => acc.Plus(item));

        /// <summary>Returns a success if every result succeeds, otherwise a failure with the errors of every failed result, merged with <typeparamref name="TError"/>'s <c>Plus</c>.</summary>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="values">The results.</param>
        /// <remarks>
        /// <code>
        /// Reduce(Ok, Ok, Ok)               ──▶ Ok
        /// Reduce(Ok, Fail e1, Ok, Fail e2) ──▶ Fail e1.Plus(e2)    every failure kept
        /// Reduce()                         ──▶ Ok
        /// </code>
        /// </remarks>
        public static VoidResult<TError> Reduce<TError>(params VoidResult<TError>[] values) where TError : IPlus<TError, TError>
            => values.Fold(Ok<TError>(), (acc, item) => acc.Plus(item));

        //FoldUntil on VoidResult<TError>
        /// <summary>Returns a success if every result succeeds, otherwise stops after the first failure, which is returned. At most one more result is read.</summary>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="values">The results.</param>
        /// <remarks>
        /// <code>
        /// [Ok, Ok, Ok]                               ── ReduceUntil() ──▶ Ok
        /// [Ok, Fail "sold out", Ok, Fail "declined"] ── ReduceUntil() ──▶ Fail "sold out"    stops at the first failure
        /// []                                         ── ReduceUntil() ──▶ Ok                 nothing to check
        /// </code>
        /// </remarks>
        public static VoidResult<TError> ReduceUntil<TError>(this IEnumerable<VoidResult<TError>> values)
            => values.ThrowIfDefault(nameof(values))
                .FoldUntil(Ok<TError>(), (acc, next) => acc.Match(_ => next.Some(), err => new None()));

        /// <summary>Returns a success if every result succeeds, otherwise stops after the first failure, which is returned. At most one more result is read.</summary>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="values">The results.</param>
        /// <remarks>
        /// <code>
        /// ReduceUntil(Ok, Ok, Ok)                               ──▶ Ok
        /// ReduceUntil(Ok, Fail "sold out", Ok, Fail "declined") ──▶ Fail "sold out"    stops at the first failure
        /// ReduceUntil()                                         ──▶ Ok                 nothing to check
        /// </code>
        /// </remarks>
        public static VoidResult<TError> ReduceUntil<TError>(params VoidResult<TError>[] values)
            => values.ReduceUntil();

        //Fold on VoidResult
        /// <summary>Returns a success if every result succeeds, otherwise a failure with the errors of every failed result, in order.</summary>
        /// <param name="values">The results.</param>
        /// <remarks>
        /// <code>
        /// [Ok, Ok, Ok]                                   ── Reduce() ──▶ Ok
        /// [Ok, Fail ["sold out"], Ok, Fail ["declined"]] ── Reduce() ──▶ Fail ["sold out", "declined"]    every failure kept
        /// []                                             ── Reduce() ──▶ Ok
        /// </code>
        /// </remarks>
        public static VoidResult Reduce(this IEnumerable<VoidResult> values)
            => values.ThrowIfDefault(nameof(values))
                .Fold(Ok(), (acc, item) => acc.Plus(item));

        //FoldUntil on VoidResult
        /// <summary>Returns a success if every result succeeds, otherwise stops after the first failure, which is returned. At most one more result is read.</summary>
        /// <param name="values">The results.</param>
        /// <remarks>
        /// <code>
        /// [Ok, Ok, Ok]                                   ── ReduceUntil() ──▶ Ok
        /// [Ok, Fail ["sold out"], Ok, Fail ["declined"]] ── ReduceUntil() ──▶ Fail ["sold out"]    stops at the first failure
        /// []                                             ── ReduceUntil() ──▶ Ok                   nothing to check
        /// </code>
        /// </remarks>
        public static VoidResult ReduceUntil(this IEnumerable<VoidResult> values)
            => values.ThrowIfDefault(nameof(values))
                .FoldUntil(Ok(), (acc, next) => acc.Match(_ => next.Some(), err => new None()));

        //Flatten on VoidResult<TError>
        /// <summary>Returns a success if the outer result is a success, or the outer error, itself a result, if it is a failure.</summary>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The result.</param>
        /// <remarks>
        /// <code>
        /// Ok                     ── Flatten() ──▶ Ok
        /// Fail (Ok)              ── Flatten() ──▶ Ok    (the outer error is itself a result)
        /// Fail (Fail "sold out") ── Flatten() ──▶ Fail "sold out"
        /// </code>
        /// </remarks>
        public static VoidResult<TError> Flatten<TError>(this VoidResult<VoidResult<TError>> value)
            => value.Match(_ => Ok<TError>(), Id);
    }
}
