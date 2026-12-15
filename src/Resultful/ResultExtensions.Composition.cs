using System;
using Resultful.Utils;

namespace Resultful
{
    // Sequential composition: run a chain of steps where each step only runs if everything before it succeeded.
    // The first failure is returned unchanged (including any errors it already accumulated); later steps never run.
    public static partial class Result
    {
        //Sequence: start a chain of VoidResult steps
        /// <summary>Runs <paramref name="steps"/> in order, starting from a success, and stops at the first failure, which is returned unchanged. Later steps don't run.</summary>
        /// <param name="steps">The steps to run.</param>
        /// <remarks>
        /// Throws <see cref="System.ArgumentNullException"/> if <paramref name="steps"/> or any step is <c>null</c>, before any step runs.
        /// <code>
        /// Sequence(reserve, charge, ship)  ──▶ Ok
        /// Sequence(reserve, decline, ship) ──▶ Fail ["declined"]    (ship not called)
        /// (reserve = () =&gt; Ok)
        /// (charge = () =&gt; Ok)
        /// (ship = () =&gt; Ok)
        /// </code>
        /// </remarks>
        public static VoidResult Sequence(params Func<VoidResult>[] steps)
            => Ok().Then(steps);

        /// <summary>Runs <paramref name="steps"/> in order, starting from a success, and stops at the first failure, which is returned unchanged. Later steps don't run.</summary>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="steps">The steps to run.</param>
        /// <remarks>
        /// Throws <see cref="System.ArgumentNullException"/> if <paramref name="steps"/> or any step is <c>null</c>, before any step runs.
        /// <code>
        /// Sequence(reserve, charge, ship)  ──▶ Ok
        /// Sequence(reserve, decline, ship) ──▶ Fail "declined"    (ship not called)
        /// (reserve = () =&gt; Ok)
        /// (charge = () =&gt; Ok)
        /// (ship = () =&gt; Ok)
        /// </code>
        /// </remarks>
        public static VoidResult<TError> Sequence<TError>(params Func<VoidResult<TError>>[] steps)
            => Ok<TError>().Then(steps);

        //Then on VoidResult
        /// <summary>Runs <paramref name="steps"/> in order while the result is a success, and stops at the first failure, which is returned unchanged. Later steps don't run.</summary>
        /// <param name="value">The result.</param>
        /// <param name="steps">The steps to run.</param>
        /// <remarks>
        /// Throws <see cref="System.ArgumentNullException"/> if <paramref name="steps"/> or any step is <c>null</c>, before any step runs.
        /// <code>
        /// Ok                ── Then(reserve, charge, ship)  ──▶ Ok                   when every step gives Ok
        /// Ok                ── Then(reserve, decline, ship) ──▶ Fail ["declined"]    (ship not called)
        /// Fail ["sold out"] ── Then(reserve, charge, ship)  ──▶ Fail ["sold out"]    (steps not called)
        /// (reserve = () =&gt; Ok)
        /// (charge = () =&gt; Ok)
        /// (ship = () =&gt; Ok)
        /// </code>
        /// </remarks>
        public static VoidResult Then(this VoidResult value, params Func<VoidResult>[] steps)
        {
            foreach (var step in Steps(steps))
            {
                value = value.Bind(_ => step());
            }
            return value;
        }

        /// <summary>On success, returns the result <paramref name="next"/> gives. A failure keeps the errors and <paramref name="next"/> isn't called.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The result.</param>
        /// <param name="next">Gives the next result.</param>
        /// <remarks>
        /// Throws <see cref="System.ArgumentNullException"/> if <paramref name="next"/> is <c>null</c>, even on a failure.
        /// <code>
        /// Ok                ── Then(() =&gt; Ok 3)              ──▶ Ok 3
        /// Ok                ── Then(() =&gt; Fail ["declined"]) ──▶ Fail ["declined"]
        /// Fail ["sold out"] ── Then(() =&gt; Ok 3)              ──▶ Fail ["sold out"]    (next not called)
        /// </code>
        /// </remarks>
        public static Result<T> Then<T>(this VoidResult value, Func<Result<T>> next)
        {
            next.ThrowIfDefault(nameof(next));
            return value.BindValue(_ => next());
        }

