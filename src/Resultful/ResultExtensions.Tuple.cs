using System;
using Resultful.Utils;

namespace Resultful
{
    public static partial class Result
    {
        /// <summary>Returns a success holding all 3 values as a tuple if every result succeeds. Otherwise returns a failure with the errors of every failed result, merged with <paramref name="mergeFunc"/>.</summary>
        /// <typeparam name="T0">The type of the value of result 0.</typeparam>
        /// <typeparam name="T1">The type of the value of result 1.</typeparam>
        /// <typeparam name="T2">The type of the value of result 2.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="result0">Result 0.</param>
        /// <param name="result1">Result 1.</param>
        /// <param name="result2">Result 2.</param>
        /// <param name="mergeFunc">Merges two errors into one.</param>
        /// <remarks>
        /// <code>
        /// (Ok 1, Ok 2, Ok 3)                       ── Plus(merge) ──▶ Ok (1, 2, 3)
        /// (Ok 1, Fail "sold out", Ok 3)            ── Plus(merge) ──▶ Fail "sold out"
        /// (Ok 1, Fail "sold out", Fail "declined") ── Plus(merge) ──▶ Fail merge("sold out", "declined")    every failure kept
        /// </code>
        /// </remarks>
        public static Result<(T0, T1, T2), TError>
            Plus<T0, T1, T2, TError>
                (this Result<T0, TError> result0, Result<T1, TError> result1, Result<T2, TError> result2, Func<TError, TError, TError> mergeFunc)
                    => Result.Plus(result0, Result.Plus(result1, result2, mergeFunc.ThrowIfDefault(nameof(mergeFunc))), mergeFunc.ThrowIfDefault(nameof(mergeFunc))).Map(TupleHelper.Unfold);

        /// <summary>Returns a success holding all 3 values as a tuple if every result succeeds. Otherwise returns a failure with the errors of every failed result, merged with <typeparamref name="TError"/>'s <c>Plus</c>.</summary>
        /// <typeparam name="T0">The type of the value of result 0.</typeparam>
        /// <typeparam name="T1">The type of the value of result 1.</typeparam>
        /// <typeparam name="T2">The type of the value of result 2.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="result0">Result 0.</param>
        /// <param name="result1">Result 1.</param>
        /// <param name="result2">Result 2.</param>
        /// <remarks>
        /// <code>
        /// (Ok 1, Ok 2, Ok 3)       ── Plus() ──▶ Ok (1, 2, 3)
        /// (Ok 1, Fail e1, Ok 3)    ── Plus() ──▶ Fail e1
        /// (Ok 1, Fail e1, Fail e2) ── Plus() ──▶ Fail e1.Plus(e2)    every failure kept
        /// </code>
        /// </remarks>
        public static Result<(T0, T1, T2), TError>
            Plus<T0, T1, T2, TError>
                (this Result<T0, TError> result0, Result<T1, TError> result1, Result<T2, TError> result2) where TError : IPlus<TError, TError>
                    => Result.Plus(result0, Result.Plus(result1, result2)).Map(TupleHelper.Unfold);

        /// <summary>Returns a success holding all 3 values as a tuple if every result succeeds. Otherwise returns a failure with the errors of every failed result, in order.</summary>
        /// <typeparam name="T0">The type of the value of result 0.</typeparam>
        /// <typeparam name="T1">The type of the value of result 1.</typeparam>
        /// <typeparam name="T2">The type of the value of result 2.</typeparam>
        /// <param name="result0">Result 0.</param>
        /// <param name="result1">Result 1.</param>
        /// <param name="result2">Result 2.</param>
        /// <remarks>
        /// <code>
        /// (Ok 1, Ok 2, Ok 3)                           ── Plus() ──▶ Ok (1, 2, 3)
        /// (Ok 1, Fail ["sold out"], Ok 3)              ── Plus() ──▶ Fail ["sold out"]
        /// (Ok 1, Fail ["sold out"], Fail ["declined"]) ── Plus() ──▶ Fail ["sold out", "declined"]    every failure kept, in order
        /// </code>
        /// </remarks>
        public static Result<(T0, T1, T2)>
            Plus<T0, T1, T2>
                (this Result<T0> result0, Result<T1> result1, Result<T2> result2)
                    => Result.Plus(result0, Result.Plus(result1, result2)).Map(TupleHelper.Unfold);

