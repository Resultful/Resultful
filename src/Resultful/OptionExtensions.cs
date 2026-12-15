using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices.ComTypes;
using System.Threading.Tasks;
using OneOf.Types;
using Resultful.Utils;

namespace Resultful
{
    /// <summary>Builders and extension methods for <c>Option&lt;T&gt;</c>, for tasks of options and for sequences of options.</summary>
    /// <remarks>Arguments must not be null unless their documentation says otherwise. A null delegate, task or sequence throws <see cref="System.ArgumentNullException"/> or <see cref="System.NullReferenceException"/>, depending on the member, and some members only fail when they would use it. Exceptions thrown by a delegate are not caught.</remarks>
    public static partial class Option
    {
        /// <summary>Returns <paramref name="value"/> as an option with a value.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The value.</param>
        /// <remarks>
        /// A <c>null</c> value still gives an option with a value. Use <c>ToOption</c> to turn <c>null</c> into None.
        /// <code>
        /// "SAVE10" ── Some() ──▶ Some "SAVE10"
        /// null     ── Some() ──▶ Some null    (not None)
        /// </code>
        /// </remarks>
        public static Option<T> Some<T>(this T value) => value;

        //Plus on Option<T>
        /// <summary>Returns an option with both values as a tuple if both have a value, otherwise None.</summary>
        /// <typeparam name="TLeft">The type of the left value.</typeparam>
        /// <typeparam name="TRight">The type of the right value.</typeparam>
        /// <param name="left">The first option.</param>
        /// <param name="right">The second option.</param>
        /// <remarks>
        /// <code>
        /// (Some 5, Some 2) ── Plus() ──▶ Some (5, 2)
        /// (Some 5, None)   ── Plus() ──▶ None
        /// (None, Some 2)   ── Plus() ──▶ None
        /// (None, None)     ── Plus() ──▶ None
        /// </code>
        /// </remarks>
        public static Option<(TLeft, TRight)> Plus<TLeft, TRight>(this Option<TLeft> left, Option<TRight> right)
            => left.Bind(leftValue => right.Map(rightValue => (leftValue, rightValue)));

        /// <summary>Returns an option with the left value's <c>Plus</c> of the right value if both have a value, otherwise None.</summary>
        /// <typeparam name="TLeft">The type of the left value.</typeparam>
        /// <typeparam name="TRight">The type of the right value.</typeparam>
        /// <typeparam name="TResult">The type of the combined value.</typeparam>
        /// <param name="left">The first option.</param>
        /// <param name="right">The second option.</param>
        /// <remarks>
        /// <code>
        /// (Some 5, Some 2) ── Plus() ──▶ Some 5.Plus(2)
        /// (Some 5, None)   ── Plus() ──▶ None
        /// (None, Some 2)   ── Plus() ──▶ None
        /// (None, None)     ── Plus() ──▶ None
        /// </code>
        /// </remarks>
        public static Option<TResult> Plus<TLeft, TRight, TResult>(this Option<TLeft> left, Option<TRight> right) where TLeft : IPlus<TRight, TResult>
            => left.Bind(leftValue => right.Map(leftValue.Plus));

        /// <summary>Returns an option with the two values combined by <paramref name="plusFunc"/> if both have a value, otherwise None.</summary>
        /// <typeparam name="TLeft">The type of the left value.</typeparam>
        /// <typeparam name="TRight">The type of the right value.</typeparam>
        /// <typeparam name="TResult">The type of the combined value.</typeparam>
        /// <param name="left">The first option.</param>
        /// <param name="right">The second option.</param>
        /// <param name="plusFunc">Combines the two values.</param>
        /// <remarks>
        /// <code>
        /// (Some 5, Some 2) ── Plus((a, b) =&gt; a + b) ──▶ Some 7
        /// (Some 5, None)   ── Plus((a, b) =&gt; a + b) ──▶ None
        /// (None, Some 2)   ── Plus((a, b) =&gt; a + b) ──▶ None
        /// (None, None)     ── Plus((a, b) =&gt; a + b) ──▶ None
        /// (plusFunc runs only when both have a value)
        /// </code>
        /// </remarks>
        public static Option<TResult> Plus<TLeft, TRight, TResult>(this Option<TLeft> left, Option<TRight> right, Func<TLeft, TRight, TResult> plusFunc)
            => left.Bind(leftValue => right.Map(rightValue => plusFunc.ThrowIfDefault(nameof(plusFunc))(leftValue, rightValue)));

