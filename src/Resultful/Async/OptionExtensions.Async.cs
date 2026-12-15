using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using OneOf;
using OneOf.Types;
using Resultful.Utils;
using TaskExt;

namespace Resultful
{
    public static partial class Option
    {
        //ToOneOf
        /// <summary>Awaits <paramref name="value"/>, then returns the option as a <c>OneOf</c>: <c>T0</c> is the value, <c>T1</c> is <c>None</c>.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The task that produces the option.</param>
        /// <remarks>
        /// <code>
        /// Some "SAVE10" ── ToOneOf() ──▶ T0 "SAVE10"
        /// None          ── ToOneOf() ──▶ T1 None
        /// </code>
        /// </remarks>
        public static Task<OneOf<T, None>> ToOneOf<T>(this Task<Option<T>> value)
            => value.Map(x => x.ToOneOf());

        //Builder for Option<T> from Task<T> value
        /// <summary>Awaits <paramref name="value"/>, then returns its value as an option with a value.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The task that produces the value.</param>
        /// <remarks>
        /// <code>
        /// task of "SAVE10" ── Some() ──▶ Some "SAVE10"
        /// task of null     ── Some() ──▶ Some null    (not None)
        /// </code>
        /// </remarks>
        public static Task<Option<T>> Some<T>(this Task<T> value)
            => value.Map(item => item.Some());

        //Switch on Task<Option<T>>
        /// <summary>Awaits <paramref name="value"/>, then calls <paramref name="someFunc"/> with the value if there is one, or <paramref name="noneFunc"/> if the option is None.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The task that produces the option.</param>
        /// <param name="someFunc">Called with the value.</param>
        /// <param name="noneFunc">Called if the option is None.</param>
        /// <remarks>
        /// <code>
        /// Some "SAVE10" ── Switch(someFunc, noneFunc) ──▶ someFunc("SAVE10") runs    (noneFunc not called)
        /// None          ── Switch(someFunc, noneFunc) ──▶ noneFunc(None) runs        (someFunc not called)
        /// </code>
        /// </remarks>
        public static Task Switch<T>(this Task<Option<T>> value, Action<T> someFunc, Action<None> noneFunc)
            => value.Discard(item => item.Switch(
                someFunc.ThrowIfDefault(nameof(someFunc)),
                noneFunc.ThrowIfDefault(nameof(noneFunc))));

        /// <summary>Awaits <paramref name="value"/>, then calls <paramref name="someFunc"/> with the value if there is one, or <paramref name="noneFunc"/> if the option is None, and returns a task that completes when the call's task does.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The task that produces the option.</param>
        /// <param name="someFunc">Called with the value.</param>
        /// <param name="noneFunc">Called if the option is None.</param>
        /// <remarks>
        /// <code>
        /// Some "SAVE10" ── SwitchAsync(someFunc, noneFunc) ──▶ await someFunc("SAVE10")    (noneFunc not called)
        /// None          ── SwitchAsync(someFunc, noneFunc) ──▶ await noneFunc(None)        (someFunc not called)
        /// </code>
        /// </remarks>
        public static Task SwitchAsync<T>(this Task<Option<T>> value, Func<T, Task> someFunc, Func<None, Task> noneFunc)
            => value.DiscardAsync(item => item.Match(
                someFunc.ThrowIfDefault(nameof(someFunc)),
                noneFunc.ThrowIfDefault(nameof(noneFunc))));

        //Match on Task<Option<T>>
        /// <summary>Awaits <paramref name="value"/>, then calls <paramref name="someFunc"/> with the value if there is one, or <paramref name="noneFunc"/> if the option is None, and returns its task.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TResult">The type both functions return.</typeparam>
        /// <param name="value">The task that produces the option.</param>
        /// <param name="someFunc">Called with the value.</param>
        /// <param name="noneFunc">Called if the option is None.</param>
        /// <remarks>
        /// <code>
        /// Some "SAVE10" ── MatchAsync(someFunc, noneFunc) ──▶ await someFunc("SAVE10")    (noneFunc not called)
        /// None          ── MatchAsync(someFunc, noneFunc) ──▶ await noneFunc(None)        (someFunc not called)
        /// </code>
        /// </remarks>
        public static Task<TResult> MatchAsync<T, TResult>(this Task<Option<T>> value, Func<T, Task<TResult>> someFunc, Func<None, Task<TResult>> noneFunc)
            => value.Bind(item => item.Match(
                someFunc.ThrowIfDefault(nameof(someFunc)),
                noneFunc.ThrowIfDefault(nameof(noneFunc))));