        /// <summary>Returns a success holding all 4 values as a tuple if every result succeeds. Otherwise returns a failure with the errors of every failed result, merged with <paramref name="mergeFunc"/>.</summary>
        /// <typeparam name="T0">The type of the value of result 0.</typeparam>
        /// <typeparam name="T1">The type of the value of result 1.</typeparam>
        /// <typeparam name="T2">The type of the value of result 2.</typeparam>
        /// <typeparam name="T3">The type of the value of result 3.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="result0">Result 0.</param>
        /// <param name="result1">Result 1.</param>
        /// <param name="result2">Result 2.</param>
        /// <param name="result3">Result 3.</param>
        /// <param name="mergeFunc">Merges two errors into one.</param>
        /// <remarks>
        /// <code>
        /// (Ok 1, Ok 2, Ok 3, Ok 4)                       ── Plus(merge) ──▶ Ok (1, 2, 3, 4)
        /// (Ok 1, Fail "sold out", Ok 3, Ok 4)            ── Plus(merge) ──▶ Fail "sold out"
        /// (Ok 1, Fail "sold out", Ok 3, Fail "declined") ── Plus(merge) ──▶ Fail merge("sold out", "declined")    every failure kept
        /// </code>
        /// </remarks>
        public static Result<(T0, T1, T2, T3), TError>
            Plus<T0, T1, T2, T3, TError>
                (this Result<T0, TError> result0, Result<T1, TError> result1, Result<T2, TError> result2, Result<T3, TError> result3, Func<TError, TError, TError> mergeFunc)
                    => Result.Plus(Result.Plus(result0, result1, mergeFunc.ThrowIfDefault(nameof(mergeFunc))), Result.Plus(result2, result3, mergeFunc.ThrowIfDefault(nameof(mergeFunc))), mergeFunc.ThrowIfDefault(nameof(mergeFunc))).Map(TupleHelper.Unfold);

        /// <summary>Returns a success holding all 4 values as a tuple if every result succeeds. Otherwise returns a failure with the errors of every failed result, merged with <typeparamref name="TError"/>'s <c>Plus</c>.</summary>
        /// <typeparam name="T0">The type of the value of result 0.</typeparam>
        /// <typeparam name="T1">The type of the value of result 1.</typeparam>
        /// <typeparam name="T2">The type of the value of result 2.</typeparam>
        /// <typeparam name="T3">The type of the value of result 3.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="result0">Result 0.</param>
        /// <param name="result1">Result 1.</param>
        /// <param name="result2">Result 2.</param>
        /// <param name="result3">Result 3.</param>
        /// <remarks>
        /// <code>
        /// (Ok 1, Ok 2, Ok 3, Ok 4)       ── Plus() ──▶ Ok (1, 2, 3, 4)
        /// (Ok 1, Fail e1, Ok 3, Ok 4)    ── Plus() ──▶ Fail e1
        /// (Ok 1, Fail e1, Ok 3, Fail e2) ── Plus() ──▶ Fail e1.Plus(e2)    every failure kept
        /// </code>
        /// </remarks>
        public static Result<(T0, T1, T2, T3), TError>
            Plus<T0, T1, T2, T3, TError>
                (this Result<T0, TError> result0, Result<T1, TError> result1, Result<T2, TError> result2, Result<T3, TError> result3) where TError : IPlus<TError, TError>
                    => Result.Plus(Result.Plus(result0, result1), Result.Plus(result2, result3)).Map(TupleHelper.Unfold);

        /// <summary>Returns a success holding all 4 values as a tuple if every result succeeds. Otherwise returns a failure with the errors of every failed result, in order.</summary>
        /// <typeparam name="T0">The type of the value of result 0.</typeparam>
        /// <typeparam name="T1">The type of the value of result 1.</typeparam>
        /// <typeparam name="T2">The type of the value of result 2.</typeparam>
        /// <typeparam name="T3">The type of the value of result 3.</typeparam>
        /// <param name="result0">Result 0.</param>
        /// <param name="result1">Result 1.</param>
        /// <param name="result2">Result 2.</param>
        /// <param name="result3">Result 3.</param>
        /// <remarks>
        /// <code>
        /// (Ok 1, Ok 2, Ok 3, Ok 4)                           ── Plus() ──▶ Ok (1, 2, 3, 4)
        /// (Ok 1, Fail ["sold out"], Ok 3, Ok 4)              ── Plus() ──▶ Fail ["sold out"]
        /// (Ok 1, Fail ["sold out"], Ok 3, Fail ["declined"]) ── Plus() ──▶ Fail ["sold out", "declined"]    every failure kept, in order
        /// </code>
        /// </remarks>
        public static Result<(T0, T1, T2, T3)>
            Plus<T0, T1, T2, T3>
                (this Result<T0> result0, Result<T1> result1, Result<T2> result2, Result<T3> result3)
                    => Result.Plus(Result.Plus(result0, result1), Result.Plus(result2, result3)).Map(TupleHelper.Unfold);

