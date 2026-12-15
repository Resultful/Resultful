using Xunit;

namespace Resultful.Consumption;

/// <summary>
/// Pins what each public member does with <c>null</c>, where its nullable annotation depends on it (the 0.2 nullable
/// audit). A failure needs its errors, so every <c>Fail</c> overload and the <c>string[]</c> and <c>List</c>
/// conversions to <c>VoidResult</c> reject a <c>null</c> list. The <c>Unit</c> conversions give a success for
/// <c>null</c>, which is why they are annotated <c>?</c>.
/// </summary>
public sealed class NullabilityTests
{
    [Fact]
    public void Fail_rejects_a_null_error_list()
    {
        Assert.Equal(
            ["errors", "errors", "errors", "errors", "errors", "value", "errors", "value", "value"],
            new Func<object>[]
            {
                () => Result.Fail<int>((string[])null!),
                () => Result.Fail<int>((IEnumerable<string>)null!),
                () => Result.Fail<int, TestError>((IEnumerable<TestError>)null!),
                () => Result.Fail<int, TestError>(null!),
                () => Result.Fail<TestError>((TestError[])null!),
                () => Result.Fail((IEnumerable<string>)null!),
                () => Result.Fail(null!),
                () => { VoidResult converted = (string[])null!; return converted; },
                () => { VoidResult converted = (List<string>)null!; return converted; },
            }.Select(make => Assert.Throws<ArgumentNullException>(make).ParamName));
    }

    [Fact]
    public void Conversions_annotated_nullable_handle_null()
    {
        // The Unit conversions ignore the Unit they are given, so null gives a success holding Unit.Value.
        VoidResult fromNullUnit = (Unit?)null;
        Assert.Same(Unit.Value, fromNullUnit.Match(u => u, _ => null!));
        VoidResult<TestError> fromNullUnitTyped = (Unit?)null;
        Assert.Same(Unit.Value, fromNullUnitTyped.Match(u => u, _ => null!));

        // ToOption makes None from null and an option with the value from anything else.
        static string Show<T>(Option<T> option) => option.Match(v => $"some:{v}", _ => "none");
        Assert.Equal(("none", "some:x", "some:0"), (Show(((string?)null).ToOption()), Show("x".ToOption()), Show(0.ToOption())));
    }

    // The Task extensions check the task itself before awaiting it.
    [Fact]
    public Task Task_extensions_reject_a_null_task() =>
        Assert.ThrowsAsync<ArgumentNullException>(() => ((Task<int>)null!).Some());
}
