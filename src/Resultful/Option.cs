using System;
using System.Threading.Tasks;
using Resultful.Utils;
using OneOf.Types;
using OneOf;

namespace Resultful
{
    /// <summary>A <typeparamref name="T"/> value, or none.</summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <remarks>
    /// The zero value (<c>default</c>) holds <c>default(T)</c>; it is not <see cref="None"/>.
    /// <code>
    /// Some "SAVE10"   an option holding a value
    /// None            an option with no value
    /// default         Some default(T)    (not None)
    /// </code>
    /// </remarks>
    public struct Option<T>
    {
        //Private Members
        private OneOf<T, None> _value;

        //Constructors
        private Option(T value)
            => _value = value;

        private Option(None value)
            => _value = value;

        //Implicit Converters
        /// <summary>Converts a value to an option that has it.</summary>
        /// <param name="value">The value.</param>
        /// <remarks>
        /// A <c>null</c> value still gives an option with a value.
        /// <code>
        /// "SAVE10" ──▶ Some "SAVE10"
        /// null     ──▶ Some null    (not None)
        /// </code>
        /// </remarks>
        public static implicit operator Option<T>(T value)
            => new Option<T>(value);

        /// <summary>Converts None to an option with no value.</summary>
        /// <param name="value">The none value.</param>
        /// <remarks>
        /// <code>
        /// new None() ──▶ None
        /// </code>
        /// </remarks>
        public static implicit operator Option<T>(None value)
            => new Option<T>(value);

        //Builder
        /// <summary>An option with no value.</summary>
        /// <remarks>
        /// <code>
        /// Option&lt;string&gt;.None ──▶ None
        /// </code>
        /// </remarks>
        public static Option<T> None
            => new Option<T>(new None());

        //Local Methods
        /// <summary>Calls <paramref name="successfulFunc"/> with the value if there is one, or <paramref name="noneFunc"/> if the option is None.</summary>
        /// <param name="successfulFunc">Called with the value.</param>
        /// <param name="noneFunc">Called if the option is None.</param>
        /// <remarks>
        /// <code>
        /// Some "SAVE10" ── Switch(successfulFunc, noneFunc) ──▶ successfulFunc("SAVE10") runs    (noneFunc not called)
        /// None          ── Switch(successfulFunc, noneFunc) ──▶ noneFunc(None) runs              (successfulFunc not called)
        /// </code>
        /// </remarks>
        public void Switch(Action<T> successfulFunc, Action<None> noneFunc)
            => _value.Switch(successfulFunc.ThrowIfDefault(nameof(successfulFunc)), noneFunc.ThrowIfDefault(nameof(noneFunc)));

        /// <summary>Calls <paramref name="successfulFunc"/> with the value if there is one, or <paramref name="noneFunc"/> if the option is None, and returns what it returns.</summary>
        /// <typeparam name="TResult">The type both functions return.</typeparam>
        /// <param name="successfulFunc">Called with the value.</param>
        /// <param name="noneFunc">Called if the option is None.</param>
        /// <remarks>
        /// <code>
        /// Some "SAVE10" ── Match(successfulFunc, noneFunc) ──▶ successfulFunc("SAVE10")    (noneFunc not called)
        /// None          ── Match(successfulFunc, noneFunc) ──▶ noneFunc(None)              (successfulFunc not called)
        /// </code>
        /// </remarks>
        public TResult Match<TResult>(Func<T, TResult> successfulFunc, Func<None, TResult> noneFunc) =>
            _value.Match(successfulFunc.ThrowIfDefault(nameof(successfulFunc)), noneFunc.ThrowIfDefault(nameof(noneFunc)));

        /// <summary>Calls <paramref name="someFunc"/> with the value if there is one, or <paramref name="noneFunc"/> if the option is None, and returns a task that completes when the call's task does.</summary>
        /// <param name="someFunc">Called with the value.</param>
        /// <param name="noneFunc">Called if the option is None.</param>
        /// <remarks>
        /// <code>
        /// Some "SAVE10" ── SwitchAsync(someFunc, noneFunc) ──▶ await someFunc("SAVE10")    (noneFunc not called)
        /// None          ── SwitchAsync(someFunc, noneFunc) ──▶ await noneFunc(None)        (someFunc not called)
        /// </code>
        /// </remarks>
        public Task SwitchAsync(Func<T, Task> someFunc, Func<None, Task> noneFunc)
            => _value.Match(
                someFunc.ThrowIfDefault(nameof(someFunc)),
                noneFunc.ThrowIfDefault(nameof(noneFunc)));