        /// <summary>Returns a success holding all 5 values as a tuple if every result succeeds. Otherwise returns a failure with the errors of every failed result, merged with <paramref name="mergeFunc"/>.</summary>
        /// <typeparam name="T0">The type of the value of result 0.</typeparam>
        /// <typeparam name="T1">The type of the value of result 1.</typeparam>
        /// <typeparam name="T2">The type of the value of result 2.</typeparam>
        /// <typeparam name="T3">The type of the value of result 3.</typeparam>
        /// <typeparam name="T4">The type of the value of result 4.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="result0">Result 0.</param>
        /// <param name="result1">Result 1.</param>
        /// <param name="result2">Result 2.</param>
        /// <param name="result3">Result 3.</param>
        /// <param name="result4">Result 4.</param>
        /// <param name="mergeFunc">Merges two errors into one.</param>
        /// <remarks>
        /// <code>
        /// (Ok 1, Ok 2, Ok 3, Ok 4, Ok 5)                       ── Plus(merge) ──▶ Ok (1, 2, 3, 4, 5)
        /// (Ok 1, Fail "sold out", Ok 3, Ok 4, Ok 5)            ── Plus(merge) ──▶ Fail "sold out"
        /// (Ok 1, Fail "sold out", Ok 3, Ok 4, Fail "declined") ── Plus(merge) ──▶ Fail merge("sold out", "declined")    every failure kept
        /// </code>
        /// </remarks>
        public static Result<(T0, T1, T2, T3, T4), TError>
            Plus<T0, T1, T2, T3, T4, TError>
                (this Result<T0, TError> result0, Result<T1, TError> result1, Result<T2, TError> result2, Result<T3, TError> result3, Result<T4, TError> result4, Func<TError, TError, TError> mergeFunc)
                    => Result.Plus(Result.Plus(result0, result1, mergeFunc.ThrowIfDefault(nameof(mergeFunc))), Result.Plus(result2, result3, result4, mergeFunc.ThrowIfDefault(nameof(mergeFunc))), mergeFunc.ThrowIfDefault(nameof(mergeFunc))).Map(TupleHelper.Unfold);

        /// <summary>Returns a success holding all 5 values as a tuple if every result succeeds. Otherwise returns a failure with the errors of every failed result, merged with <typeparamref name="TError"/>'s <c>Plus</c>.</summary>
        /// <typeparam name="T0">The type of the value of result 0.</typeparam>
        /// <typeparam name="T1">The type of the value of result 1.</typeparam>
        /// <typeparam name="T2">The type of the value of result 2.</typeparam>
        /// <typeparam name="T3">The type of the value of result 3.</typeparam>
        /// <typeparam name="T4">The type of the value of result 4.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="result0">Result 0.</param>
        /// <param name="result1">Result 1.</param>
        /// <param name="result2">Result 2.</param>
        /// <param name="result3">Result 3.</param>
        /// <param name="result4">Result 4.</param>
        /// <remarks>
        /// <code>
        /// (Ok 1, Ok 2, Ok 3, Ok 4, Ok 5)       ── Plus() ──▶ Ok (1, 2, 3, 4, 5)
        /// (Ok 1, Fail e1, Ok 3, Ok 4, Ok 5)    ── Plus() ──▶ Fail e1
        /// (Ok 1, Fail e1, Ok 3, Ok 4, Fail e2) ── Plus() ──▶ Fail e1.Plus(e2)    every failure kept
        /// </code>
        /// </remarks>
        public static Result<(T0, T1, T2, T3, T4), TError>
            Plus<T0, T1, T2, T3, T4, TError>
                (this Result<T0, TError> result0, Result<T1, TError> result1, Result<T2, TError> result2, Result<T3, TError> result3, Result<T4, TError> result4) where TError : IPlus<TError, TError>
                    => Result.Plus(Result.Plus(result0, result1), Result.Plus(result2, result3, result4)).Map(TupleHelper.Unfold);

