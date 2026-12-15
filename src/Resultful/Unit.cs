namespace Resultful
{
    /// <summary>A type with a single value, <see cref="Value"/>. It is the success value of <c>VoidResult</c> and <c>VoidResult&lt;TError&gt;</c>.</summary>
    /// <remarks>
    /// <code>
    /// Ok    a success whose value is Unit.Value
    /// </code>
    /// </remarks>
    public class Unit
    {
        /// <summary>The single <see cref="Unit"/> value.</summary>
        /// <remarks>
        /// <code>
        /// VoidResult x = Unit.Value    gives Ok
        /// </code>
        /// </remarks>
        public static Unit Value { get; } = new Unit();

        private Unit()
        {
        }
    }
}