        //Flatten on Option<Option<T>>
        /// <summary>Returns the inner option, or None if the outer option is None.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The option.</param>
        /// <remarks>
        /// <code>
        /// Some (Some "SAVE10") ── Flatten() ──▶ Some "SAVE10"
        /// Some None            ── Flatten() ──▶ None
        /// None                 ── Flatten() ──▶ None
        /// </code>
        /// </remarks>
        public static Option<T> Flatten<T>(this Option<Option<T>> value)
            => value.Match(Result.Id, _ => Option<T>.None);

        //Unroll on IEnumerable<Option<T>>
        /// <summary>Returns every option's value, in order, if all of them have one. Returns None if any item is None, as <c>Unroll</c> over results fails if any result fails.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="values">The options.</param>
        /// <remarks>
        /// <code>
        /// [Some 5, Some 2, Some 3] ── Unroll() ──▶ Some [5, 2, 3]
        /// [Some 5, None, Some 3]   ── Unroll() ──▶ None    one None, as one failure fails Unroll over results
        /// []                       ── Unroll() ──▶ Some []
        /// </code>
        /// </remarks>
        public static Option<IEnumerable<T>> Unroll<T>(this IEnumerable<Option<T>> values)
        {
            var found = new List<T>();
            foreach (var item in values.ThrowIfDefault(nameof(values)))
            {
                if (!item.Match(value => { found.Add(value); return true; }, _ => false))
                {
                    return Option<IEnumerable<T>>.None;
                }
            }

            return found.Some<IEnumerable<T>>();
        }

        //Values on IEnumerable<Option<T>>
        /// <summary>Returns the values of the options that have one, in order. None items are skipped.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="values">The options.</param>
        /// <remarks>
        /// <code>
        /// [Some 5, None, Some 3] ── Values() ──▶ [5, 3]    None skipped
        /// [None, None]           ── Values() ──▶ []
        /// </code>
        /// </remarks>
        public static IEnumerable<T> Values<T>(this IEnumerable<Option<T>> values)
            => values.ThrowIfDefault(nameof(values)).SelectMany(item => item.Match(value => new[] { value }, _ => EmptyArray<T>.Get));

        //ToOption
        /// <summary>Returns None if <paramref name="value"/> is <c>null</c>, or an option with the value otherwise.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The value.</param>
        /// <remarks>
        /// <code>
        /// "SAVE10" ── ToOption() ──▶ Some "SAVE10"
        /// null     ── ToOption() ──▶ None
        /// </code>
        /// </remarks>
        public static Option<T> ToOption<T>(this T value)
            => value?.Some() ?? new None();

        //Reduce on List<Option<T>>
        /// <summary>Combines the values in order with <paramref name="aggrFunc"/>. Returns None if any item is None.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="values">The options.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// Throws <see cref="System.ArgumentException"/> if there are no items.
        /// <code>
        /// [Some 5, Some 2, Some 3] ── Reduce((a, b) =&gt; a + b) ──▶ Some 10
        /// [Some 5, None, Some 3]   ── Reduce((a, b) =&gt; a + b) ──▶ None    one None makes it None
        /// []                       ── Reduce((a, b) =&gt; a + b) ──▶ throws ArgumentException
        /// </code>
        /// </remarks>
        public static Option<T> Reduce<T>(this IEnumerable<Option<T>> values, Func<T, T, T> aggrFunc)
        {
            using (var enumerator = values.ThrowIfDefault(nameof(values)).GetEnumerator())
            {
                return InternalList.ReduceInternal(enumerator, (acc, val) => AggrHelper.Func(acc, val, aggrFunc));
            }
        }