        /// <summary>Returns a success holding all 5 values as a tuple if every result succeeds. Otherwise returns a failure with the errors of every failed result, in order.</summary>
        /// <typeparam name="T0">The type of the value of result 0.</typeparam>
        /// <typeparam name="T1">The type of the value of result 1.</typeparam>
        /// <typeparam name="T2">The type of the value of result 2.</typeparam>
        /// <typeparam name="T3">The type of the value of result 3.</typeparam>
        /// <typeparam name="T4">The type of the value of result 4.</typeparam>
        /// <param name="result0">Result 0.</param>
        /// <param name="result1">Result 1.</param>
        /// <param name="result2">Result 2.</param>
        /// <param name="result3">Result 3.</param>
        /// <param name="result4">Result 4.</param>
        /// <remarks>
        /// <code>
        /// (Ok 1, Ok 2, Ok 3, Ok 4, Ok 5)                           ── Plus() ──▶ Ok (1, 2, 3, 4, 5)
        /// (Ok 1, Fail ["sold out"], Ok 3, Ok 4, Ok 5)              ── Plus() ──▶ Fail ["sold out"]
        /// (Ok 1, Fail ["sold out"], Ok 3, Ok 4, Fail ["declined"]) ── Plus() ──▶ Fail ["sold out", "declined"]    every failure kept, in order
        /// </code>
        /// </remarks>
        public static Result<(T0, T1, T2, T3, T4)>
            Plus<T0, T1, T2, T3, T4>
                (this Result<T0> result0, Result<T1> result1, Result<T2> result2, Result<T3> result3, Result<T4> result4)
                    => Result.Plus(Result.Plus(result0, result1), Result.Plus(result2, result3, result4)).Map(TupleHelper.Unfold);

        /// <summary>Returns a success holding all 6 values as a tuple if every result succeeds. Otherwise returns a failure with the errors of every failed result, merged with <paramref name="mergeFunc"/>.</summary>
        /// <typeparam name="T0">The type of the value of result 0.</typeparam>
        /// <typeparam name="T1">The type of the value of result 1.</typeparam>
        /// <typeparam name="T2">The type of the value of result 2.</typeparam>
        /// <typeparam name="T3">The type of the value of result 3.</typeparam>
        /// <typeparam name="T4">The type of the value of result 4.</typeparam>
        /// <typeparam name="T5">The type of the value of result 5.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="result0">Result 0.</param>
        /// <param name="result1">Result 1.</param>
        /// <param name="result2">Result 2.</param>
        /// <param name="result3">Result 3.</param>
        /// <param name="result4">Result 4.</param>
        /// <param name="result5">Result 5.</param>
        /// <param name="mergeFunc">Merges two errors into one.</param>
        /// <remarks>
        /// <code>
        /// (Ok 1, Ok 2, Ok 3, Ok 4, Ok 5, Ok 6)                       ── Plus(merge) ──▶ Ok (1, 2, 3, 4, 5, 6)
        /// (Ok 1, Fail "sold out", Ok 3, Ok 4, Ok 5, Ok 6)            ── Plus(merge) ──▶ Fail "sold out"
        /// (Ok 1, Fail "sold out", Ok 3, Ok 4, Ok 5, Fail "declined") ── Plus(merge) ──▶ Fail merge("sold out", "declined")    every failure kept
        /// </code>
        /// </remarks>
        public static Result<(T0, T1, T2, T3, T4, T5), TError>
            Plus<T0, T1, T2, T3, T4, T5, TError>
                (this Result<T0, TError> result0, Result<T1, TError> result1, Result<T2, TError> result2, Result<T3, TError> result3, Result<T4, TError> result4, Result<T5, TError> result5, Func<TError, TError, TError> mergeFunc)
                    => Result.Plus(Result.Plus(result0, result1, result2, mergeFunc.ThrowIfDefault(nameof(mergeFunc))), Result.Plus(result3, result4, result5, mergeFunc.ThrowIfDefault(nameof(mergeFunc))), mergeFunc.ThrowIfDefault(nameof(mergeFunc))).Map(TupleHelper.Unfold);