        /// <summary>Awaits <paramref name="value"/>, then calls <paramref name="someFunc"/> with the value if there is one, or <paramref name="noneFunc"/> if the option is None, and returns what it returns.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TResult">The type both functions return.</typeparam>
        /// <param name="value">The task that produces the option.</param>
        /// <param name="someFunc">Called with the value.</param>
        /// <param name="noneFunc">Called if the option is None.</param>
        /// <remarks>
        /// <code>
        /// Some "SAVE10" ── Match(someFunc, noneFunc) ──▶ someFunc("SAVE10")    (noneFunc not called)
        /// None          ── Match(someFunc, noneFunc) ──▶ noneFunc(None)        (someFunc not called)
        /// </code>
        /// </remarks>
        public static Task<TResult> Match<T, TResult>(this Task<Option<T>> value, Func<T, TResult> someFunc, Func<None, TResult> noneFunc)
            => value.Map(item => item.Match(
                someFunc.ThrowIfDefault(nameof(someFunc)),
                noneFunc.ThrowIfDefault(nameof(noneFunc))));

        //Unwrap on Option<Task<T>>
        /// <summary>If the option has a value, awaits the task it holds and returns the task's value as an option. None stays None.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The option.</param>
        /// <remarks>
        /// <code>
        /// Some (task of "SAVE10") ── UnwrapAsync() ──▶ Some "SAVE10"    (task awaited)
        /// None                    ── UnwrapAsync() ──▶ None
        /// </code>
        /// </remarks>
        public static Task<Option<T>> UnwrapAsync<T>(this Option<Task<T>> value)
            => value.Match(
                async item => (await item.ConfigureAwait(false)).Some(),
                none => Task.FromResult<Option<T>>(none));

        //WhenAll on IEnumerable<Task<Option<T>>>
        /// <summary>Awaits the tasks held by the options that have a value, together, and returns their values in order as an option with a value. Returns None if any item is None, as <c>Unroll</c> does.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="values">The options.</param>
        /// <remarks>
        /// <code>
        /// [Some (task of 5), Some (task of 2)]       ── WhenAll() ──▶ Some [5, 2]    tasks awaited together
        /// [Some (task of 5), None, Some (task of 3)] ── WhenAll() ──▶ None           one None makes it None
        /// []                                         ── WhenAll() ──▶ Some []
        /// </code>
        /// </remarks>
        public static Task<Option<IEnumerable<T>>> WhenAll<T>(this IEnumerable<Option<Task<T>>> values)
            => Task.WhenAll(values.ThrowIfDefault(nameof(values)).Select(x => x.UnwrapAsync()))
                .Map(value => value.Unroll());

        //BindAsync on Option<T>
        /// <summary>Awaits <paramref name="value"/>, then: if the option has a value, returns what <paramref name="bindFunc"/> returns for it. None stays None and <paramref name="bindFunc"/> isn't called.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <param name="value">The task that produces the option.</param>
        /// <param name="bindFunc">Returns the next option from the value.</param>
        /// <remarks>
        /// <code>
        /// Some "SAVE10" ── Bind(lookup) ──▶ Some 10
        /// Some "OLD5"   ── Bind(lookup) ──▶ None    (lookup found nothing)
        /// None          ── Bind(lookup) ──▶ None    (bindFunc not called)
        /// (lookup = code =&gt; code == "SAVE10" ? Some 10 : None)
        /// </code>
        /// </remarks>
        public static Task<Option<TResult>> Bind<T, TResult>(this Task<Option<T>> value, Func<T, Option<TResult>> bindFunc)
            => value.Map(item => item.Bind(bindFunc));

        /// <summary>Awaits <paramref name="value"/>, then: if the option has a value, returns what <paramref name="bindFunc"/> returns for it. None stays None and <paramref name="bindFunc"/> isn't called.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <param name="value">The task that produces the option.</param>
        /// <param name="bindFunc">Returns the next option from the value.</param>
        /// <remarks>
        /// <code>
        /// Some "SAVE10" ── BindAsync(lookup) ──▶ Some 10
        /// Some "OLD5"   ── BindAsync(lookup) ──▶ None    (lookup found nothing)
        /// None          ── BindAsync(lookup) ──▶ None    (bindFunc not called)
        /// (lookup = async code =&gt; code == "SAVE10" ? Some 10 : None)
        /// </code>
        /// </remarks>
        public static Task<Option<TResult>> BindAsync<T, TResult>(this Task<Option<T>> value, Func<T, Task<Option<TResult>>> bindFunc)
            => value.Bind(item => item.BindAsync(bindFunc));

