namespace Resultful
{
    /// <summary>A value that can be combined with a <typeparamref name="T"/> to give a <typeparamref name="TResult"/>.</summary>
    /// <typeparam name="T">The type of the value it combines with.</typeparam>
    /// <typeparam name="TResult">The type of the combined value.</typeparam>
    /// <remarks>
    /// The <c>Plus</c>, <c>Reduce</c> and <c>Fold</c> overloads without a merge or combine function use it.
    /// <code>
    /// (Fail e1, Fail e2) ── Plus()   ──▶ Fail e1.Plus(e2)        when TError is an IPlus
    /// [Ok a, Ok b, Ok c] ── Reduce() ──▶ Ok a.Plus(b).Plus(c)    when T is an IPlus
    /// </code>
    /// </remarks>
    public interface IPlus<in T, out TResult>
    {
        /// <summary>Combines this value with <paramref name="item"/>.</summary>
        /// <param name="item">The value to combine with.</param>
        /// <returns>The combined value.</returns>
        /// <remarks>
        /// <code>
        /// new Money(5) ── Plus(new Money(2)) ──▶ Money(7)
        /// </code>
        /// </remarks>
        TResult Plus(T item);
    }
}