        /// <summary>Calls <paramref name="someFunc"/> with the value if there is one, or <paramref name="noneFunc"/> if the option is None, and returns its task.</summary>
        /// <typeparam name="TResult">The type both functions return.</typeparam>
        /// <param name="someFunc">Called with the value.</param>
        /// <param name="noneFunc">Called if the option is None.</param>
        /// <remarks>
        /// <code>
        /// Some "SAVE10" ── MatchAsync(someFunc, noneFunc) ──▶ await someFunc("SAVE10")    (noneFunc not called)
        /// None          ── MatchAsync(someFunc, noneFunc) ──▶ await noneFunc(None)        (someFunc not called)
        /// </code>
        /// </remarks>
        public Task<TResult> MatchAsync<TResult>(Func<T, Task<TResult>> someFunc, Func<None, Task<TResult>> noneFunc)
            => _value.Match(
                someFunc.ThrowIfDefault(nameof(someFunc)),
                noneFunc.ThrowIfDefault(nameof(noneFunc)));

        /// <summary>Returns the option as a <c>OneOf</c>: <c>T0</c> is the value, <c>T1</c> is <c>None</c>.</summary>
        /// <remarks>
        /// <code>
        /// Some "SAVE10" ── ToOneOf() ──▶ T0 "SAVE10"
        /// None          ── ToOneOf() ──▶ T1 None
        /// </code>
        /// </remarks>
        public OneOf<T, None> ToOneOf() => _value;

        /// <summary>If the option has a value, returns what <paramref name="bindFunc"/> returns for it. None stays None and <paramref name="bindFunc"/> isn't called.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <param name="bindFunc">Returns the next option from the value.</param>
        /// <remarks>
        /// <code>
        /// Some "SAVE10" ── Bind(lookup) ──▶ Some 10
        /// Some "OLD5"   ── Bind(lookup) ──▶ None    (lookup found nothing)
        /// None          ── Bind(lookup) ──▶ None    (bindFunc not called)
        /// (lookup = code =&gt; code == "SAVE10" ? Some 10 : None)
        /// </code>
        /// </remarks>
        public Option<TResult> Bind<TResult>(Func<T, Option<TResult>> bindFunc)
            => Match(bindFunc.ThrowIfDefault(nameof(bindFunc)), none => none);

        /// <summary>If the option has a value, returns what <paramref name="bindFunc"/> returns for it. None stays None and <paramref name="bindFunc"/> isn't called.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <param name="bindFunc">Returns the next option from the value.</param>
        /// <remarks>
        /// <code>
        /// Some "SAVE10" ── BindAsync(lookup) ──▶ Some 10
        /// Some "OLD5"   ── BindAsync(lookup) ──▶ None    (lookup found nothing)
        /// None          ── BindAsync(lookup) ──▶ None    (bindFunc not called)
        /// (lookup = async code =&gt; code == "SAVE10" ? Some 10 : None)
        /// </code>
        /// </remarks>
        public Task<Option<TResult>> BindAsync<TResult>(Func<T, Task<Option<TResult>>> bindFunc)
            => Match(bindFunc.ThrowIfDefault(nameof(bindFunc)), none => Task.FromResult<Option<TResult>>(none));

        /// <summary>If the option has a value, returns an option with the value <paramref name="mapFunc"/> gives for it. None stays None.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <param name="mapFunc">Maps the value.</param>
        /// <remarks>
        /// <code>
        /// Some "SAVE10" ── Map(code =&gt; code.Length) ──▶ Some 6
        /// None          ── Map(code =&gt; code.Length) ──▶ None    (mapFunc not called)
        /// </code>
        /// </remarks>
        public Option<TResult> Map<TResult>(Func<T, TResult> mapFunc)
            => Match(value => mapFunc.ThrowIfDefault(nameof(mapFunc))(value).Some(), none => none);