        //MapAsync on Option<T>
        /// <summary>Awaits <paramref name="value"/>, then: if the option has a value, returns an option with the value <paramref name="bindFunc"/> gives for it. None stays None.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <param name="value">The task that produces the option.</param>
        /// <param name="bindFunc">Maps the value.</param>
        /// <remarks>
        /// <code>
        /// Some "SAVE10" ── Map(code =&gt; code.Length) ──▶ Some 6
        /// None          ── Map(code =&gt; code.Length) ──▶ None    (bindFunc not called)
        /// </code>
        /// </remarks>
        public static Task<Option<TResult>> Map<T, TResult>(this Task<Option<T>> value, Func<T, TResult> bindFunc)
            => value.Map(item2 => item2.Map(bindFunc));

        /// <summary>Awaits <paramref name="value"/>, then: if the option has a value, returns an option with the value <paramref name="bindFunc"/> gives for it. None stays None.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <param name="value">The task that produces the option.</param>
        /// <param name="bindFunc">Maps the value.</param>
        /// <remarks>
        /// <code>
        /// Some "SAVE10" ── MapAsync(async code =&gt; code.Length) ──▶ Some 6
        /// None          ── MapAsync(async code =&gt; code.Length) ──▶ None    (bindFunc not called)
        /// </code>
        /// </remarks>
        public static Task<Option<TResult>> MapAsync<T, TResult>(this Task<Option<T>> value, Func<T, Task<TResult>> bindFunc)
            => value.Bind(item => item.MapAsync(bindFunc));

        //TeeAsync on Option<T>
        /// <summary>Awaits <paramref name="value"/>, then calls <paramref name="asyncFunc"/> with the value if there is one, awaits it, and returns the option unchanged.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The task that produces the option.</param>
        /// <param name="asyncFunc">Called with the value.</param>
        /// <remarks>
        /// <code>
        /// Some "SAVE10" ── TeeAsync(log) ──▶ Some "SAVE10"    (await log("SAVE10"))
        /// None          ── TeeAsync(log) ──▶ None             (log not called)
        /// </code>
        /// </remarks>
        public static Task<Option<T>> TeeAsync<T>(this Task<Option<T>> value, Func<T, Task> asyncFunc)
            => value.Bind(item => item.TeeAsync(asyncFunc));

        /// <summary>Awaits <paramref name="value"/>, then calls <paramref name="teeAction"/> with the value if there is one, and returns the option unchanged.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The task that produces the option.</param>
        /// <param name="teeAction">Called with the value.</param>
        /// <remarks>
        /// <code>
        /// Some "SAVE10" ── Tee(log) ──▶ Some "SAVE10"    (log("SAVE10") runs)
        /// None          ── Tee(log) ──▶ None             (log not called)
        /// </code>
        /// </remarks>
        public static Task<Option<T>> Tee<T>(this Task<Option<T>> value, Action<T> teeAction)
            => value.Map(item => item.Tee(teeAction));

        //FoldAsync on Option<T>
        /// <summary>Awaits <paramref name="value"/>, then: if the option has a value, returns what <paramref name="func"/> returns for <paramref name="seed"/> and the value. Otherwise returns <paramref name="seed"/>.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TResult">The type of the accumulated value.</typeparam>
        /// <param name="value">The task that produces the option.</param>
        /// <param name="seed">The starting value.</param>
        /// <param name="func">Combines the seed with the value.</param>
        /// <remarks>
        /// <code>
        /// Some 5 ── Fold(10, (acc, x) =&gt; acc + x) ──▶ 15
        /// None   ── Fold(10, (acc, x) =&gt; acc + x) ──▶ 10    (func not called)
        /// </code>
        /// </remarks>
        public static Task<TResult> Fold<T, TResult>(this Task<Option<T>> value, TResult seed, Func<TResult, T, TResult> func)
            => value.Map(x => x.Fold(seed, func));