        /// <summary>Returns a success holding all 6 values as a tuple if every result succeeds. Otherwise returns a failure with the errors of every failed result, merged with <typeparamref name="TError"/>'s <c>Plus</c>.</summary>
        /// <typeparam name="T0">The type of the value of result 0.</typeparam>
        /// <typeparam name="T1">The type of the value of result 1.</typeparam>
        /// <typeparam name="T2">The type of the value of result 2.</typeparam>
        /// <typeparam name="T3">The type of the value of result 3.</typeparam>
        /// <typeparam name="T4">The type of the value of result 4.</typeparam>
        /// <typeparam name="T5">The type of the value of result 5.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="result0">Result 0.</param>
        /// <param name="result1">Result 1.</param>
        /// <param name="result2">Result 2.</param>
        /// <param name="result3">Result 3.</param>
        /// <param name="result4">Result 4.</param>
        /// <param name="result5">Result 5.</param>
        /// <remarks>
        /// <code>
        /// (Ok 1, Ok 2, Ok 3, Ok 4, Ok 5, Ok 6)       ── Plus() ──▶ Ok (1, 2, 3, 4, 5, 6)
        /// (Ok 1, Fail e1, Ok 3, Ok 4, Ok 5, Ok 6)    ── Plus() ──▶ Fail e1
        /// (Ok 1, Fail e1, Ok 3, Ok 4, Ok 5, Fail e2) ── Plus() ──▶ Fail e1.Plus(e2)    every failure kept
        /// </code>
        /// </remarks>
        public static Result<(T0, T1, T2, T3, T4, T5), TError>
            Plus<T0, T1, T2, T3, T4, T5, TError>
                (this Result<T0, TError> result0, Result<T1, TError> result1, Result<T2, TError> result2, Result<T3, TError> result3, Result<T4, TError> result4, Result<T5, TError> result5) where TError : IPlus<TError, TError>
                    => Result.Plus(Result.Plus(result0, result1, result2), Result.Plus(result3, result4, result5)).Map(TupleHelper.Unfold);

        /// <summary>Returns a success holding all 6 values as a tuple if every result succeeds. Otherwise returns a failure with the errors of every failed result, in order.</summary>
        /// <typeparam name="T0">The type of the value of result 0.</typeparam>
        /// <typeparam name="T1">The type of the value of result 1.</typeparam>
        /// <typeparam name="T2">The type of the value of result 2.</typeparam>
        /// <typeparam name="T3">The type of the value of result 3.</typeparam>
        /// <typeparam name="T4">The type of the value of result 4.</typeparam>
        /// <typeparam name="T5">The type of the value of result 5.</typeparam>
        /// <param name="result0">Result 0.</param>
        /// <param name="result1">Result 1.</param>
        /// <param name="result2">Result 2.</param>
        /// <param name="result3">Result 3.</param>
        /// <param name="result4">Result 4.</param>
        /// <param name="result5">Result 5.</param>
        /// <remarks>
        /// <code>
        /// (Ok 1, Ok 2, Ok 3, Ok 4, Ok 5, Ok 6)                           ── Plus() ──▶ Ok (1, 2, 3, 4, 5, 6)
        /// (Ok 1, Fail ["sold out"], Ok 3, Ok 4, Ok 5, Ok 6)              ── Plus() ──▶ Fail ["sold out"]
        /// (Ok 1, Fail ["sold out"], Ok 3, Ok 4, Ok 5, Fail ["declined"]) ── Plus() ──▶ Fail ["sold out", "declined"]    every failure kept, in order
        /// </code>
        /// </remarks>
        public static Result<(T0, T1, T2, T3, T4, T5)>
            Plus<T0, T1, T2, T3, T4, T5>
                (this Result<T0> result0, Result<T1> result1, Result<T2> result2, Result<T3> result3, Result<T4> result4, Result<T5> result5)
                    => Result.Plus(Result.Plus(result0, result1, result2), Result.Plus(result3, result4, result5)).Map(TupleHelper.Unfold);