        /// <summary>If the option has a value, returns an option with the value <paramref name="mapFunc"/> gives for it. None stays None.</summary>
        /// <typeparam name="TResult">The type of the new value.</typeparam>
        /// <param name="mapFunc">Maps the value.</param>
        /// <remarks>
        /// <code>
        /// Some "SAVE10" ── MapAsync(async code =&gt; code.Length) ──▶ Some 6
        /// None          ── MapAsync(async code =&gt; code.Length) ──▶ None    (mapFunc not called)
        /// </code>
        /// </remarks>
        public Task<Option<TResult>> MapAsync<TResult>(Func<T, Task<TResult>> mapFunc)
            => Match(
                async item2 => (await mapFunc.ThrowIfDefault(nameof(mapFunc))(item2).ConfigureAwait(false)).Some(),
                none => Task.FromResult<Option<TResult>>(none));

        /// <summary>Calls <paramref name="teeAction"/> with the value if there is one, and returns the option unchanged.</summary>
        /// <param name="teeAction">Called with the value.</param>
        /// <remarks>
        /// <code>
        /// Some "SAVE10" ── Tee(log) ──▶ Some "SAVE10"    (log("SAVE10") runs)
        /// None          ── Tee(log) ──▶ None             (log not called)
        /// </code>
        /// </remarks>
        public Option<T> Tee(Action<T> teeAction)
            => Map(value =>
            {
                teeAction.ThrowIfDefault(nameof(teeAction))(value);
                return value;
            });

        /// <summary>Calls <paramref name="asyncFunc"/> with the value if there is one, awaits it, and returns the option unchanged.</summary>
        /// <param name="asyncFunc">Called with the value.</param>
        /// <remarks>
        /// <code>
        /// Some "SAVE10" ── TeeAsync(log) ──▶ Some "SAVE10"    (await log("SAVE10"))
        /// None          ── TeeAsync(log) ──▶ None             (log not called)
        /// </code>
        /// </remarks>
        public Task<Option<T>> TeeAsync(Func<T, Task> asyncFunc)
            => MapAsync(async x =>
            {
                await asyncFunc.ThrowIfDefault(nameof(asyncFunc))(x).ConfigureAwait(false);
                return x;
            });

        /// <summary>If the option has a value, returns what <paramref name="foldFunc"/> returns for <paramref name="seed"/> and the value. Otherwise returns <paramref name="seed"/>.</summary>
        /// <typeparam name="TResult">The type of the accumulated value.</typeparam>
        /// <param name="seed">The starting value.</param>
        /// <param name="foldFunc">Combines the seed with the value.</param>
        /// <remarks>
        /// <code>
        /// Some 5 ── Fold(10, (acc, x) =&gt; acc + x) ──▶ 15
        /// None   ── Fold(10, (acc, x) =&gt; acc + x) ──▶ 10    (foldFunc not called)
        /// </code>
        /// </remarks>
        public TResult Fold<TResult>(TResult seed, Func<TResult, T, TResult> foldFunc)
            => Match(
                item => foldFunc.ThrowIfDefault(nameof(foldFunc))(seed, item),
                _ => seed);

        /// <summary>If the option has a value, returns what <paramref name="foldFunc"/> returns for <paramref name="seed"/> and the value. Otherwise returns <paramref name="seed"/>.</summary>
        /// <typeparam name="TResult">The type of the accumulated value.</typeparam>
        /// <param name="seed">The starting value.</param>
        /// <param name="foldFunc">Combines the seed with the value.</param>
        /// <remarks>
        /// <code>
        /// Some 5 ── FoldAsync(10, async (acc, x) =&gt; acc + x) ──▶ 15
        /// None   ── FoldAsync(10, async (acc, x) =&gt; acc + x) ──▶ 10    (foldFunc not called)
        /// </code>
        /// </remarks>
        public Task<TResult> FoldAsync<TResult>(TResult seed, Func<TResult, T, Task<TResult>> foldFunc)
            => Match(
                item => foldFunc.ThrowIfDefault(nameof(foldFunc))(seed, item),
                _ => Task.FromResult(seed));