        /// <summary>Awaits <paramref name="value"/>, then: if the option has a value, returns what <paramref name="func"/> returns for <paramref name="seed"/> and the value. Otherwise returns <paramref name="seed"/>.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TResult">The type of the accumulated value.</typeparam>
        /// <param name="value">The task that produces the option.</param>
        /// <param name="seed">The starting value.</param>
        /// <param name="func">Combines the seed with the value.</param>
        /// <remarks>
        /// <code>
        /// Some 5 ── FoldAsync(10, async (acc, x) =&gt; acc + x) ──▶ 15
        /// None   ── FoldAsync(10, async (acc, x) =&gt; acc + x) ──▶ 10    (func not called)
        /// </code>
        /// </remarks>
        public static Task<TResult> FoldAsync<T, TResult>(this Task<Option<T>> value, TResult seed, Func<TResult, T, Task<TResult>> func)
            => value.Bind(x => x.FoldAsync(seed, func));

        //FoldUntilAsync on Option<T>
        /// <summary>Awaits <paramref name="value"/>, then: if the option has a value, returns what <paramref name="func"/> returns for <paramref name="seed"/> and the value. Otherwise returns <paramref name="seed"/> as an option with a value.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TResult">The type of the accumulated value.</typeparam>
        /// <param name="value">The task that produces the option.</param>
        /// <param name="seed">The starting value.</param>
        /// <param name="func">Combines the seed with the value.</param>
        /// <remarks>
        /// <code>
        /// Some 5 ── FoldUntil(10, (acc, x) =&gt; Some (acc + x)) ──▶ Some 15
        /// Some 5 ── FoldUntil(10, (acc, x) =&gt; None)           ──▶ None
        /// None   ── FoldUntil(10, (acc, x) =&gt; Some (acc + x)) ──▶ Some 10    (func not called)
        /// </code>
        /// </remarks>
        public static Task<Option<TResult>> FoldUntil<T, TResult>(this Task<Option<T>> value, TResult seed, Func<TResult, T, Option<TResult>> func)
            => value.Map(x => x.FoldUntil(seed, func));

        /// <summary>Awaits <paramref name="value"/>, then: if the option has a value, returns what <paramref name="func"/> returns for <paramref name="seed"/> and the value. Otherwise returns <paramref name="seed"/> as an option with a value.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TResult">The type of the accumulated value.</typeparam>
        /// <param name="value">The task that produces the option.</param>
        /// <param name="seed">The starting value.</param>
        /// <param name="func">Combines the seed with the value.</param>
        /// <remarks>
        /// <code>
        /// Some 5 ── FoldUntilAsync(10, async (acc, x) =&gt; Some (acc + x)) ──▶ Some 15
        /// Some 5 ── FoldUntilAsync(10, async (acc, x) =&gt; None)           ──▶ None
        /// None   ── FoldUntilAsync(10, async (acc, x) =&gt; Some (acc + x)) ──▶ Some 10    (func not called)
        /// </code>
        /// </remarks>
        public static Task<Option<TResult>> FoldUntilAsync<T, TResult>(this Task<Option<T>> value, TResult seed, Func<TResult, T, Task<Option<TResult>>> func)
            => value.Bind(x => x.FoldUntilAsync(seed, func));


        //OrAsync on Option<T>

        /// <summary>Awaits <paramref name="value"/>, then returns the value if there is one, otherwise <paramref name="otherValue"/>.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The task that produces the option.</param>
        /// <param name="otherValue">Used if the option is None.</param>
        /// <remarks>
        /// <code>
        /// Some "SAVE10" ── Or("WELCOME") ──▶ "SAVE10"
        /// None          ── Or("WELCOME") ──▶ "WELCOME"
        /// </code>
        /// </remarks>
        public static Task<T> Or<T>(this Task<Option<T>> value, T otherValue)
            => value.Map(item => item.Or(otherValue));

        /// <summary>Awaits <paramref name="value"/>, then returns the value if there is one, otherwise the value <paramref name="otherValue"/> gives.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The task that produces the option.</param>
        /// <param name="otherValue">Awaited only if the option is None. It runs either way.</param>
        /// <remarks>
        /// <code>
        /// Some "SAVE10" ── OrAsync(task of "WELCOME") ──▶ "SAVE10"     (task not awaited, but already running)
        /// None          ── OrAsync(task of "WELCOME") ──▶ "WELCOME"    (task awaited)
        /// </code>
        /// </remarks>
        public static Task<T> OrAsync<T>(this Task<Option<T>> value, Task<T> otherValue)
            => value.Bind(item => item.OrAsync(otherValue));