        //Then on VoidResult<TError>
        /// <summary>Runs <paramref name="steps"/> in order while the result is a success, and stops at the first failure, which is returned unchanged. Later steps don't run.</summary>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The result.</param>
        /// <param name="steps">The steps to run.</param>
        /// <remarks>
        /// Throws <see cref="System.ArgumentNullException"/> if <paramref name="steps"/> or any step is <c>null</c>, before any step runs.
        /// <code>
        /// Ok              ── Then(reserve, charge, ship)  ──▶ Ok                 when every step gives Ok
        /// Ok              ── Then(reserve, decline, ship) ──▶ Fail "declined"    (ship not called)
        /// Fail "sold out" ── Then(reserve, charge, ship)  ──▶ Fail "sold out"    (steps not called)
        /// (reserve = () =&gt; Ok)
        /// (charge = () =&gt; Ok)
        /// (ship = () =&gt; Ok)
        /// </code>
        /// </remarks>
        public static VoidResult<TError> Then<TError>(this VoidResult<TError> value, params Func<VoidResult<TError>>[] steps)
        {
            foreach (var step in Steps(steps))
            {
                value = value.Bind(_ => step());
            }
            return value;
        }

        /// <summary>On success, returns the result <paramref name="next"/> gives. A failure keeps the error and <paramref name="next"/> isn't called.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The result.</param>
        /// <param name="next">Gives the next result.</param>
        /// <remarks>
        /// Throws <see cref="System.ArgumentNullException"/> if <paramref name="next"/> is <c>null</c>, even on a failure.
        /// <code>
        /// Ok              ── Then(() =&gt; Ok 3)            ──▶ Ok 3
        /// Ok              ── Then(() =&gt; Fail "declined") ──▶ Fail "declined"
        /// Fail "sold out" ── Then(() =&gt; Ok 3)            ──▶ Fail "sold out"    (next not called)
        /// </code>
        /// </remarks>
        public static Result<T, TError> Then<T, TError>(this VoidResult<TError> value, Func<Result<T, TError>> next)
        {
            next.ThrowIfDefault(nameof(next));
            return value.BindValue(_ => next());
        }

        //Then on Result<T>: steps that transform the value without changing its type
        /// <summary>Passes the value through <paramref name="steps"/> in order while the result is a success, and stops at the first failure, which is returned unchanged. Later steps don't run.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The result.</param>
        /// <param name="steps">The steps to run.</param>
        /// <remarks>
        /// Throws <see cref="System.ArgumentNullException"/> if <paramref name="steps"/> or any step is <c>null</c>, before any step runs.
        /// <code>
        /// Ok 2              ── Then(x =&gt; Ok (x * 10), x =&gt; Ok (x + 1))       ──▶ Ok 21
        /// Ok 2              ── Then(x =&gt; Fail ["declined"], x =&gt; Ok (x + 1)) ──▶ Fail ["declined"]    (second step not called)
        /// Fail ["sold out"] ── Then(x =&gt; Ok (x * 10), x =&gt; Ok (x + 1))       ──▶ Fail ["sold out"]    (steps not called)
        /// </code>
        /// </remarks>
        public static Result<T> Then<T>(this Result<T> value, params Func<T, Result<T>>[] steps)
        {
            foreach (var step in Steps(steps))
            {
                value = value.Bind(step);
            }
            return value;
        }