        /// <summary>If the option has a value, returns what <paramref name="foldFunc"/> returns for <paramref name="seed"/> and the value. Otherwise returns <paramref name="seed"/> as an option with a value.</summary>
        /// <typeparam name="TResult">The type of the accumulated value.</typeparam>
        /// <param name="seed">The starting value.</param>
        /// <param name="foldFunc">Combines the seed with the value.</param>
        /// <remarks>
        /// <code>
        /// Some 5 ── FoldUntil(10, (acc, x) =&gt; Some (acc + x)) ──▶ Some 15
        /// Some 5 ── FoldUntil(10, (acc, x) =&gt; None)           ──▶ None
        /// None   ── FoldUntil(10, (acc, x) =&gt; Some (acc + x)) ──▶ Some 10    (foldFunc not called)
        /// </code>
        /// </remarks>
        public Option<TResult> FoldUntil<TResult>(TResult seed, Func<TResult, T, Option<TResult>> foldFunc)
            => Match(
                item => foldFunc.ThrowIfDefault(nameof(foldFunc))(seed, item),
                _ => seed.Some());

        /// <summary>If the option has a value, returns what <paramref name="foldFunc"/> returns for <paramref name="seed"/> and the value. Otherwise returns <paramref name="seed"/> as an option with a value.</summary>
        /// <typeparam name="TResult">The type of the accumulated value.</typeparam>
        /// <param name="seed">The starting value.</param>
        /// <param name="foldFunc">Combines the seed with the value.</param>
        /// <remarks>
        /// <code>
        /// Some 5 ── FoldUntilAsync(10, async (acc, x) =&gt; Some (acc + x)) ──▶ Some 15
        /// Some 5 ── FoldUntilAsync(10, async (acc, x) =&gt; None)           ──▶ None
        /// None   ── FoldUntilAsync(10, async (acc, x) =&gt; Some (acc + x)) ──▶ Some 10    (foldFunc not called)
        /// </code>
        /// </remarks>
        public Task<Option<TResult>> FoldUntilAsync<TResult>(TResult seed, Func<TResult, T, Task<Option<TResult>>> foldFunc)
            => Match(
                item => foldFunc.ThrowIfDefault(nameof(foldFunc))(seed, item),
                _ => Task.FromResult<Option<TResult>>(seed));


        /// <summary>Returns the option if it has a value, otherwise what <paramref name="otherFunc"/> returns.</summary>
        /// <param name="otherFunc">Called only if the option is None.</param>
        /// <remarks>
        /// <code>
        /// Some "SAVE10" ── Or(() =&gt; Some "WELCOME") ──▶ Some "SAVE10"    (otherFunc not called)
        /// None          ── Or(() =&gt; Some "WELCOME") ──▶ Some "WELCOME"
        /// </code>
        /// </remarks>
        public Option<T> Or(Func<Option<T>> otherFunc)
            => Match(x => x, _ => otherFunc.ThrowIfDefault(nameof(otherFunc))());

        /// <summary>Returns the value if there is one, otherwise what <paramref name="otherFunc"/> returns.</summary>
        /// <param name="otherFunc">Called only if the option is None.</param>
        /// <remarks>
        /// <code>
        /// Some "SAVE10" ── Or(() =&gt; "WELCOME") ──▶ "SAVE10"    (otherFunc not called)
        /// None          ── Or(() =&gt; "WELCOME") ──▶ "WELCOME"
        /// </code>
        /// </remarks>
        public T Or(Func<T> otherFunc)
            => Match(x => x, _ => otherFunc.ThrowIfDefault(nameof(otherFunc))());

        /// <summary>Returns the option if it has a value, otherwise <paramref name="other"/>.</summary>
        /// <param name="other">Used if the option is None.</param>
        /// <remarks>
        /// <code>
        /// Some "SAVE10" ── Or(Some "WELCOME") ──▶ Some "SAVE10"
        /// None          ── Or(Some "WELCOME") ──▶ Some "WELCOME"
        /// </code>
        /// </remarks>
        public Option<T> Or(Option<T> other)
            => Match(x => x, _ => other);