        /// <summary>Awaits <paramref name="value"/>, then returns the value if there is one, otherwise what <paramref name="otherFunc"/> returns.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The task that produces the option.</param>
        /// <param name="otherFunc">Called only if the option is None.</param>
        /// <remarks>
        /// <code>
        /// Some "SAVE10" ── Or(() =&gt; "WELCOME") ──▶ "SAVE10"    (otherFunc not called)
        /// None          ── Or(() =&gt; "WELCOME") ──▶ "WELCOME"
        /// </code>
        /// </remarks>
        public static Task<T> Or<T>(this Task<Option<T>> value, Func<T> otherFunc)
            => value.Map(item => item.Or(otherFunc));

        /// <summary>Awaits <paramref name="value"/>, then returns the value if there is one, otherwise what <paramref name="otherFunc"/> returns.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The task that produces the option.</param>
        /// <param name="otherFunc">Called only if the option is None.</param>
        /// <remarks>
        /// <code>
        /// Some "SAVE10" ── OrAsync(async () =&gt; "WELCOME") ──▶ "SAVE10"    (otherFunc not called)
        /// None          ── OrAsync(async () =&gt; "WELCOME") ──▶ "WELCOME"
        /// </code>
        /// </remarks>
        public static Task<T> OrAsync<T>(this Task<Option<T>> value, Func<Task<T>> otherFunc)
            => value.Bind(item => item.OrAsync(otherFunc));

        /// <summary>Awaits <paramref name="value"/>, then returns the option if it has a value, otherwise <paramref name="other"/>.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The task that produces the option.</param>
        /// <param name="other">Used if the option is None.</param>
        /// <remarks>
        /// <code>
        /// Some "SAVE10" ── Or(Some "WELCOME") ──▶ Some "SAVE10"
        /// None          ── Or(Some "WELCOME") ──▶ Some "WELCOME"
        /// </code>
        /// </remarks>
        public static Task<Option<T>> Or<T>(this Task<Option<T>> value, Option<T> other)
            => value.Map(item => item.Or(other));

        /// <summary>Awaits <paramref name="value"/>, then returns the option if it has a value, otherwise the option <paramref name="other"/> gives.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The task that produces the option.</param>
        /// <param name="other">Awaited only if the option is None. It runs either way.</param>
        /// <remarks>
        /// <code>
        /// Some "SAVE10" ── OrAsync(task of Some "WELCOME") ──▶ Some "SAVE10"     (task not awaited, but already running)
        /// None          ── OrAsync(task of Some "WELCOME") ──▶ Some "WELCOME"    (task awaited)
        /// </code>
        /// </remarks>
        public static Task<Option<T>> OrAsync<T>(this Task<Option<T>> value, Task<Option<T>> other)
            => value.Bind(item => item.OrAsync(other));

        /// <summary>Awaits <paramref name="value"/>, then returns the option if it has a value, otherwise what <paramref name="otherFunc"/> returns.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The task that produces the option.</param>
        /// <param name="otherFunc">Called only if the option is None.</param>
        /// <remarks>
        /// <code>
        /// Some "SAVE10" ── Or(() =&gt; Some "WELCOME") ──▶ Some "SAVE10"    (otherFunc not called)
        /// None          ── Or(() =&gt; Some "WELCOME") ──▶ Some "WELCOME"
        /// </code>
        /// </remarks>
        public static Task<Option<T>> Or<T>(this Task<Option<T>> value, Func<Option<T>> otherFunc)
            => value.Map(item => item.Or(otherFunc));

        /// <summary>Awaits <paramref name="value"/>, then returns the option if it has a value, otherwise what <paramref name="otherFunc"/> returns.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The task that produces the option.</param>
        /// <param name="otherFunc">Called only if the option is None.</param>
        /// <remarks>
        /// <code>
        /// Some "SAVE10" ── OrAsync(async () =&gt; Some "WELCOME") ──▶ Some "SAVE10"    (otherFunc not called)
        /// None          ── OrAsync(async () =&gt; Some "WELCOME") ──▶ Some "WELCOME"
        /// </code>
        /// </remarks>
        public static Task<Option<T>> OrAsync<T>(this Task<Option<T>> value, Func<Task<Option<T>>> otherFunc)
            => value.Bind(item => item.OrAsync(otherFunc));