        /// <summary>Returns a success holding all 7 values as a tuple if every result succeeds. Otherwise returns a failure with the errors of every failed result, merged with <paramref name="mergeFunc"/>.</summary>
        /// <typeparam name="T0">The type of the value of result 0.</typeparam>
        /// <typeparam name="T1">The type of the value of result 1.</typeparam>
        /// <typeparam name="T2">The type of the value of result 2.</typeparam>
        /// <typeparam name="T3">The type of the value of result 3.</typeparam>
        /// <typeparam name="T4">The type of the value of result 4.</typeparam>
        /// <typeparam name="T5">The type of the value of result 5.</typeparam>
        /// <typeparam name="T6">The type of the value of result 6.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="result0">Result 0.</param>
        /// <param name="result1">Result 1.</param>
        /// <param name="result2">Result 2.</param>
        /// <param name="result3">Result 3.</param>
        /// <param name="result4">Result 4.</param>
        /// <param name="result5">Result 5.</param>
        /// <param name="result6">Result 6.</param>
        /// <param name="mergeFunc">Merges two errors into one.</param>
        /// <remarks>
        /// <code>
        /// (Ok 1, Ok 2, Ok 3, Ok 4, Ok 5, Ok 6, Ok 7)                       ── Plus(merge) ──▶ Ok (1, 2, 3, 4, 5, 6, 7)
        /// (Ok 1, Fail "sold out", Ok 3, Ok 4, Ok 5, Ok 6, Ok 7)            ── Plus(merge) ──▶ Fail "sold out"
        /// (Ok 1, Fail "sold out", Ok 3, Ok 4, Ok 5, Ok 6, Fail "declined") ── Plus(merge) ──▶ Fail merge("sold out", "declined")    every failure kept
        /// </code>
        /// </remarks>
        public static Result<(T0, T1, T2, T3, T4, T5, T6), TError>
            Plus<T0, T1, T2, T3, T4, T5, T6, TError>
                (this Result<T0, TError> result0, Result<T1, TError> result1, Result<T2, TError> result2, Result<T3, TError> result3, Result<T4, TError> result4, Result<T5, TError> result5, Result<T6, TError> result6, Func<TError, TError, TError> mergeFunc)
                    => Result.Plus(Result.Plus(result0, result1, result2, mergeFunc.ThrowIfDefault(nameof(mergeFunc))), Result.Plus(result3, result4, result5, result6, mergeFunc.ThrowIfDefault(nameof(mergeFunc))), mergeFunc.ThrowIfDefault(nameof(mergeFunc))).Map(TupleHelper.Unfold);

        /// <summary>Returns a success holding all 7 values as a tuple if every result succeeds. Otherwise returns a failure with the errors of every failed result, merged with <typeparamref name="TError"/>'s <c>Plus</c>.</summary>
        /// <typeparam name="T0">The type of the value of result 0.</typeparam>
        /// <typeparam name="T1">The type of the value of result 1.</typeparam>
        /// <typeparam name="T2">The type of the value of result 2.</typeparam>
        /// <typeparam name="T3">The type of the value of result 3.</typeparam>
        /// <typeparam name="T4">The type of the value of result 4.</typeparam>
        /// <typeparam name="T5">The type of the value of result 5.</typeparam>
        /// <typeparam name="T6">The type of the value of result 6.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="result0">Result 0.</param>
        /// <param name="result1">Result 1.</param>
        /// <param name="result2">Result 2.</param>
        /// <param name="result3">Result 3.</param>
        /// <param name="result4">Result 4.</param>
        /// <param name="result5">Result 5.</param>
        /// <param name="result6">Result 6.</param>
        /// <remarks>
        /// <code>
        /// (Ok 1, Ok 2, Ok 3, Ok 4, Ok 5, Ok 6, Ok 7)       ── Plus() ──▶ Ok (1, 2, 3, 4, 5, 6, 7)
        /// (Ok 1, Fail e1, Ok 3, Ok 4, Ok 5, Ok 6, Ok 7)    ── Plus() ──▶ Fail e1
        /// (Ok 1, Fail e1, Ok 3, Ok 4, Ok 5, Ok 6, Fail e2) ── Plus() ──▶ Fail e1.Plus(e2)    every failure kept
        /// </code>
        /// </remarks>
        public static Result<(T0, T1, T2, T3, T4, T5, T6), TError>
            Plus<T0, T1, T2, T3, T4, T5, T6, TError>
                (this Result<T0, TError> result0, Result<T1, TError> result1, Result<T2, TError> result2, Result<T3, TError> result3, Result<T4, TError> result4, Result<T5, TError> result5, Result<T6, TError> result6) where TError : IPlus<TError, TError>
                    => Result.Plus(Result.Plus(result0, result1, result2), Result.Plus(result3, result4, result5, result6)).Map(TupleHelper.Unfold);