        /// <summary>Returns the value if there is one, otherwise <paramref name="otherValue"/>.</summary>
        /// <param name="otherValue">Used if the option is None.</param>
        /// <remarks>
        /// <code>
        /// Some "SAVE10" ── Or("WELCOME") ──▶ "SAVE10"
        /// None          ── Or("WELCOME") ──▶ "WELCOME"
        /// </code>
        /// </remarks>
        public T Or(T otherValue)
            => Match(x => x, _ => otherValue);

        /// <summary>Returns the option if it has a value, otherwise what <paramref name="otherFunc"/> returns.</summary>
        /// <param name="otherFunc">Called only if the option is None.</param>
        /// <remarks>
        /// <code>
        /// Some "SAVE10" ── OrAsync(async () =&gt; Some "WELCOME") ──▶ Some "SAVE10"    (otherFunc not called)
        /// None          ── OrAsync(async () =&gt; Some "WELCOME") ──▶ Some "WELCOME"
        /// </code>
        /// </remarks>
        public Task<Option<T>> OrAsync(Func<Task<Option<T>>> otherFunc)
            => Match(
                x => Task.FromResult<Option<T>>(x),
                _ => otherFunc.ThrowIfDefault(nameof(otherFunc))());

        /// <summary>Returns the value if there is one, otherwise what <paramref name="other"/> returns.</summary>
        /// <param name="other">Called only if the option is None.</param>
        /// <remarks>
        /// <code>
        /// Some "SAVE10" ── OrAsync(async () =&gt; "WELCOME") ──▶ "SAVE10"    (other not called)
        /// None          ── OrAsync(async () =&gt; "WELCOME") ──▶ "WELCOME"
        /// </code>
        /// </remarks>
        public Task<T> OrAsync(Func<Task<T>> other)
            => Match(
                Task.FromResult,
                _ => other.ThrowIfDefault(nameof(other))());

        /// <summary>Returns a completed task holding the option if it has a value, otherwise <paramref name="other"/> itself.</summary>
        /// <param name="other">Returned as it is if the option is None. It is never awaited here, and it runs either way.</param>
        /// <remarks>
        /// <code>
        /// Some "SAVE10" ── OrAsync(task of Some "WELCOME") ──▶ Some "SAVE10"     (the task already runs; not awaited)
        /// None          ── OrAsync(task of Some "WELCOME") ──▶ Some "WELCOME"    (that same task is returned)
        /// </code>
        /// </remarks>
        public Task<Option<T>> OrAsync(Task<Option<T>> other)
            => Match(
                x => Task.FromResult<Option<T>>(x),
                _ => other);

        /// <summary>Returns a completed task holding the value if there is one, otherwise <paramref name="otherValue"/> itself.</summary>
        /// <param name="otherValue">Returned as it is if the option is None. It is never awaited here, and it runs either way.</param>
        /// <remarks>
        /// <code>
        /// Some "SAVE10" ── OrAsync(task of "WELCOME") ──▶ "SAVE10"     (the task already runs; not awaited)
        /// None          ── OrAsync(task of "WELCOME") ──▶ "WELCOME"    (that same task is returned)
        /// </code>
        /// </remarks>
        public Task<T> OrAsync(Task<T> otherValue)
            => Match(
                Task.FromResult,
                _ => otherValue);

        /// <summary>If the option has a value, casts it to <typeparamref name="TCast"/>. None stays None.</summary>
        /// <typeparam name="TCast">The type to cast the value to.</typeparam>
        /// <remarks>
        /// Throws <see cref="System.InvalidCastException"/> if the value isn't a <typeparamref name="TCast"/>.
        /// <code>
        /// Some "SAVE10" ── Cast() ──▶ Some (TCast)"SAVE10"    (throws if the value isn't a TCast)
        /// None          ── Cast() ──▶ None
        /// </code>
        /// </remarks>
        public Option<TCast> Cast<TCast>() => Map(x => (TCast)(object)x!);

    }
}