        //Flatten
        /// <summary>Awaits <paramref name="value"/>, then returns the inner option, or None if the outer option is None.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The task that produces the option.</param>
        /// <remarks>
        /// <code>
        /// Some (Some "SAVE10") ── Flatten() ──▶ Some "SAVE10"
        /// Some None            ── Flatten() ──▶ None
        /// None                 ── Flatten() ──▶ None
        /// </code>
        /// </remarks>
        public static Task<Option<T>> Flatten<T>(this Task<Option<Option<T>>> value)
            => value.Map(x => x.Flatten());

        //ToOptionAsync
        /// <summary>Awaits <paramref name="value"/>, then returns None if its value is <c>null</c>, or an option with the value otherwise.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The task that produces the value.</param>
        /// <remarks>
        /// <code>
        /// task of "SAVE10" ── ToOption() ──▶ Some "SAVE10"
        /// task of null     ── ToOption() ──▶ None
        /// </code>
        /// </remarks>
        public static Task<Option<T>> ToOption<T>(this Task<T> value)
            => value.Map(item => item.ToOption());

        //Reduce on List<Option<T>>
        /// <summary>Combines the values in order with <paramref name="aggrFunc"/>. Returns None if any item is None.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="values">The options.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// Throws <see cref="System.ArgumentException"/> if there are no items.
        /// <code>
        /// [Some 5, Some 2, Some 3] ── ReduceAsync(async (a, b) =&gt; a + b) ──▶ Some 10
        /// [Some 5, None, Some 3]   ── ReduceAsync(async (a, b) =&gt; a + b) ──▶ None    one None makes it None
        /// []                       ── ReduceAsync(async (a, b) =&gt; a + b) ──▶ throws ArgumentException
        /// </code>
        /// </remarks>
        public static async Task<Option<T>> ReduceAsync<T>(this IEnumerable<Option<T>> values, Func<T, T, Task<T>> aggrFunc)
        {
            using (var enumerator = values.ThrowIfDefault(nameof(values)).GetEnumerator())
            {
                return await InternalList.ReduceInternalAsync(enumerator,
                    (acc, val) => AggrHelper.FuncAsync(acc, val, aggrFunc))
                    .ConfigureAwait(false);
            }
        }