        /// <summary>Returns a success holding all 7 values as a tuple if every result succeeds. Otherwise returns a failure with the errors of every failed result, in order.</summary>
        /// <typeparam name="T0">The type of the value of result 0.</typeparam>
        /// <typeparam name="T1">The type of the value of result 1.</typeparam>
        /// <typeparam name="T2">The type of the value of result 2.</typeparam>
        /// <typeparam name="T3">The type of the value of result 3.</typeparam>
        /// <typeparam name="T4">The type of the value of result 4.</typeparam>
        /// <typeparam name="T5">The type of the value of result 5.</typeparam>
        /// <typeparam name="T6">The type of the value of result 6.</typeparam>
        /// <param name="result0">Result 0.</param>
        /// <param name="result1">Result 1.</param>
        /// <param name="result2">Result 2.</param>
        /// <param name="result3">Result 3.</param>
        /// <param name="result4">Result 4.</param>
        /// <param name="result5">Result 5.</param>
        /// <param name="result6">Result 6.</param>
        /// <remarks>
        /// <code>
        /// (Ok 1, Ok 2, Ok 3, Ok 4, Ok 5, Ok 6, Ok 7)                           ── Plus() ──▶ Ok (1, 2, 3, 4, 5, 6, 7)
        /// (Ok 1, Fail ["sold out"], Ok 3, Ok 4, Ok 5, Ok 6, Ok 7)              ── Plus() ──▶ Fail ["sold out"]
        /// (Ok 1, Fail ["sold out"], Ok 3, Ok 4, Ok 5, Ok 6, Fail ["declined"]) ── Plus() ──▶ Fail ["sold out", "declined"]    every failure kept, in order
        /// </code>
        /// </remarks>
        public static Result<(T0, T1, T2, T3, T4, T5, T6)>
            Plus<T0, T1, T2, T3, T4, T5, T6>
                (this Result<T0> result0, Result<T1> result1, Result<T2> result2, Result<T3> result3, Result<T4> result4, Result<T5> result5, Result<T6> result6)
                    => Result.Plus(Result.Plus(result0, result1, result2), Result.Plus(result3, result4, result5, result6)).Map(TupleHelper.Unfold);

        /// <summary>Returns a success holding all 8 values as a tuple if every result succeeds. Otherwise returns a failure with the errors of every failed result, merged with <paramref name="mergeFunc"/>.</summary>
        /// <typeparam name="T0">The type of the value of result 0.</typeparam>
        /// <typeparam name="T1">The type of the value of result 1.</typeparam>
        /// <typeparam name="T2">The type of the value of result 2.</typeparam>
        /// <typeparam name="T3">The type of the value of result 3.</typeparam>
        /// <typeparam name="T4">The type of the value of result 4.</typeparam>
        /// <typeparam name="T5">The type of the value of result 5.</typeparam>
        /// <typeparam name="T6">The type of the value of result 6.</typeparam>
        /// <typeparam name="T7">The type of the value of result 7.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="result0">Result 0.</param>
        /// <param name="result1">Result 1.</param>
        /// <param name="result2">Result 2.</param>
        /// <param name="result3">Result 3.</param>
        /// <param name="result4">Result 4.</param>
        /// <param name="result5">Result 5.</param>
        /// <param name="result6">Result 6.</param>
        /// <param name="result7">Result 7.</param>
        /// <param name="mergeFunc">Merges two errors into one.</param>
        /// <remarks>
        /// <code>
        /// (Ok 1, Ok 2, Ok 3, Ok 4, Ok 5, Ok 6, Ok 7, Ok 8)                       ── Plus(merge) ──▶ Ok (1, 2, 3, 4, 5, 6, 7, 8)
        /// (Ok 1, Fail "sold out", Ok 3, Ok 4, Ok 5, Ok 6, Ok 7, Ok 8)            ── Plus(merge) ──▶ Fail "sold out"
        /// (Ok 1, Fail "sold out", Ok 3, Ok 4, Ok 5, Ok 6, Ok 7, Fail "declined") ── Plus(merge) ──▶ Fail merge("sold out", "declined")    every failure kept
        /// </code>
        /// </remarks>
        public static Result<(T0, T1, T2, T3, T4, T5, T6, T7), TError>
            Plus<T0, T1, T2, T3, T4, T5, T6, T7, TError>
                (this Result<T0, TError> result0, Result<T1, TError> result1, Result<T2, TError> result2, Result<T3, TError> result3, Result<T4, TError> result4, Result<T5, TError> result5, Result<T6, TError> result6, Result<T7, TError> result7, Func<TError, TError, TError> mergeFunc)
                    => Result.Plus(Result.Plus(result0, result1, result2, result3, mergeFunc.ThrowIfDefault(nameof(mergeFunc))), Result.Plus(result4, result5, result6, result7, mergeFunc.ThrowIfDefault(nameof(mergeFunc))), mergeFunc.ThrowIfDefault(nameof(mergeFunc))).Map(TupleHelper.Unfold);