        /// <summary>Combines the values in order with <typeparamref name="T"/>'s <c>Plus</c>. Returns None if any item is None.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="values">The options.</param>
        /// <remarks>
        /// Throws <see cref="System.ArgumentException"/> if there are no items.
        /// <code>
        /// [Some 5, Some 2, Some 3] ── Reduce() ──▶ Some 5.Plus(2).Plus(3)
        /// [Some 5, None, Some 3]   ── Reduce() ──▶ None    one None makes it None
        /// []                       ── Reduce() ──▶ throws ArgumentException
        /// </code>
        /// </remarks>
        public static Option<T> Reduce<T>(this IEnumerable<Option<T>> values) where T : IPlus<T, T>
            => values.ThrowIfDefault(nameof(values)).Reduce((x, y) => x.Plus(y));

        //ReduceUntil on List<Option<T>>
        /// <summary>Combines the values in order with <paramref name="aggrFunc"/>. Returns None if any item read is None, or if <paramref name="aggrFunc"/> returns None.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="values">The options.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// Throws <see cref="System.ArgumentException"/> if there are no items.
        /// <code>
        /// [Some 5, Some 2, Some 3] ── ReduceUntil((a, b) =&gt; Some (a + b)) ──▶ Some 10
        /// [Some 5, None, Some 3]   ── ReduceUntil((a, b) =&gt; Some (a + b)) ──▶ None      one None makes it None
        /// [None, Some 3]           ── ReduceUntil((a, b) =&gt; Some (a + b)) ──▶ None
        /// [Some 5, Some 2, Some 3] ── ReduceUntil((a, b) =&gt; None)         ──▶ None      aggrFunc gave None
        /// []                       ── ReduceUntil((a, b) =&gt; Some (a + b)) ──▶ throws ArgumentException
        /// </code>
        /// </remarks>
        public static Option<T> ReduceUntil<T>(this IEnumerable<Option<T>> values,
            Func<T, T, Option<T>> aggrFunc)
        {
            using (var enumerator = values.ThrowIfDefault(nameof(values)).GetEnumerator())
            {
                return InternalList.ReduceUntilInternal(enumerator,
                    (acc, val) => AggrHelper.FuncUntil(acc, val, aggrFunc));
            }
        }

        //Fold on List<Option<T>>
        /// <summary>Combines <paramref name="seed"/> and the values in order with <paramref name="aggrFunc"/>. Returns None if the seed or any item is None.</summary>
        /// <typeparam name="TResult">The type of the accumulated value.</typeparam>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="values">The options.</param>
        /// <param name="seed">The starting value.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// <code>
        /// seed Some 10, [Some 5, Some 2, Some 3] ── Fold((a, b) =&gt; a + b) ──▶ Some 20
        /// seed Some 10, [Some 5, None, Some 3]   ── Fold((a, b) =&gt; a + b) ──▶ None       one None makes it None
        /// seed None, [Some 5, Some 3]            ── Fold((a, b) =&gt; a + b) ──▶ None
        /// seed Some 10, []                       ── Fold((a, b) =&gt; a + b) ──▶ Some 10
        /// </code>
        /// </remarks>
        public static Option<TResult> Fold<TResult, T>(this IEnumerable<Option<T>> values, Option<TResult> seed,
            Func<TResult, T, TResult> aggrFunc)
        {
            using (var enumerator = values.ThrowIfDefault(nameof(values)).GetEnumerator())
            {
                return InternalList.FoldInternal(enumerator, seed, (acc, val) => AggrHelper.Func(acc, val, aggrFunc));
            }
        }

