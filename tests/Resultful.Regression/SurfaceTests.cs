using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using Resultful.Examples;

namespace Resultful.Regression;

/// <summary>
/// The part of 0.2's public surface the examples must show, by member name rather than overload: one realistic use
/// of each is enough. Taking a member off the list is the decision to stop showing it (a deprecation, say); a member
/// an example stops calling fails here. Members are named by what they are called on, so an extension on
/// Task&lt;Result&lt;T&gt;&gt; is <c>Task&lt;Result&lt;T&gt;&gt;.Map</c>. Consumption covers the whole surface.
/// </summary>
public sealed class SurfaceTests
{
    public static readonly IReadOnlyList<string> Shown =
    [
        // Both result types.
        .. Both("Result<T>", "Result<T, TError>",
            "Bind", "Map", "MapError", "Match", "Tee", "TeeError", "ReturnOrFail", "ReturnOrValue", "DiscardError", "DiscardValue",
            "BindAsync", "MapAsync", "MatchAsync", "Check", "CheckAsync", "Then", "Plus"),
        "Result.Ok", "Result.Fail",

        // VoidResult, both kinds, and running steps in order.
        .. Both("VoidResult", "VoidResult<TError>", "Bind", "BindValue", "Map", "MapError", "Match", "Then", "ThenAsync", "Plus"),
        "Result.Sequence", "Result.SequenceAsync",
        "IEnumerable<VoidResult>.Reduce", "Result.ReduceUntil",

        // Results over a basket.
        .. Both("IEnumerable<Result<T>>", "IEnumerable<Result<T, TError>>", "Unroll", "UnrollUntil", "Fold", "FoldUntil", "Reduce"),

        // Options.
        "Option<T>.None", "Option<T>.Map", "Option<T>.Bind", "Option<T>.Or", "Option<T>.Match", "Option<T>.Fold",
        "T.Some", "T.ToOption", "Option<T>.Plus", "IEnumerable<Option<T>>.Unroll", "IEnumerable<Option<T>>.Values",

        // Async pipelines on a Task<Result>.
        .. Both("Task<Result<T>>", "Task<Result<T, TError>>", "Map", "Bind", "Check", "Tee", "TeeAsync", "TeeErrorAsync", "Match"),

        // Query syntax.
        .. Both("Result<T>", "Result<T, TError>", "Select", "SelectMany"), "Option<T>.Select", "Option<T>.SelectMany",
    ];

    [Fact]
    public void Every_listed_member_is_called_by_an_example()
    {
        var called = Called(typeof(SurfaceTests).Assembly).Concat(Called(typeof(ShopApp).Assembly)).ToHashSet(StringComparer.Ordinal);
        var missing = Shown.Where(m => !called.Contains(m)).ToList();
        Assert.True(missing.Count == 0, $"No example calls {string.Join(", ", missing)}");
    }

    private static IEnumerable<string> Both(string open, string closed, params string[] members) =>
        members.SelectMany(m => new[] { $"{open}.{m}", $"{closed}.{m}" });

    // Every Resultful member the assembly's IL calls, loads or constructs, lambdas and async state machines included.
    private static IEnumerable<string> Called(Assembly assembly)
    {
        var resultful = typeof(Result).Assembly;
        const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        foreach (var type in assembly.GetTypes())
        {
            foreach (var method in type.GetMethods(all).Cast<MethodBase>().Concat(type.GetConstructors(all)))
            {
                var il = method.GetMethodBody()?.GetILAsByteArray();
                if (il is null)
                    continue;

                foreach (var token in MethodTokens(il))
                {
                    var target = method.Module.ResolveMethod(token, type.IsGenericType ? type.GetGenericArguments() : null, method.IsGenericMethod ? method.GetGenericArguments() : null);
                    if (target?.DeclaringType?.Assembly == resultful)
                        yield return Name(target);
                }
            }
        }
    }

    private static string Name(MethodBase method)
    {
        var name = method.Name.StartsWith("get_", StringComparison.Ordinal) ? method.Name[4..] : method.Name;
        if (method is MethodInfo info && info.IsDefined(typeof(ExtensionAttribute)))
        {
            var definition = info.IsGenericMethod ? info.GetGenericMethodDefinition() : info;
            return $"{Display(definition.GetParameters()[0].ParameterType)}.{name}";
        }

        var declaring = method.DeclaringType!;
        return $"{Display(declaring.IsGenericType ? declaring.GetGenericTypeDefinition() : declaring)}.{name}";
    }

    // A type as it reads in the docs: a generic argument takes the name of the type's own parameter, so an extension
    // declared on Result<TLeft> or Result<TSource> is on Result<T>.
    private static string Display(Type type)
    {
        if (!type.IsGenericType)
            return type.Name;

        var parameters = type.GetGenericTypeDefinition().GetGenericArguments();
        var args = type.GetGenericArguments().Select((a, i) => a.IsGenericParameter ? parameters[i].Name : Display(a));
        return $"{type.Name[..type.Name.IndexOf('`', StringComparison.Ordinal)]}<{string.Join(", ", args)}>";
    }

    // The metadata tokens of every call, callvirt, newobj, ldftn and ldvirtftn in a method body.
    private static IEnumerable<int> MethodTokens(byte[] il)
    {
        for (var i = 0; i < il.Length;)
        {
            var code = il[i] == 0xFE ? TwoByte[il[i + 1]] : OneByte[il[i]];
            i += code.Size;
            if (code.OperandType == OperandType.InlineMethod)
                yield return BitConverter.ToInt32(il, i);

            i += code.OperandType switch
            {
                OperandType.InlineNone => 0,
                OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
                OperandType.InlineVar => 2,
                OperandType.InlineI8 or OperandType.InlineR => 8,
                OperandType.InlineSwitch => 4 + (4 * BitConverter.ToInt32(il, i)),
                _ => 4,
            };
        }
    }

    private static readonly OpCode[] OneByte = Table(1);
    private static readonly OpCode[] TwoByte = Table(2);

    private static OpCode[] Table(int size)
    {
        var table = new OpCode[0x100];
        foreach (var code in typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static).Select(f => (OpCode)f.GetValue(null)!).Where(c => c.Size == size))
            table[code.Value & 0xFF] = code;
        return table;
    }
}
