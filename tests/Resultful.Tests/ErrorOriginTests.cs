using System;
using System.Linq;
using System.Runtime.CompilerServices;
using NUnit.Framework;

namespace Resultful.Tests
{
    // Proposed decision 26: Error.Origin(), the stack where an error was created, recorded only while
    // Error.CaptureStackTraces is on. It travels with the leaf, so copies, Result chains, Validation and error unions
    // keep it, and it never takes part in equality, the hash code or ToString.
    [TestFixture]
    [NonParallelizable]
    public class ErrorOriginTests
    {
        sealed record NotFound(int Id) : Error($"item {Id} was not found");

        [SetUp]
        public void TurnOn() => Error.CaptureStackTraces = true;

        [TearDown]
        public void TurnOff() => Error.CaptureStackTraces = false;

        [Test]
        public void Off_records_no_stack()
        {
            Error.CaptureStackTraces = false;
            Assert.That(new NotFound(1).Origin(), Is.Null);
            Assert.That(Error.From("boom").Origin(), Is.Null);
        }

        [Test]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public void On_records_the_stack_where_the_leaf_was_created()
        {
            var origin = new NotFound(1).Origin();

            Assert.That(origin, Is.Not.Null);
            var frames = Frames(origin!.ToString());
            Assert.That(frames[0], Does.Contain("NotFound..ctor"), "the leaf's own constructor comes first");
            Assert.That(frames[1], Does.Contain(nameof(On_records_the_stack_where_the_leaf_was_created)));
            Assert.That(frames, Has.None.Contain("Resultful.Error..ctor"), "the base constructor is hidden");
        }

        [Test]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public void An_error_the_core_creates_starts_at_the_caller()
        {
            var fromMessage = Result.Fail<int>("boom");

            Assert.That(fromMessage.TryGetError(out var error), Is.True);
            var frames = Frames(error!.Origin()!.ToString());
            Assert.That(frames[0], Does.Contain(nameof(An_error_the_core_creates_starts_at_the_caller)), "Fail, From and MessageError are hidden");
        }

        [Test]
        public void Two_errors_that_differ_only_in_origin_are_equal()
        {
            var traced = new NotFound(1);
            Error.CaptureStackTraces = false;
            var plain = new NotFound(1);

            Assert.That(traced.Origin(), Is.Not.Null);
            Assert.That(plain.Origin(), Is.Null);
            Assert.That(traced, Is.EqualTo(plain));
            Assert.That(traced.GetHashCode(), Is.EqualTo(plain.GetHashCode()));
            Assert.That(traced.ToString(), Is.EqualTo(plain.ToString()));
        }

        [Test]
        public void A_copy_keeps_where_the_failure_started()
        {
            var error = new NotFound(1);

            Assert.That(error.WithContext("loading the basket").Origin(), Is.SameAs(error.Origin()));
            Assert.That((error with { Id = 2 }).Origin(), Is.SameAs(error.Origin()));
            Assert.That((error with { Cause = Error.From("db") }).Origin(), Is.SameAs(error.Origin()));
        }

        [Test]
        public void The_stack_travels_through_a_result_chain()
        {
            var error = new NotFound(1);
            var result = error.Fail<int>().Map(x => x + 1).Bind(x => x.Ok());

            Assert.That(result.TryGetError(out var held), Is.True);
            Assert.That(held!.Origin(), Is.SameAs(error.Origin()));
        }

        [Test]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public void A_validation_keeps_each_error_s_stack_and_its_wrapper_gets_its_own()
        {
            var first = new NotFound(1);
            var second = new NotFound(2);

            var result = Validation.Fail<int, NotFound>(new[] { first, second }).ToResult();

            Assert.That(result.TryGetError(out var error), Is.True);
            var failed = (ValidationFailed<NotFound>)error!;
            Assert.That(failed.Errors.Select(e => e.Origin()), Is.EqualTo(new[] { first.Origin(), second.Origin() }));
            Assert.That(failed.Origin(), Is.Not.Null.And.Not.SameAs(first.Origin()));
            Assert.That(Frames(failed.Origin()!.ToString()), Has.None.Contain("ValidationFailed`1..ctor"));
        }

        [Test]
        public void Turning_it_off_keeps_stacks_already_recorded()
        {
            var error = new NotFound(1);
            Error.CaptureStackTraces = false;

            Assert.That(error.Origin(), Is.Not.Null);
            Assert.That(new NotFound(2).Origin(), Is.Null);
        }

#if NET11_0_OR_GREATER
        sealed record Locked(int Id) : Error($"item {Id} is locked");

        union ItemError(NotFound, Locked);

        [Test]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public void An_error_union_carries_its_leaf_s_stack_with_no_wrapper()
        {
            ItemError union = new Locked(3);
            var result = union.Fail<int, ItemError>();

            Assert.That(result.TryGetError(out var held), Is.True);
            var leaf = (Error)held.Value!;
            Assert.That(Frames(leaf.Origin()!.ToString())[1], Does.Contain(nameof(An_error_union_carries_its_leaf_s_stack_with_no_wrapper)));
        }
#endif

        static readonly char[] LineBreaks = { '\r', '\n' };

        static string[] Frames(string trace) =>
            trace.Split(LineBreaks, StringSplitOptions.RemoveEmptyEntries).Select(l => l.Trim()).ToArray();
    }
}