        //FoldUntil on List<Option<T>>
        /// <summary>Combines <paramref name="seed"/> and the values in order with <paramref name="aggrFunc"/>, stopping when it returns None and keeping the last combined value. Returns None if the seed or an item read is None.</summary>
        /// <typeparam name="TResult">The type of the accumulated value.</typeparam>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="values">The options.</param>
        /// <param name="seed">The starting value.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// <code>
        /// seed Some 0, [Some 5, Some 2, Some 3] ── FoldUntil((a, b) =&gt; Some (a + b)) ──▶ Some 10
        /// seed Some 0, [Some 5, Some 2, Some 3] ── FoldUntil(cap at 9)                  ──▶ Some 7     stops when aggrFunc gives None (5 + 2 + 3 &gt; 9)
        /// seed Some 0, [Some 5, None, Some 3]   ── FoldUntil((a, b) =&gt; Some (a + b)) ──▶ None       one None makes it None
        /// (cap at 9 = (a, b) =&gt; a + b &lt;= 9 ? Some (a + b) : None)
        /// </code>
        /// </remarks>
        public static Option<TResult> FoldUntil<TResult, T>(this IEnumerable<Option<T>> values, Option<TResult> seed,
            Func<TResult, T, Option<TResult>> aggrFunc)
        {
            using (var enumerator = values.ThrowIfDefault(nameof(values)).GetEnumerator())
            {
                return InternalList.FoldUntilInternal(enumerator, seed,
                    (acc, val) => AggrHelper.FoldUntilStep(acc, val, aggrFunc));
            }
        }

        //TryReduceUntil on List<Option<T>>
        /// <summary>Combines the values in order with <paramref name="aggrFunc"/>. Returns None if any item is None, or if there are no items.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="values">The options.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// <code>
        /// [Some 5, Some 2, Some 3] ── TryReduce((a, b) =&gt; a + b) ──▶ Some 10
        /// [Some 5, None, Some 3]   ── TryReduce((a, b) =&gt; a + b) ──▶ None    one None makes it None
        /// []                       ── TryReduce((a, b) =&gt; a + b) ──▶ None
        /// </code>
        /// </remarks>
        public static Option<T> TryReduce<T>(this IEnumerable<Option<T>> values,
            Func<T, T, T> aggrFunc)
        {
            using (var enumerator = values.ThrowIfDefault(nameof(values)).GetEnumerator())
            {
                return InternalList.TryReduceInternal(enumerator,
                    (acc, val) => AggrHelper.Func(acc, val, aggrFunc)).Flatten();
            }
        }

        //TryReduceUntil on List<Option<T>>
        /// <summary>Combines the values in order with <paramref name="aggrFunc"/>. Returns None if any item read is None, or if <paramref name="aggrFunc"/> returns None. Returns None if there are no items.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="values">The options.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// <code>
        /// [Some 5, Some 2, Some 3] ── TryReduceUntil((a, b) =&gt; Some (a + b)) ──▶ Some 10
        /// [Some 5, None, Some 3]   ── TryReduceUntil((a, b) =&gt; Some (a + b)) ──▶ None      one None makes it None
        /// [Some 5, Some 2, Some 3] ── TryReduceUntil((a, b) =&gt; None)         ──▶ None      aggrFunc gave None
        /// []                       ── TryReduceUntil((a, b) =&gt; Some (a + b)) ──▶ None
        /// </code>
        /// </remarks>
        public static Option<T> TryReduceUntil<T>(this IEnumerable<Option<T>> values,
            Func<T, T, Option<T>> aggrFunc)
        {
            using (var enumerator = values.ThrowIfDefault(nameof(values)).GetEnumerator())
            {
                return InternalList.TryReduceUntilInternal(enumerator,
                    (acc, val) => AggrHelper.FuncUntil(acc, val, aggrFunc)).Flatten();
            }
        }

    }
}