        //ReduceUntil on List<Option<T>>
        /// <summary>Combines the values in order with <paramref name="aggrFunc"/>. Returns None if any item read is None, or if <paramref name="aggrFunc"/> returns None.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="values">The options.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// Throws <see cref="System.ArgumentException"/> if there are no items.
        /// <code>
        /// [Some 5, Some 2, Some 3] ── ReduceUntilAsync(async (a, b) =&gt; Some (a + b)) ──▶ Some 10
        /// [Some 5, None, Some 3]   ── ReduceUntilAsync(async (a, b) =&gt; Some (a + b)) ──▶ None      one None makes it None
        /// [Some 5, Some 2, Some 3] ── ReduceUntilAsync(async (a, b) =&gt; None)         ──▶ None      aggrFunc gave None
        /// []                       ── ReduceUntilAsync(async (a, b) =&gt; Some (a + b)) ──▶ throws ArgumentException
        /// </code>
        /// </remarks>
        public static async Task<Option<T>> ReduceUntilAsync<T>(this IEnumerable<Option<T>> values,
            Func<T, T, Task<Option<T>>> aggrFunc)
        {
            using (var enumerator = values.ThrowIfDefault(nameof(values)).GetEnumerator())
            {
                return await InternalList.ReduceUntilInternalAsync(enumerator,
                    (acc, val) => AggrHelper.FuncUntilAsync(acc, val, aggrFunc))
                    .ConfigureAwait(false);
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
        /// seed Some 10, [Some 5, Some 2, Some 3] ── FoldAsync(async (a, b) =&gt; a + b) ──▶ Some 20
        /// seed Some 10, [Some 5, None, Some 3]   ── FoldAsync(async (a, b) =&gt; a + b) ──▶ None       one None makes it None
        /// seed None, [Some 5, Some 3]            ── FoldAsync(async (a, b) =&gt; a + b) ──▶ None
        /// seed Some 10, []                       ── FoldAsync(async (a, b) =&gt; a + b) ──▶ Some 10
        /// </code>
        /// </remarks>
        public static async Task<Option<TResult>> FoldAsync<TResult, T>(this IEnumerable<Option<T>> values, Option<TResult> seed,
            Func<TResult, T, Task<TResult>> aggrFunc)
        {
            using (var enumerator = values.ThrowIfDefault(nameof(values)).GetEnumerator())
            {
                return await InternalList.FoldInternalAsync(enumerator, seed,
                    (acc, val) => AggrHelper.FuncAsync(acc, val, aggrFunc))
                    .ConfigureAwait(false);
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
        /// seed Some 0, [Some 5, Some 2, Some 3] ── FoldUntilAsync(async (a, b) =&gt; Some (a + b)) ──▶ Some 10
        /// seed Some 0, [Some 5, Some 2, Some 3] ── FoldUntilAsync(cap at 9)                        ──▶ Some 7     stops when aggrFunc gives None (5 + 2 + 3 &gt; 9)
        /// seed Some 0, [Some 5, None, Some 3]   ── FoldUntilAsync(async (a, b) =&gt; Some (a + b)) ──▶ None       one None makes it None
        /// (cap at 9 = async (a, b) =&gt; a + b &lt;= 9 ? Some (a + b) : None)
        /// </code>
        /// </remarks>
        public static async Task<Option<TResult>> FoldUntilAsync<TResult, T>(this IEnumerable<Option<T>> values, Option<TResult> seed,
            Func<TResult, T, Task<Option<TResult>>> aggrFunc)
        {
            using (var enumerator = values.ThrowIfDefault(nameof(values)).GetEnumerator())
            {
                return await InternalList.FoldUntilInternalAsync(enumerator, seed,
                    (acc, val) => AggrHelper.FoldUntilStepAsync(acc, val, aggrFunc))
                    .ConfigureAwait(false);
            }
        }

        //TryReduceUntil on List<Option<T>>
        /// <summary>Combines the values in order with <paramref name="aggrFunc"/>. Returns None if any item is None, or if there are no items.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="values">The options.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// <code>
        /// [Some 5, Some 2, Some 3] ── TryReduceAsync(async (a, b) =&gt; a + b) ──▶ Some 10
        /// [Some 5, None, Some 3]   ── TryReduceAsync(async (a, b) =&gt; a + b) ──▶ None    one None makes it None
        /// []                       ── TryReduceAsync(async (a, b) =&gt; a + b) ──▶ None
        /// </code>
        /// </remarks>
        public static async Task<Option<T>> TryReduceAsync<T>(this IEnumerable<Option<T>> values,
            Func<T, T, Task<T>> aggrFunc)
        {
            using (var enumerator = values.ThrowIfDefault(nameof(values)).GetEnumerator())
            {
                return await InternalList.TryReduceInternalAsync(enumerator,
                    (acc, val) => AggrHelper.FuncAsync(acc, val, aggrFunc))
                    .Flatten().ConfigureAwait(false);
            }
        }

        //TryReduceUntil on List<Option<T>>
        /// <summary>Combines the values in order with <paramref name="aggrFunc"/>. Returns None if any item read is None, or if <paramref name="aggrFunc"/> returns None. Returns None if there are no items.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="values">The options.</param>
        /// <param name="aggrFunc">Combines the accumulated value with the next value.</param>
        /// <remarks>
        /// <code>
        /// [Some 5, Some 2, Some 3] ── TryReduceUntilAsync(async (a, b) =&gt; Some (a + b)) ──▶ Some 10
        /// [Some 5, None, Some 3]   ── TryReduceUntilAsync(async (a, b) =&gt; Some (a + b)) ──▶ None      one None makes it None
        /// [Some 5, Some 2, Some 3] ── TryReduceUntilAsync(async (a, b) =&gt; None)         ──▶ None      aggrFunc gave None
        /// []                       ── TryReduceUntilAsync(async (a, b) =&gt; Some (a + b)) ──▶ None
        /// </code>
        /// </remarks>
        public static async Task<Option<T>> TryReduceUntilAsync<T>(this IEnumerable<Option<T>> values,
            Func<T, T, Task<Option<T>>> aggrFunc)
        {
            using (var enumerator = values.ThrowIfDefault(nameof(values)).GetEnumerator())
            {
                return await InternalList.TryReduceUntilInternalAsync(enumerator,
                    (acc, val) => AggrHelper.FuncUntilAsync(acc, val, aggrFunc))
                    .Flatten().ConfigureAwait(false);
            }
        }


    }
}