        /// <summary>Returns a success holding all 8 values as a tuple if every result succeeds. Otherwise returns a failure with the errors of every failed result, merged with <typeparamref name="TError"/>'s <c>Plus</c>.</summary>
        /// <typeparam name="T0">The type of the value of result 0.</typeparam>
        /// <typeparam name="T1">The type of the value of result 1.</typeparam>
        /// <typeparam name="T2">The type of the value of result 2.</typeparam>
        /// <typeparam name="T3">The type of the value of result 3.</typeparam>
        /// <typeparam name="T4">The type of the value of result 4.</typeparam>
        /// <typeparam name="T5">The type of the value of result 5.</typeparam>
        /// <typeparam name="T6">The type of the value of result 6.</typeparam>
        /// <typeparam name="T7">The type of the value of result 7.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="result0">Result 0.</param>
        /// <param name="result1">Result 1.</param>
        /// <param name="result2">Result 2.</param>
        /// <param name="result3">Result 3.</param>
        /// <param name="result4">Result 4.</param>
        /// <param name="result5">Result 5.</param>
        /// <param name="result6">Result 6.</param>
        /// <param name="result7">Result 7.</param>
        /// <remarks>
        /// <code>
        /// (Ok 1, Ok 2, Ok 3, Ok 4, Ok 5, Ok 6, Ok 7, Ok 8)       ── Plus() ──▶ Ok (1, 2, 3, 4, 5, 6, 7, 8)
        /// (Ok 1, Fail e1, Ok 3, Ok 4, Ok 5, Ok 6, Ok 7, Ok 8)    ── Plus() ──▶ Fail e1
        /// (Ok 1, Fail e1, Ok 3, Ok 4, Ok 5, Ok 6, Ok 7, Fail e2) ── Plus() ──▶ Fail e1.Plus(e2)    every failure kept
        /// </code>
        /// </remarks>
        public static Result<(T0, T1, T2, T3, T4, T5, T6, T7), TError>
            Plus<T0, T1, T2, T3, T4, T5, T6, T7, TError>
                (this Result<T0, TError> result0, Result<T1, TError> result1, Result<T2, TError> result2, Result<T3, TError> result3, Result<T4, TError> result4, Result<T5, TError> result5, Result<T6, TError> result6, Result<T7, TError> result7) where TError : IPlus<TError, TError>
                    => Result.Plus(Result.Plus(result0, result1, result2, result3), Result.Plus(result4, result5, result6, result7)).Map(TupleHelper.Unfold);

        /// <summary>Returns a success holding all 8 values as a tuple if every result succeeds. Otherwise returns a failure with the errors of every failed result, in order.</summary>
        /// <typeparam name="T0">The type of the value of result 0.</typeparam>
        /// <typeparam name="T1">The type of the value of result 1.</typeparam>
        /// <typeparam name="T2">The type of the value of result 2.</typeparam>
        /// <typeparam name="T3">The type of the value of result 3.</typeparam>
        /// <typeparam name="T4">The type of the value of result 4.</typeparam>
        /// <typeparam name="T5">The type of the value of result 5.</typeparam>
        /// <typeparam name="T6">The type of the value of result 6.</typeparam>
        /// <typeparam name="T7">The type of the value of result 7.</typeparam>
        /// <param name="result0">Result 0.</param>
        /// <param name="result1">Result 1.</param>
        /// <param name="result2">Result 2.</param>
        /// <param name="result3">Result 3.</param>
        /// <param name="result4">Result 4.</param>
        /// <param name="result5">Result 5.</param>
        /// <param name="result6">Result 6.</param>
        /// <param name="result7">Result 7.</param>
        /// <remarks>
        /// <code>
        /// (Ok 1, Ok 2, Ok 3, Ok 4, Ok 5, Ok 6, Ok 7, Ok 8)                           ── Plus() ──▶ Ok (1, 2, 3, 4, 5, 6, 7, 8)
        /// (Ok 1, Fail ["sold out"], Ok 3, Ok 4, Ok 5, Ok 6, Ok 7, Ok 8)              ── Plus() ──▶ Fail ["sold out"]
        /// (Ok 1, Fail ["sold out"], Ok 3, Ok 4, Ok 5, Ok 6, Ok 7, Fail ["declined"]) ── Plus() ──▶ Fail ["sold out", "declined"]    every failure kept, in order
        /// </code>
        /// </remarks>
        public static Result<(T0, T1, T2, T3, T4, T5, T6, T7)>
            Plus<T0, T1, T2, T3, T4, T5, T6, T7>
                (this Result<T0> result0, Result<T1> result1, Result<T2> result2, Result<T3> result3, Result<T4> result4, Result<T5> result5, Result<T6> result6, Result<T7> result7)
                    => Result.Plus(Result.Plus(result0, result1, result2, result3), Result.Plus(result4, result5, result6, result7)).Map(TupleHelper.Unfold);

    }
}
