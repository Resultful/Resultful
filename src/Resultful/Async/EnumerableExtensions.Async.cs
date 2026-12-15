using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Resultful.Utils;

namespace Resultful
{
    public static partial class EnumerableExtensions
    {
        //ReduceAsync on List<T>
        /// <summary>Combines the items in order with <paramref name="aggrFunc"/>.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="values">The items.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// Throws <see cref="System.ArgumentException"/> if there are no items.
        /// <code>
        /// [5, 2, 3] ── ReduceAsync(async (a, b) =&gt; a + b) ──▶ 10
        /// []        ── ReduceAsync(async (a, b) =&gt; a + b) ──▶ throws ArgumentException
        /// </code>
        /// </remarks>
        public static async Task<T> ReduceAsync<T>(this IEnumerable<T> values,
            Func<T, T, Task<T>> aggrFunc)
        {
            using (var enumerator = values.ThrowIfDefault(nameof(values)).GetEnumerator())
            {
                return await InternalList.ReduceInternalAsync(enumerator, aggrFunc).ConfigureAwait(false);
            }
        }

        //TryReduceAsync on List<T>
        /// <summary>Combines the items in order with <paramref name="aggrFunc"/>. Returns None if there are no items.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="values">The items.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// <code>
        /// [5, 2, 3] ── TryReduceAsync(async (a, b) =&gt; a + b) ──▶ Some 10
        /// []        ── TryReduceAsync(async (a, b) =&gt; a + b) ──▶ None
        /// </code>
        /// </remarks>
        public static async Task<Option<T>> TryReduceAsync<T>(this IEnumerable<T> values,
            Func<T, T, Task<T>> aggrFunc)
        {
            using (var enumerator = values.ThrowIfDefault(nameof(values)).GetEnumerator())
            {
                return await InternalList.TryReduceInternalAsync(enumerator, aggrFunc).ConfigureAwait(false);
            }
        }

        //ReduceUntil on List<T>
        /// <summary>Combines the items in order with <paramref name="aggrFunc"/>, stopping when it returns None, and returns the last combined value.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="values">The items.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// Throws <see cref="System.ArgumentException"/> if there are no items.
        /// <code>
        /// [5, 2, 3] ── ReduceUntilAsync(cap at 9) ──▶ 7    stops when aggrFunc gives None
        /// []        ── ReduceUntilAsync(cap at 9) ──▶ throws ArgumentException
        /// (cap at 9 = async (a, b) =&gt; a + b &lt;= 9 ? Some (a + b) : None)
        /// </code>
        /// </remarks>
        public static async Task<T> ReduceUntilAsync<T>(this IEnumerable<T> values,
            Func<T, T, Task<Option<T>>> aggrFunc)
        {
            using (var enumerator = values.ThrowIfDefault(nameof(values)).GetEnumerator())
            {
                return await InternalList.ReduceUntilInternalAsync(enumerator, aggrFunc).ConfigureAwait(false);
            }
        }

        //TryReduceUntil on List<T>
        /// <summary>Combines the items in order with <paramref name="aggrFunc"/>, stopping when it returns None. Returns the last combined value, or None if there are no items.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="values">The items.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// <code>
        /// [5, 2, 3] ── TryReduceUntilAsync(cap at 9) ──▶ Some 7    stops when aggrFunc gives None
        /// []        ── TryReduceUntilAsync(cap at 9) ──▶ None
        /// (cap at 9 = async (a, b) =&gt; a + b &lt;= 9 ? Some (a + b) : None)
        /// </code>
        /// </remarks>
        public static async Task<Option<T>> TryReduceUntilAsync<T>(this IEnumerable<T> values,
            Func<T, T, Task<Option<T>>> aggrFunc)
        {
            using (var enumerator = values.ThrowIfDefault(nameof(values)).GetEnumerator())
            {
                return await InternalList.TryReduceUntilInternalAsync(enumerator, aggrFunc).ConfigureAwait(false);
            }
        }

        //FoldAsync on List<T>
        /// <summary>Combines <paramref name="seed"/> and the items in order with <paramref name="aggrFunc"/>.</summary>
        /// <typeparam name="TResult">The type of the accumulated value.</typeparam>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="values">The items.</param>
        /// <param name="seed">The starting value.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// <code>
        /// seed 10, [5, 2, 3] ── FoldAsync(async (a, b) =&gt; a + b) ──▶ 20
        /// seed 10, []        ── FoldAsync(async (a, b) =&gt; a + b) ──▶ 10
        /// </code>
        /// </remarks>
        public static async Task<TResult> FoldAsync<TResult, T>(this IEnumerable<T> values, TResult seed,
            Func<TResult, T, Task<TResult>> aggrFunc)
        {
            using (var enumerator = values.ThrowIfDefault(nameof(values)).GetEnumerator())
            {
                return await InternalList.FoldInternalAsync(enumerator, seed, aggrFunc.ThrowIfDefault(nameof(aggrFunc))).ConfigureAwait(false);
            }
        }

        //FoldUntil on List<T>
        /// <summary>Combines <paramref name="seed"/> and the items in order with <paramref name="aggrFunc"/>, stopping when it returns None, and returns the last combined value.</summary>
        /// <typeparam name="TResult">The type of the accumulated value.</typeparam>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="values">The items.</param>
        /// <param name="seed">The task that gives the starting value. It is awaited first.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// <code>
        /// seed (task of 0), [5, 2, 3] ── FoldUntilAsync(cap at 9) ──▶ 7    stops when aggrFunc gives None (5 + 2 + 3 &gt; 9)
        /// seed (task of 0), []        ── FoldUntilAsync(cap at 9) ──▶ 0
        /// (cap at 9 = async (a, b) =&gt; a + b &lt;= 9 ? Some (a + b) : None)
        /// </code>
        /// </remarks>
        public static async Task<TResult> FoldUntilAsync<TResult, T>(this IEnumerable<T> values, Task<TResult> seed,
            Func<TResult, T, Task<Option<TResult>>> aggrFunc)
        {
            var finalSeed = await seed.ThrowIfDefault(nameof(seed)).ConfigureAwait(false);
            return await FoldUntilAsync(values.ThrowIfDefault(nameof(values)), finalSeed, aggrFunc)
                .ConfigureAwait(false);
        }

        /// <summary>Combines <paramref name="seed"/> and the items in order with <paramref name="aggrFunc"/>, stopping when it returns None, and returns the last combined value.</summary>
        /// <typeparam name="TResult">The type of the accumulated value.</typeparam>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="values">The items.</param>
        /// <param name="seed">The starting value.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// <code>
        /// seed 0, [5, 2, 3] ── FoldUntilAsync(cap at 9) ──▶ 7    stops when aggrFunc gives None (5 + 2 + 3 &gt; 9)
        /// seed 0, []        ── FoldUntilAsync(cap at 9) ──▶ 0
        /// (cap at 9 = async (a, b) =&gt; a + b &lt;= 9 ? Some (a + b) : None)
        /// </code>
        /// </remarks>
        public static async Task<TResult> FoldUntilAsync<TResult, T>(this IEnumerable<T> values, TResult seed,
            Func<TResult, T, Task<Option<TResult>>> aggrFunc)
        {
            using (var enumerator = values.ThrowIfDefault(nameof(values)).GetEnumerator())
            {
                return await InternalList.FoldUntilInternalAsync(enumerator, seed, aggrFunc.ThrowIfDefault(nameof(aggrFunc)))
                    .ConfigureAwait(false);
            }
        }


    }
}