        //Then on Result<T, TError>
        /// <summary>Passes the value through <paramref name="steps"/> in order while the result is a success, and stops at the first failure, which is returned unchanged. Later steps don't run.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The result.</param>
        /// <param name="steps">The steps to run.</param>
        /// <remarks>
        /// Throws <see cref="System.ArgumentNullException"/> if <paramref name="steps"/> or any step is <c>null</c>, before any step runs.
        /// <code>
        /// Ok 2            ── Then(x =&gt; Ok (x * 10), x =&gt; Ok (x + 1))     ──▶ Ok 21
        /// Ok 2            ── Then(x =&gt; Fail "declined", x =&gt; Ok (x + 1)) ──▶ Fail "declined"    (second step not called)
        /// Fail "sold out" ── Then(x =&gt; Ok (x * 10), x =&gt; Ok (x + 1))     ──▶ Fail "sold out"    (steps not called)
        /// </code>
        /// </remarks>
        public static Result<T, TError> Then<T, TError>(this Result<T, TError> value, params Func<T, Result<T, TError>>[] steps)
        {
            foreach (var step in Steps(steps))
            {
                value = value.Bind(step);
            }
            return value;
        }

        //Check on Result<T>: steps that can fail but keep the value
        /// <summary>Runs <paramref name="checks"/> in order on the value while the result is a success. A check that fails stops the chain and its errors become the result; otherwise the value is kept. Later checks don't run.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="value">The result.</param>
        /// <param name="checks">The checks to run on the value.</param>
        /// <remarks>
        /// Throws <see cref="System.ArgumentNullException"/> if <paramref name="checks"/> or any check is <c>null</c>, before any check runs.
        /// <code>
        /// Ok 3              ── Check(inStock, underLimit) ──▶ Ok 3                 both checks gave Ok; value kept
        /// Ok 3              ── Check(soldOut, underLimit) ──▶ Fail ["sold out"]    (underLimit not called)
        /// Fail ["declined"] ── Check(inStock, underLimit) ──▶ Fail ["declined"]    (checks not called)
        /// (inStock = quantity =&gt; Ok)
        /// (underLimit = quantity =&gt; Ok)
        /// (soldOut = quantity =&gt; Fail ["sold out"])
        /// </code>
        /// </remarks>
        public static Result<T> Check<T>(this Result<T> value, params Func<T, VoidResult>[] checks)
        {
            foreach (var check in Steps(checks, nameof(checks)))
            {
                value = value.Bind(item => check(item).Map(item));
            }
            return value;
        }

        //Check on Result<T, TError>
        /// <summary>Runs <paramref name="checks"/> in order on the value while the result is a success. A check that fails stops the chain and its errors become the result; otherwise the value is kept. Later checks don't run.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TError">The type of the error.</typeparam>
        /// <param name="value">The result.</param>
        /// <param name="checks">The checks to run on the value.</param>
        /// <remarks>
        /// Throws <see cref="System.ArgumentNullException"/> if <paramref name="checks"/> or any check is <c>null</c>, before any check runs.
        /// <code>
        /// Ok 3            ── Check(inStock, underLimit) ──▶ Ok 3               both checks gave Ok; value kept
        /// Ok 3            ── Check(soldOut, underLimit) ──▶ Fail "sold out"    (underLimit not called)
        /// Fail "declined" ── Check(inStock, underLimit) ──▶ Fail "declined"    (checks not called)
        /// (inStock = quantity =&gt; Ok)
        /// (underLimit = quantity =&gt; Ok)
        /// (soldOut = quantity =&gt; Fail "sold out")
        /// </code>
        /// </remarks>
        public static Result<T, TError> Check<T, TError>(this Result<T, TError> value, params Func<T, VoidResult<TError>>[] checks)
        {
            foreach (var check in Steps(checks, nameof(checks)))
            {
                value = value.Bind(item => check(item).Map(item));
            }
            return value;
        }

        // Validates the whole array up front so a null step fails fast, whatever the runtime outcome.
        private static TStep[] Steps<TStep>(TStep[] steps, string argName = "steps") where TStep : class
        {
            steps.ThrowIfDefault(argName);
            foreach (var step in steps)
            {
                step.ThrowIfDefault(argName);
            }
            return steps;
        }
    }
}
