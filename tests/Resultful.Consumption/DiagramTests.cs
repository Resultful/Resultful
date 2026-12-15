using System.Collections;
using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using OneOf;
using OneOf.Types;
using Xunit;

namespace Resultful.Consumption;

/// <summary>
/// Runs every diagram line in the XML docs of Resultful as a test. A line is <c>input ── Call(args) ──▶ expected</c>
/// (<c>Call(args) ──▶ expected</c> for a static member, <c>input ──▶ expected</c> for a conversion), with an optional
/// note after four or more spaces; a <c>(x not called)</c> note is checked. The expected side is a value,
/// <c>throws XException</c>, <c>throws f(…)</c>, <c>f(…) runs</c> or <c>await f(…)</c>. Each line is bound to the member
/// its doc comment belongs to, typed from that member's signature, and run through reflection, with lambdas built as
/// System.Linq.Expressions delegates.
/// <para>
/// A name in a diagram is a stand-in: a function that records its calls and gives a value that names the call, so the
/// expected side can write the same call (<c>Ok f(1)</c>, <c>log("sold out") runs</c>). The stand-ins are the documented
/// member's parameter names (<c>mapFunc</c>, <c>errorFunc</c>, …), the names a <c>(name = lambda)</c> line in the block
/// defines (<c>(reserve = () =&gt; Ok)</c>), and this prelude:
/// </para>
/// <list type="bullet">
/// <item><c>f</c>, <c>g</c>: pure functions; <c>f(x)</c> gives the value written <c>f(x)</c>.</item>
/// <item><c>log</c>: a side effect that gives nothing, or a completed task.</item>
/// <item><c>merge</c>: combines two errors into <c>merge(a, b)</c>.</item>
/// <item><c>decline</c>: always fails with <c>"declined"</c>.</item>
/// </list>
/// A line the emulator can't type is a diagram to fix (a cast, a typed seed), not a case for another inference rule.
/// </summary>
public sealed class DiagramTests
{
    private static readonly HashSet<string> Prelude = ["f", "g", "log", "merge", "decline"];

    private static readonly Dictionary<string, Type> KnownTypes = new()
    {
        ["Money"] = typeof(Money),
        ["None"] = typeof(None),
        ["Unit"] = typeof(Unit),
        ["string"] = typeof(string),
        ["int"] = typeof(int),
        ["object"] = typeof(object),
    };

    private static readonly Regex DefinitionPattern = new(@"^\(([\w ]+?) = (.+)\)$");
    private static readonly Regex TokenPattern = new(@"\s*(""[^""]*""|\d+|[A-Za-z_]\w*|=>|==|!=|>=|<=|\S)");
    private static readonly Regex NotCalledPattern = new(@"\((\w+) not called\)");
    private static readonly Regex NotePattern = new(@"\s{4,}");

    [Fact]
    public void Every_diagram_line_holds()
    {
        var members = typeof(Result).Assembly.GetExportedTypes()
            .SelectMany(t => t.GetMembers(BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly).Append(t))
            .Where(m => m is not MethodInfo { IsSpecialName: true } mi || mi.Name.StartsWith("op_", StringComparison.Ordinal))
            .GroupBy(DocId).ToDictionary(g => g.Key, g => g.First());
        var failures = new List<string>();
        var ran = 0;
        foreach (var member in XDocument.Load(DocFile()).Descendants("member"))
        {
            var id = (string)member.Attribute("name")!;
            foreach (var code in member.Descendants("code"))
            {
                var lines = code.Value.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
                var defs = lines.Select(l => DefinitionPattern.Match(l)).Where(m => m.Success)
                    .ToDictionary(m => m.Groups[1].Value.Replace(' ', '_'), m => new Parser(m.Groups[2].Value).Whole());
                foreach (var raw in lines.Where(l => l.Contains("──▶", StringComparison.Ordinal)))
                {
                    var line = defs.Keys.Aggregate(raw, (l, k) => l.Replace(k.Replace('_', ' '), k, StringComparison.Ordinal));
                    ran++;
                    string? problem;
                    try
                    {
                        problem = !members.TryGetValue(id, out var info) ? "no public member has this doc ID"
                            : info is Type ? "a type's block is a legend: it can't have ──▶ lines"
                            : new LineRun(info, defs).Run(line);
                    }
                    catch (Exception ex) when (ex is DiagramException or ArgumentException or InvalidOperationException)
                    {
                        problem = ex.Message;
                    }

                    if (problem is not null)
                    {
                        failures.Add($"{id}\n    {raw}\n    {problem}");
                    }
                }
            }
        }

        Assert.True(ran > 1000, $"only {ran} diagram lines found; is the doc XML generated?");
        Assert.True(failures.Count == 0, $"{failures.Count} of {ran} diagram line(s) fail:\n" + string.Join("\n", failures));
    }

    // A packed run reads the package's XML (the folder NuGet picks for this TFM), so a package without it fails.
    private static string DocFile()
    {
        var lib = AssemblyPaths.UsePackedPackage ? Path.Combine(AssemblyPaths.ResultfulPackageDir, "lib") : null;
        var xml = lib is null ? Path.ChangeExtension(typeof(Result).Assembly.Location, ".xml")
            : Path.Combine(lib, Directory.Exists(Path.Combine(lib, AssemblyPaths.TargetFramework)) ? AssemblyPaths.TargetFramework : "netstandard2.0", "Resultful.xml");
        Assert.True(File.Exists(xml), $"no doc XML at {xml}; Resultful.csproj sets GenerateDocumentationFile");
        return xml;
    }

    /// <summary>The documentation ID of a member, as the compiler writes it in the doc XML.</summary>
    private static string DocId(MemberInfo member)
    {
        static string Name(Type t) => (t.DeclaringType is { } outer ? Name(outer) : t.Namespace) + "." + t.Name;
        static string Param(Type t) => t switch
        {
            { IsGenericParameter: true } => (t.DeclaringMethod is null ? "`" : "``") + t.GenericParameterPosition,
            { IsByRef: true } => Param(t.GetElementType()!) + "@",
            { IsArray: true } => Param(t.GetElementType()!) + "[]",
            { IsGenericType: true } => Name(t).Split('`')[0] + "{" + string.Join(",", t.GetGenericArguments().Select(Param)) + "}",
            _ => Name(t),
        };
        static string Params(ParameterInfo[] ps) => ps.Length == 0 ? "" : "(" + string.Join(",", ps.Select(p => Param(p.ParameterType))) + ")";
        return member switch
        {
            Type t => "T:" + Name(t),
            PropertyInfo p => "P:" + Name(p.DeclaringType!) + "." + p.Name + Params(p.GetIndexParameters()),
            ConstructorInfo c => "M:" + Name(c.DeclaringType!) + ".#ctor" + Params(c.GetParameters()),
            MethodInfo m => "M:" + Name(m.DeclaringType!) + "." + m.Name + (m.IsGenericMethodDefinition ? "``" + m.GetGenericArguments().Length : "")
                + Params(m.GetParameters()) + (m.Name is "op_Implicit" or "op_Explicit" ? "~" + Param(m.ReturnType) : ""),
            _ => "?:" + member.Name,
        };
    }

    private sealed class DiagramException(string message) : Exception(message);

    private abstract record Node;
    private sealed record Lit(object? Value) : Node;
    private sealed record Name(string Id) : Node;
    private sealed record Tag(string Kind, Node? Payload) : Node;
    private sealed record Seq(List<Node> Items, string Kind) : Node;
    private sealed record Tup(List<Node> Items) : Node;
    private sealed record Lambda(List<string> Params, Node Body, bool IsAsync) : Node;
    private sealed record Invoke(Node? Receiver, string Method, List<Node> Args) : Node;
    private sealed record Member(Node Receiver, string Prop) : Node;
    private sealed record Bin(string Op, Node Left, Node Right) : Node;
    private sealed record Cond(Node Test, Node Then, Node Else) : Node;
    private sealed record TaskOf(Node? Inner) : Node;
    private sealed record Await(Node Inner) : Node;
    private sealed record Cast(string TypeName, Node Inner) : Node;
    private sealed record New(string TypeName, List<Node> Args) : Node;

    /// <summary>Tokenizer and recursive-descent parser for one side of a diagram line.</summary>
    private sealed class Parser(string text)
    {
        private static readonly string[][] Levels = [["==", "!="], [">", "<", ">=", "<="], ["+", "-"], ["*", "/"]];
        private static readonly HashSet<string> Keywords = ["task", "await", "new", "null", "async", "of"];
        private readonly List<string> toks = [.. TokenPattern.Matches(text).Select(m => m.Groups[1].Value)];
        private int pos;

        public Node Whole() => Done(Expr());

        /// <summary>The input side: an optional <c>parameter value,</c> prefix (<c>seed 0, [1, 2]</c>), then a value.</summary>
        public List<(string? Name, Node Value)> Inputs()
        {
            var list = new List<(string?, Node)>();
            do list.Add((IsIdent(Peek()) && char.IsLower(Peek()[0]) && !Keywords.Contains(Peek()) && StartsValue(Peek(1)) ? Next() : null, Expr()));
            while (Eat(","));
            return Done(list);
        }

        /// <summary>The call: <c>Name(args)</c>, <c>Name</c> for a property, optionally <c>Type&lt;args&gt;.</c> first.</summary>
        public (string? Qualifier, List<string> TypeArgs, string Name, List<Node>? Args) Call()
        {
            var (qualifier, typeArgs, name) = ((string?)null, new List<string>(), Next());
            if (Eat("<"))
            {
                do typeArgs.Add(Next()); while (Eat(","));
                Expect(">");
            }

            if (Eat("."))
            {
                (qualifier, name) = (name, Next());
            }

            return Done((qualifier, typeArgs, name, Eat("(") ? Args(")") : null));
        }

        private static bool IsIdent(string t) => t.Length > 0 && (char.IsLetter(t[0]) || t[0] == '_');

        private static bool StartsValue(string t) => t.Length > 0 && (t[0] == '"' || char.IsDigit(t[0]) || t is "(" or "[" || IsIdent(t));

        private T Done<T>(T value) => pos == toks.Count ? value : throw Error("can't parse");

        private DiagramException Error(string what) => new($"{what} '{string.Join(" ", toks.Skip(pos))}' in '{text}'");

        private string Peek(int k = 0) => pos + k < toks.Count ? toks[pos + k] : "";

        private string Next() => pos < toks.Count ? toks[pos++] : throw Error("ends too soon:");

        private bool Eat(string t) => Peek() == t && ++pos > 0;

        private void Expect(string t) => _ = Eat(t) ? 0 : throw Error($"expected '{t}' at");

        private Node Expr()
        {
            var isAsync = Eat("async");
            var names = new List<string>();
            var i = Peek() == "(" ? 1 : 0;
            while (IsIdent(Peek(i)) && (i > 0 || Peek(1) == "=>"))
            {
                names.Add(Peek(i++));
                i += Peek(i) == "," ? 1 : 0;
            }

            if (Peek(i) == "=>" || (i > 0 && Peek(i) == ")" && Peek(i + 1) == "=>"))
            {
                pos += i + (Peek(i) == "=>" ? 1 : 2);
                return new Lambda(names, Expr(), isAsync);
            }

            var test = Binary(0);
            if (!Eat("?"))
            {
                return test;
            }

            var then = Expr();
            Expect(":");
            return new Cond(test, then, Expr());
        }

        private Node Binary(int level)
        {
            if (level == Levels.Length)
            {
                return Unary();
            }

            var left = Binary(level + 1);
            while (Levels[level].Contains(Peek()))
            {
                left = new Bin(Next(), left, Binary(level + 1));
            }

            return left;
        }

        private Node Unary()
        {
            if (Eat("await"))
            {
                return new Await(Unary());
            }

            if (Eat("task"))
            {
                return new TaskOf(Eat("of") ? Unary() : null);
            }

            var node = Primary();
            while (true)
            {
                if (node is Name name && Eat("("))
                {
                    node = new Invoke(null, name.Id, Args(")"));
                }
                else if (Eat("."))
                {
                    var id = Next();
                    node = Eat("(") ? new Invoke(node, id, Args(")")) : new Member(node, id);
                }
                else if (!Eat("!"))
                {
                    return node; // a trailing ! is null-forgiving: Fail(null!)
                }
            }
        }

        private List<Node> Args(string close)
        {
            var list = new List<Node>();
            if (Eat(close))
            {
                return list;
            }

            do list.Add(Expr()); while (Eat(","));
            Expect(close);
            return list;
        }

        private Node Primary()
        {
            var t = Next();
            switch (t)
            {
                case ['"', ..]:
                    return new Lit(t[1..^1]);
                case [>= '0' and <= '9', ..]:
                    return new Lit(int.Parse(t, CultureInfo.InvariantCulture));
                case "null":
                    return new Lit(null);
                case "None":
                    return new Tag(t, null);
                case "Ok" or "Fail" or "Some" or "T0" or "T1":
                    return new Tag(t, (StartsValue(Peek()) && !Keywords.Contains(Peek())) || Peek() is "task" or "new" or "null" ? Unary() : null);
                case "new" when Eat("["):
                    Expect("]");
                    Expect("{");
                    return new Seq(Args("}"), "array");
                case "new":
                    var type = Next();
                    return Eat("{") ? new Seq(Args("}"), type) : Eat("(") ? new New(type, Args(")")) : throw Error($"bad 'new {type}' at");
                case "[":
                    return new Seq(Args("]"), "[");
                case "(":
                    // A cast is (TypeName)value or (TypeName[])value, with a known type or a type parameter like TCast.
                    var array = Peek(1) == "[" && Peek(2) == "]" ? 2 : 0;
                    var isType = KnownTypes.ContainsKey(Peek()) || (Peek().Length > 1 && Peek()[0] == 'T' && char.IsUpper(Peek()[1]));
                    if (isType && Peek(array + 1) == ")" && StartsValue(Peek(array + 2)))
                    {
                        var name = Next() + (array > 0 ? "[]" : "");
                        pos += array + 1;
                        return new Cast(name, Unary());
                    }

                    var items = Args(")");
                    return items.Count == 1 ? items[0] : new Tup(items);
                default:
                    return IsIdent(t) ? new Name(t) : throw Error($"unexpected '{t}' at");
            }
        }
    }

    /// <summary>Calls recorded by the lambdas and stand-ins of one line, each under its parameter and stand-in names.</summary>
    internal sealed class Recorder
    {
        public List<(string[] Names, Type[] Types, object?[] Args)> Calls { get; } = [];

        public void Record(string[] names, Type[] types, object?[] args) => Calls.Add((names, types, args));
    }

    /// <summary>Builds the library's values for the notation, so the emulator doesn't pick overloads itself.</summary>
    internal static class Make
    {
        public static Result<T, TError> Ok2<T, TError>(T value) => Result.Ok<T, TError>(value);

        public static Result<T, TError> Fail2<T, TError>(TError error) => Result.Fail<T, TError>(error);

        public static Result<T> Ok1<T>(T value) => Result.Ok(value);

        public static Result<T> Fail1<T>(IEnumerable<string> errors) => Result.Fail<T>(errors);

        public static VoidResult Ok0() => Result.Ok();

        public static VoidResult Fail0(IEnumerable<string> errors) => Result.Fail(errors);

        public static VoidResult<TError> OkV<TError>() => Result.Ok<TError>();

        public static VoidResult<TError> FailV<TError>(TError error) => Result.Fail<TError>(error);

        public static Option<T> Some<T>(T value) => Option.Some(value);

        public static Option<T> NoneOf<T>() => Option<T>.None;

        public static object? Call(string name, Type[] typeArgs, params object?[] args) =>
            typeof(Make).GetMethod(name)!.MakeGenericMethod(typeArgs).Invoke(null, args);
    }

    internal readonly record struct Money(int Amount) : IPlus<Money, Money>
    {
        public Money Plus(Money item) => new(Amount + item.Amount);
    }

    /// <summary>What a stand-in returns: a value of <paramref name="type"/> that names the call.</summary>
    internal static object? Produce(object?[] args, string name, Type type)
    {
        var text = $"{name}({string.Join(", ", args.Select(Describe))})";
        var error = name == "decline" ? "declined" : null;
        object? Error(Type t) => t == typeof(string) ? error : t == typeof(IEnumerable<string>) ? new[] { error! } : new TestError(error!);
        var def = type.IsGenericType ? type.GetGenericTypeDefinition() : type;
        var a = type.IsGenericType ? type.GetGenericArguments() : [];
        return def switch
        {
            _ when type == typeof(void) => null,
            _ when type == typeof(Task) => Task.CompletedTask,
            _ when def == typeof(Task<>) => typeof(Task).GetMethod(nameof(Task.FromResult))!.MakeGenericMethod(a).Invoke(null, [Produce(args, name, a[0])]),
            _ when type == typeof(string) || type == typeof(object) => text,
            _ when type == typeof(int) => text.Length,
            _ when type == typeof(TestError) => new TestError(text),
            _ when type == typeof(IEnumerable<string>) => new[] { text },
            _ when typeof(Exception).IsAssignableFrom(type) => Activator.CreateInstance(type, text),
            _ when def == typeof(Result<,>) => error is null ? Make.Call("Ok2", a, Produce(args, name, a[0])) : Make.Call("Fail2", a, Error(a[1])),
            _ when def == typeof(Result<>) => error is null ? Make.Call("Ok1", a, Produce(args, name, a[0])) : Make.Call("Fail1", a, Error(typeof(IEnumerable<string>))),
            _ when def == typeof(VoidResult) => error is null ? Make.Ok0() : Make.Fail0([error]),
            _ when def == typeof(VoidResult<>) => error is null ? Make.Call("OkV", a) : Make.Call("FailV", a, Error(a[0])),
            _ => throw new DiagramException($"stand-in {name} can't make a {type.Name}"),
        };
    }

    /// <summary>Renders a value in the diagram notation; actual and expected values are compared this way.</summary>
    internal static string Describe(object? value)
    {
        static string Inner(object? v) => Describe(v) is var d && d.Contains(' ', StringComparison.Ordinal) && d[0] is not ('[' or '(' or '"') ? $"({d})" : d;
        var type = value?.GetType();
        var def = type is { IsGenericType: true } ? type.GetGenericTypeDefinition() : type;
        if (def == typeof(Result<,>) || def == typeof(Result<>) || def == typeof(VoidResult) || def == typeof(VoidResult<>) || def == typeof(Option<>))
        {
            var oneOf = (IOneOf)type!.GetMethod("ToOneOf", Type.EmptyTypes)!.Invoke(value, null)!;
            return (def == typeof(Option<>), def == typeof(VoidResult) || def == typeof(VoidResult<>), oneOf.Index) switch
            {
                (true, _, 0) => "Some " + Inner(oneOf.Value),
                (true, _, _) => "None",
                (_, true, 0) => "Ok",
                (_, _, 0) => "Ok " + Inner(oneOf.Value),
                _ => "Fail " + Inner(oneOf.Value),
            };
        }

        return value switch
        {
            null => "null",
            string s => $"\"{s}\"",
            Unit => "Unit.Value",
            None => "None",
            TestError e => e.Message,
            AddableInt i => i.Value.ToString(CultureInfo.InvariantCulture),
            Money m => $"Money({m.Amount})",
            Exception e => $"{e.GetType().Name}({e.Message})",
            Task t when type!.GetProperty("Result") is { } r && r.PropertyType.Name != "VoidTaskResult" => "task of " + Inner(r.GetValue(t)),
            Task => "task",
            IOneOf o => $"T{o.Index} {Inner(o.Value)}",
            ITuple t => "(" + string.Join(", ", Enumerable.Range(0, t.Length).Select(i => Describe(t[i]))) + ")",
            IEnumerable e => "[" + string.Join(", ", e.Cast<object?>().Select(Describe)) + "]",
            IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString() ?? "",
        };
    }

    /// <summary>Types, builds and runs one diagram line against one member.</summary>
    private sealed class LineRun(MemberInfo member, Dictionary<string, Node> defs)
    {
        private readonly Dictionary<Type, Type> bound = [];
        private readonly HashSet<Type> blocked = [];
        private readonly HashSet<string> used = [];
        private readonly Recorder rec = new();
        private readonly MethodBase method = member as MethodBase ?? ((PropertyInfo)member).GetMethod!;
        private List<Type> gps = [];
        private string? recordParam;

        public string? Run(string line)
        {
            var sides = line.Split("──▶");
            var right = sides[^1].Trim();
            var noteAt = NotePattern.Match(right);
            var (expected, note) = noteAt.Success ? (right[..noteAt.Index], right[noteAt.Index..]) : (right, "");
            var left = sides[0].Split("──").Select(s => s.Trim()).ToList();
            var isOperator = method.Name is "op_Implicit" or "op_Explicit";
            if (sides.Length != 2 || left.Count > 2 || (isOperator && left.Count != 1))
            {
                return "expected 'input ── Call(args) ──▶ expected'";
            }

            var inputs = left.Count == 2 || isOperator ? new Parser(left[0]).Inputs() : [];
            var call = isOperator ? default : new Parser(left[^1]).Call();
            var declaring = method.DeclaringType!;
            if (!isOperator && (call.Name != member.Name || (call.Qualifier is { } q && q != declaring.Name.Split('`')[0])))
            {
                return $"calls {call.Qualifier}.{call.Name}, but the doc belongs to {declaring.Name}.{member.Name}";
            }

            gps = [.. (declaring.IsGenericTypeDefinition ? declaring.GetGenericArguments() : []).Concat(method.IsGenericMethodDefinition ? method.GetGenericArguments() : [])];
            foreach (var (gp, name) in declaring.GetGenericArguments().Zip(call.TypeArgs ?? []))
            {
                Bind(gp, ResolveType(name));
            }

            var ps = method.GetParameters();
            var (receiver, slots) = Slots(ps, inputs, call.Args ?? []);
            var empty = new Dictionary<string, ParameterExpression>();
            while (true)
            {
                // Infer the type arguments; when stuck, default one (a blocked lambda parameter first) and go again.
                var before = bound.Count;
                Infer(receiver, declaring, empty);
                for (var i = 0; i < ps.Length; i++)
                {
                    Infer(slots[i], ps[i].ParameterType, empty);
                }

                var next = blocked.Concat(gps).FirstOrDefault(g => !bound.ContainsKey(g));
                if (next is null)
                {
                    break;
                }

                if (bound.Count == before)
                {
                    Bind(next, Default(next, blocked.Contains(next)));
                }
            }

            var closedType = Close(declaring)!;
            var target = declaring.IsGenericTypeDefinition ? MethodBase.GetMethodFromHandle(method.MethodHandle, closedType.TypeHandle)! : method;
            if (target is MethodInfo { IsGenericMethodDefinition: true } generic)
            {
                target = generic.MakeGenericMethod([.. method.GetGenericArguments().Select(g => bound[g])]);
            }

            var values = target.GetParameters().Select((p, i) => Eval(Elab(slots[i], p.ParameterType, empty, recordParam = p.Name))).ToArray();
            recordParam = null;
            var self = receiver is null ? null : Eval(Elab(receiver, closedType, empty));
            var throws = expected.StartsWith("throws ", StringComparison.Ordinal) ? expected[7..] : null;
            var runs = expected.EndsWith(" runs", StringComparison.Ordinal) ? new Parser(expected[..^5]).Whole() : null;
            var exp = throws is null && runs is null ? new Parser(expected).Whole() : null;
            var returns = ((MethodInfo)target).ReturnType;
            object? actual = null;
            Exception? thrown = null;
            try
            {
                actual = target.Invoke(self, values);
                if (actual is Task task && exp is not TaskOf)
                {
                    task.GetAwaiter().GetResult();
                    returns = returns.IsGenericType ? returns.GetGenericArguments()[0] : typeof(void);
                    actual = returns == typeof(void) ? null : task.GetType().GetProperty("Result")!.GetValue(task);
                }
            }
            catch (Exception ex) when (ex is not DiagramException)
            {
                thrown = ex is TargetInvocationException { InnerException: { } inner } ? inner : ex;
            }

            var problem = Check(throws, runs ?? (returns == typeof(void) && exp is Await a ? a.Inner : null), exp, returns, actual, thrown);
            foreach (var name in NotCalledPattern.Matches(note).Select(m => m.Groups[1].Value))
            {
                problem ??= !ps.Any(p => p.Name == name) && !used.Contains(name) ? $"the note names '{name}', which is neither a parameter nor a stand-in"
                    : rec.Calls.Any(c => c.Names.Contains(name)) ? $"{name} was called, but the note says it isn't" : null;
            }

            return problem;
        }

        /// <summary>Maps the input and the call's arguments to the receiver and the parameters.</summary>
        private (Node? Receiver, Node[] Slots) Slots(ParameterInfo[] ps, List<(string? Name, Node Value)> inputs, List<Node> args)
        {
            var slots = new Node?[ps.Length];
            foreach (var (name, value) in inputs.Where(i => i.Name is not null))
            {
                var at = Array.FindIndex(ps, p => p.Name == name);
                slots[at >= 0 ? at : throw new DiagramException($"{member.Name} has no parameter '{name}'")] = value;
            }

            var positional = inputs.Where(i => i.Name is null).Select(i => i.Value).ToList();
            var receiver = method.IsStatic ? null : positional is [var input] ? input : throw new DiagramException($"{member.Name} is an instance member: give an input");
            if (method.IsStatic && positional is [Tup tup] && ps.Length >= tup.Items.Count && !IsTuple(ps[0].ParameterType))
            {
                positional = tup.Items; // a tuple spreads over leading parameters that aren't a tuple: (Some 5, Some 2) ── Plus()
            }
            else if (positional.Count > 1 || (positional.Count == 1 && method.IsStatic && slots[0] is not null))
            {
                throw new DiagramException("more than one input");
            }

            for (var i = 0; method.IsStatic && i < positional.Count; i++)
            {
                slots[i] = positional[i];
            }

            var free = Enumerable.Range(0, ps.Length).Where(i => slots[i] is null).ToList();
            if (free.Count > 0 && ps[free[^1]].IsDefined(typeof(ParamArrayAttribute)) && !(args.Count == free.Count && args[^1] is Seq or Lit or Cast))
            {
                args = [.. args.Take(free.Count - 1), new Seq([.. args.Skip(free.Count - 1)], "array")];
            }

            if (args.Count != free.Count)
            {
                throw new DiagramException($"{args.Count} argument(s) for {free.Count} parameter(s)");
            }

            for (var i = 0; i < free.Count; i++)
            {
                slots[free[i]] = args[i];
            }

            return (receiver, [.. slots.Select(s => s!)]);
        }

        private string? Check(string? throws, Node? runs, Node? exp, Type returns, object? actual, Exception? thrown)
        {
            if (throws is not null)
            {
                var wanted = throws.EndsWith("Exception", StringComparison.Ordinal) && throws.All(char.IsLetter) ? throws
                    : thrown is null ? "" : Describe(Eval(Elab(new Parser(throws).Whole(), thrown.GetType(), [])));
                var threw = thrown is null ? "no exception" : throws == wanted ? thrown.GetType().Name : Describe(thrown);
                return threw == wanted ? null : $"expected throws {wanted}, got {threw}";
            }

            if (thrown is not null)
            {
                return $"threw {thrown.GetType().Name}: {thrown.Message}";
            }

            if (runs is Invoke { Receiver: null } call)
            {
                var calls = rec.Calls.Where(c => c.Names.Contains(call.Method)).ToList();
                return calls.Any(c => c.Args.Length == call.Args.Count
                        && c.Args.Select((arg, i) => Describe(arg) == Describe(Eval(Elab(call.Args[i], c.Types[i], [])))).All(same => same))
                    ? null : $"expected {call.Method} to run with those arguments; calls: [{string.Join("; ", calls.Select(c => string.Join(", ", c.Args.Select(Describe))))}]";
            }

            if (runs is not null || returns == typeof(void))
            {
                return "a member that returns nothing needs 'stand-in(args) runs'";
            }

            string got;
            try
            {
                got = Describe(actual);
            }
            catch (Exception ex) when (ex is not DiagramException)
            {
                return $"threw {ex.GetType().Name} while reading the result: {ex.Message}";
            }

            var want = Describe(Eval(Elab(exp!, returns, [])));
            return got == want ? null : $"expected {want}, got {got}";
        }

        private static object? Eval(Expression e) => Expression.Lambda<Func<object?>>(Expression.Convert(e, typeof(object))).Compile()();

        private static bool IsTask(Type t) => t.IsGenericType && t.GetGenericTypeDefinition() == typeof(Task<>);

        private static bool IsTuple(Type t) => t.IsGenericType && t.Name.StartsWith("ValueTuple`", StringComparison.Ordinal);

        private static Type[] TupleArgs(Type t) => t.GetGenericArguments() is { Length: 8 } a ? [.. a[..7], .. TupleArgs(a[7])] : t.GetGenericArguments();

        private static Type? ElementType(Type t) => t.IsArray ? t.GetElementType()
            : new[] { t }.Concat(t.GetInterfaces()).FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>))?.GetGenericArguments()[0];

        private bool IsStandIn(string id) => Prelude.Contains(id) || method.GetParameters().Any(p => p.Name == id);

        private static bool IsSymbol(string id) => id is "a" or "b" or "c" || (id.Length == 2 && id[0] == 'e' && char.IsDigit(id[1]));

        private static IEnumerable<Type> PlusConstraints(Type gp) =>
            gp.GetGenericParameterConstraints().Where(c => c.IsGenericType && c.GetGenericTypeDefinition() == typeof(IPlus<,>));

        // An IPlus type parameter, or one in another's IPlus constraint (TLeft : IPlus<TRight, TResult>).
        private bool IsPlus(Type gp) => gps.Any(g => PlusConstraints(g).Any(c => g == gp || c.GetGenericArguments().Contains(gp)));

        private Type Default(Type gp, bool lambdaParameter) =>
            gp.Name == "TCast" ? typeof(object)
            : gp.GetGenericParameterConstraints().FirstOrDefault(c => c.IsClass) is { } cls ? cls
            : PlusConstraints(gp).Select(c => Close(c.GetGenericArguments()[0])).FirstOrDefault(t => t is not null) is { } other ? other
            : IsPlus(gp) ? typeof(TestError)
            : lambdaParameter ? typeof(int) : typeof(string);

        private Type ResolveType(string name) =>
            name.EndsWith("[]", StringComparison.Ordinal) ? ResolveType(name[..^2]).MakeArrayType()
            : KnownTypes.TryGetValue(name, out var t) ? t
            : gps.FirstOrDefault(g => g.Name == name) is { } gp && bound.TryGetValue(gp, out var b) ? b
            : throw new DiagramException($"unknown type {name}");

        private void Bind(Type gp, Type type)
        {
            if (gps.Contains(gp) && bound.TryAdd(gp, type))
            {
                foreach (var constraint in gp.GetGenericParameterConstraints().Where(c => c.ContainsGenericParameters))
                {
                    Unify(constraint, type);
                }
            }
        }

        private Type? Close(Type t) => t switch
        {
            { IsGenericParameter: true } => bound.GetValueOrDefault(t),
            { IsArray: true } => Close(t.GetElementType()!)?.MakeArrayType(),
            { IsGenericType: true, ContainsGenericParameters: true } => t.GetGenericArguments().Select(Close).ToArray() is var a && a.All(x => x is not null)
                ? t.GetGenericTypeDefinition().MakeGenericType(a!) : null,
            _ => t,
        };

        private void Unify(Type formal, Type actual)
        {
            if (formal.IsGenericParameter)
            {
                Bind(formal, actual);
            }
            else if (formal.IsArray && ElementType(actual) is { } element)
            {
                Unify(formal.GetElementType()!, element);
            }
            else if (formal is { IsGenericType: true, ContainsGenericParameters: true })
            {
                var self = new List<Type>();
                for (var t = actual; t is not null; t = t.BaseType)
                {
                    self.Add(t);
                }

                var match = self.Concat(actual.GetInterfaces()).FirstOrDefault(t => t.IsGenericType && t.GetGenericTypeDefinition() == formal.GetGenericTypeDefinition());
                foreach (var (f, a) in formal.GetGenericArguments().Zip(match?.GetGenericArguments() ?? []))
                {
                    Unify(f, a);
                }
            }
        }

        private void Infer(Node? n, Type formal, Dictionary<string, ParameterExpression> scope)
        {
            if (n is null || !formal.ContainsGenericParameters || Close(formal) is not null)
            {
                return;
            }

            formal = IsTask(formal) && n is not (TaskOf or Await or Lambda) ? formal.GetGenericArguments()[0] : formal;
            var args = formal.IsGenericType ? formal.GetGenericArguments() : [];
            var def = formal.IsGenericType ? formal.GetGenericTypeDefinition() : formal;
            switch (n)
            {
                case Lit { Value: int } when formal.IsGenericParameter:
                    Bind(formal, IsPlus(formal) ? typeof(AddableInt) : typeof(int));
                    break;
                case Name { Id: var id } when formal.IsGenericParameter && IsSymbol(id) && !scope.ContainsKey(id):
                    Bind(formal, IsPlus(formal) ? typeof(TestError) : typeof(string));
                    break;
                case Tag { Payload: { } payload } tag:
                    var at = (tag.Kind, def) switch
                    {
                        ("Fail" or "T1", _) when def == typeof(Result<,>) || def == typeof(OneOf<,>) => 1,
                        ("Ok" or "Some" or "T0", _) when def == typeof(Result<,>) || def == typeof(Result<>) || def == typeof(Option<>) || def == typeof(OneOf<,>) => 0,
                        ("Fail", _) when def == typeof(VoidResult<>) => 0,
                        _ => -1,
                    };
                    Infer(at >= 0 ? payload : null, at >= 0 ? args[at] : formal, scope);
                    break;
                case Seq seq when ElementType(formal) is { } element:
                    seq.Items.ForEach(item => Infer(item, element, scope));
                    break;
                case Tup tup when IsTuple(formal):
                    tup.Items.Zip(TupleArgs(formal)).ToList().ForEach(x => Infer(x.First, x.Second, scope));
                    break;
                case TaskOf { Inner: { } inner } when IsTask(formal):
                    Infer(inner, args[0], scope);
                    break;
                case Lambda lambda:
                    InferLambda(lambda, formal, scope);
                    break;
                case Cond cond:
                    Infer(cond.Then, formal, scope);
                    Infer(cond.Else, formal, scope);
                    break;
                case Name { Id: var id } when defs.TryGetValue(id, out var standIn):
                    Infer(standIn, formal, scope);
                    break;
                case Lit { Value: null }:
                case Name { Id: var id } when IsStandIn(id):
                    break;
                default:
                    try
                    {
                        Unify(formal, Elab(n, null, scope).Type);
                    }
                    catch (Exception ex) when (ex is DiagramException or ArgumentException or InvalidOperationException)
                    {
                        // Not typeable yet: a later pass may know more.
                    }

                    break;
            }
        }

        private void InferLambda(Lambda lambda, Type formal, Dictionary<string, ParameterExpression> scope)
        {
            if (formal.GetMethod("Invoke") is not { } invoke || invoke.GetParameters().Length != lambda.Params.Count)
            {
                return;
            }

            var inner = new Dictionary<string, ParameterExpression>(scope);
            foreach (var (p, name) in invoke.GetParameters().Zip(lambda.Params))
            {
                if (Close(p.ParameterType) is not { } type)
                {
                    // A blocked parameter used as a string (code.Length, code == "SAVE10") is a string.
                    if (p.ParameterType.IsGenericParameter && UsedAsString(lambda.Body, name))
                    {
                        Bind(p.ParameterType, typeof(string));
                    }

                    blocked.UnionWith(gps.Where(g => !bound.ContainsKey(g) && (p.ParameterType == g || p.ParameterType.GetGenericArguments().Contains(g))));
                    return;
                }

                inner[name] = Expression.Parameter(type, name);
            }

            if (invoke.ReturnType != typeof(void))
            {
                Infer(lambda.Body, invoke.ReturnType, inner);
            }
        }

        private static bool UsedAsString(Node body, string name) => body switch
        {
            Member { Receiver: Name n } m => n.Id == name && typeof(int).GetProperty(m.Prop) is null && typeof(string).GetProperty(m.Prop) is not null,
            Bin { Left: Name l, Right: Lit { Value: string } } => l.Id == name,
            Bin { Left: Lit { Value: string }, Right: Name r } => r.Id == name,
            Bin b => UsedAsString(b.Left, name) || UsedAsString(b.Right, name),
            Cond c => UsedAsString(c.Test, name) || UsedAsString(c.Then, name) || UsedAsString(c.Else, name),
            Tag { Payload: { } p } => UsedAsString(p, name),
            _ => false,
        };

        private static Expression Coerce(Expression e, Type? target)
        {
            if (target is null || target == e.Type || target == typeof(void))
            {
                return e;
            }

            if (IsTask(target) && !typeof(Task).IsAssignableFrom(e.Type))
            {
                var inner = target.GetGenericArguments()[0];
                return Expression.Call(typeof(Task), nameof(Task.FromResult), [inner], Coerce(e, inner));
            }

            try
            {
                // Built-in conversions only (boxing, reference): a user-defined one would let 1 pass for Ok 1.
                return Expression.Convert(e, target) is { Method: null } converted ? converted : throw new DiagramException($"a {e.Type.Name} isn't a {target.Name}");
            }
            catch (InvalidOperationException)
            {
                throw new DiagramException($"a {e.Type.Name} can't be a {target.Name}");
            }
        }

        private static MethodCallExpression MakeCall(string name, Type[] typeArgs, params Expression[] args) =>
            Expression.Call(typeof(Make), name, typeArgs, args);

        private static MethodCallExpression Boxed(MethodInfo method, IEnumerable<Expression> args, params object[] more) =>
            Expression.Call(method, [.. more.Select(m => Expression.Constant(m)).Prepend<Expression>(Expression.NewArrayInit(typeof(object), args.Select(a => Expression.Convert(a, typeof(object)))))]);

        /// <summary>Builds the expression for <paramref name="n"/> as a <paramref name="target"/> (null: its natural type).</summary>
        private Expression Elab(Node n, Type? target, Dictionary<string, ParameterExpression> scope, string? recordAs = null)
        {
            if (target is not null && IsTask(target) && n is not (TaskOf or Await or Lambda or Lit { Value: null }) && !(n is Name name && scope.ContainsKey(name.Id)))
            {
                return Coerce(Elab(n, target.GetGenericArguments()[0], scope), target); // a value given where a task goes: task of value
            }

            switch (n)
            {
                case Lit { Value: null }:
                    return Expression.Constant(null, target is { IsValueType: false } ? target : typeof(object));
                case Lit { Value: int i } when target == typeof(AddableInt):
                    return Expression.Constant(new AddableInt(i));
                case Lit lit:
                    return Coerce(Expression.Constant(lit.Value), target);
                case Name { Id: var id } when scope.TryGetValue(id, out var parameter):
                    return Coerce(parameter, target);
                case Name { Id: var id } when defs.TryGetValue(id, out var standIn) && standIn is Lambda lambda:
                    used.Add(id);
                    return ElabLambda(lambda, target, scope, id);
                case Name { Id: var id } when IsStandIn(id):
                    used.Add(id);
                    return StandIn(id, target);
                case Name { Id: var id } when IsSymbol(id):
                    return target == typeof(TestError) ? Expression.Constant(new TestError(id)) : Coerce(Expression.Constant(id), target);
                case Tag tag:
                    return ElabTag(tag, target, scope);
                case Seq seq:
                    var element = (target is null ? null : ElementType(target)) ?? (seq.Items.Count > 0 ? Elab(seq.Items[0], null, scope).Type : typeof(object));
                    Expression array = Expression.NewArrayInit(element, seq.Items.Select(item => Coerce(Elab(item, element, scope), element)));
                    var list = typeof(List<>).MakeGenericType(element);
                    return Coerce(seq.Kind == "List" || target == list ? Expression.New(list.GetConstructor([typeof(IEnumerable<>).MakeGenericType(element)])!, array) : array, target);
                case Tup tup:
                    var types = target is not null && IsTuple(target) ? TupleArgs(target) : null;
                    return Coerce(NewTuple([.. tup.Items.Select((item, i) => Elab(item, types?[i], scope))]), target);
                case Lambda lambda:
                    return ElabLambda(lambda, target, scope, null);
                case Invoke { Receiver: null } call when IsStandIn(call.Method):
                    used.Add(call.Method);
                    var produce = Boxed(typeof(DiagramTests).GetMethod(nameof(Produce), BindingFlags.NonPublic | BindingFlags.Static)!, call.Args.Select(a => Elab(a, null, scope)), call.Method, target ?? typeof(string));
                    return Expression.Convert(produce, target ?? typeof(string));
                case Invoke { Receiver: { } receiver } call:
                    var self = Elab(receiver, target, scope);
                    var method = self.Type.GetMethods().FirstOrDefault(m => m.Name == call.Method && m.GetParameters().Length == call.Args.Count)
                        ?? throw new DiagramException($"{self.Type.Name} has no {call.Method}");
                    return Coerce(Expression.Call(self, method, method.GetParameters().Select((p, i) => Coerce(Elab(call.Args[i], p.ParameterType, scope), p.ParameterType))), target);
                case Member { Receiver: Name { Id: var typeName } } mem when KnownTypes.TryGetValue(typeName, out var type):
                    return Coerce(Expression.Property(null, type, mem.Prop), target);
                case Member mem:
                    return Coerce(Expression.PropertyOrField(Elab(mem.Receiver, null, scope), mem.Prop), target);
                case Bin bin:
                    return Coerce(Binary(bin.Op, Elab(bin.Left, null, scope), Elab(bin.Right, null, scope)), target);
                case Cond cond:
                    var then = Elab(cond.Then, target, scope);
                    var branch = target ?? then.Type;
                    return Expression.Condition(Coerce(Elab(cond.Test, typeof(bool), scope), typeof(bool)), Coerce(then, branch), Coerce(Elab(cond.Else, branch, scope), branch));
                case TaskOf { Inner: null }:
                    return Coerce(Expression.Constant(Task.CompletedTask), target);
                case TaskOf { Inner: { } inner }:
                    var value = Elab(inner, target is not null && IsTask(target) ? target.GetGenericArguments()[0] : null, scope);
                    return Coerce(Expression.Call(typeof(Task), nameof(Task.FromResult), [value.Type], value), target);
                case Await wait:
                    return Coerce(Expression.Property(Elab(wait.Inner, target is null ? null : typeof(Task<>).MakeGenericType(target), scope), "Result"), target);
                case Cast cast:
                    var to = ResolveType(cast.TypeName);
                    return Coerce(cast.Inner is Lit { Value: null } ? Expression.Constant(null, to) : Expression.Convert(Elab(cast.Inner, null, scope), to), target);
                case New { TypeName: "Money" } nw:
                    return Coerce(Expression.New(typeof(Money).GetConstructor([typeof(int)])!, Elab(nw.Args.Single(), typeof(int), scope)), target);
                case New { TypeName: "None", Args.Count: 0 }:
                    return Coerce(Expression.New(typeof(None)), target);
                default:
                    throw new DiagramException($"can't build {n} as a {target?.Name ?? "value"}{(recordAs is null ? "" : $" for {recordAs}")}");
            }
        }

        private static Expression Binary(string op, Expression l, Expression r) => op switch
        {
            "+" when l.Type == typeof(string) || r.Type == typeof(string) =>
                Expression.Call(typeof(string), nameof(string.Concat), null, Expression.Convert(l, typeof(object)), Expression.Convert(r, typeof(object))),
            "+" => Expression.Add(l, r),
            "-" => Expression.Subtract(l, r),
            "*" => Expression.Multiply(l, r),
            "/" => Expression.Divide(l, r),
            ">" => Expression.GreaterThan(l, r),
            "<" => Expression.LessThan(l, r),
            ">=" => Expression.GreaterThanOrEqual(l, r),
            "<=" => Expression.LessThanOrEqual(l, r),
            "==" => Expression.Equal(l, r),
            _ => Expression.NotEqual(l, r),
        };

        private static NewExpression NewTuple(List<Expression> items)
        {
            items = items.Count > 7 ? [.. items.Take(7), NewTuple([.. items.Skip(7)])] : items;
            var type = Type.GetType($"System.ValueTuple`{items.Count}")!.MakeGenericType([.. items.Select(i => i.Type)]);
            return Expression.New(type.GetConstructors()[0], items);
        }

        private Expression ElabTag(Tag tag, Type? target, Dictionary<string, ParameterExpression> scope)
        {
            var def = target is { IsGenericType: true } ? target.GetGenericTypeDefinition() : target;
            var a = target is { IsGenericType: true } ? target.GetGenericArguments() : [];
            Expression Payload(Type type) => Coerce(Elab(tag.Payload ?? throw new DiagramException($"{tag.Kind} needs a value here"), type, scope), type);
            Expression Bare(Expression e) => tag.Payload is null ? e : throw new DiagramException($"{tag.Kind} takes no value for a {target!.Name}");
            return (tag.Kind, def) switch
            {
                ("None", _) when def == typeof(Option<>) => MakeCall("NoneOf", a),
                ("None", _) when target is null || target == typeof(None) || target == typeof(object) => Coerce(Expression.New(typeof(None)), target),
                ("Ok", _) when def == typeof(Result<,>) => MakeCall("Ok2", a, Payload(a[0])),
                ("Fail", _) when def == typeof(Result<,>) => MakeCall("Fail2", a, Payload(a[1])),
                ("Ok", _) when def == typeof(Result<>) => MakeCall("Ok1", a, Payload(a[0])),
                ("Fail", _) when def == typeof(Result<>) => MakeCall("Fail1", a, Payload(typeof(IEnumerable<string>))),
                ("Ok", _) when def == typeof(VoidResult) => Bare(MakeCall("Ok0", [])),
                ("Fail", _) when def == typeof(VoidResult) => MakeCall("Fail0", [], Payload(typeof(IEnumerable<string>))),
                ("Ok", _) when def == typeof(VoidResult<>) => Bare(MakeCall("OkV", a)),
                ("Fail", _) when def == typeof(VoidResult<>) => MakeCall("FailV", a, Payload(a[0])),
                ("Some", _) when def == typeof(Option<>) => MakeCall("Some", a, Payload(a[0])),
                ("T0" or "T1", _) when def == typeof(OneOf<,>) => Expression.Call(target!.GetMethod("From" + tag.Kind)!, Payload(a[tag.Kind == "T0" ? 0 : 1])),
                _ => throw new DiagramException($"{tag.Kind} can't be a {target?.Name ?? "value without a type"}"),
            };
        }

        private LambdaExpression ElabLambda(Lambda lambda, Type? target, Dictionary<string, ParameterExpression> scope, string? standIn)
        {
            var invoke = target?.GetMethod("Invoke") ?? throw new DiagramException($"a lambda can't be a {target?.Name ?? "value without a type"}");
            var ps = invoke.GetParameters();
            _ = ps.Length == lambda.Params.Count ? 0 : throw new DiagramException($"the lambda takes {lambda.Params.Count} parameter(s); {target.Name} takes {ps.Length}");
            var parameters = ps.Select((p, i) => Expression.Parameter(p.ParameterType, lambda.Params[i])).ToList();
            var inner = new Dictionary<string, ParameterExpression>(scope);
            parameters.ForEach(p => inner[p.Name!] = p);
            // An async lambda must fill a task-returning parameter; a plain one there must give a task itself.
            if (typeof(Task).IsAssignableFrom(invoke.ReturnType) && !(lambda.IsAsync || lambda.Body is TaskOf) || (lambda.IsAsync && !typeof(Task).IsAssignableFrom(invoke.ReturnType)))
            {
                throw new DiagramException($"{(lambda.IsAsync ? "an async lambda" : "a lambda")} can't be a {target.Name}");
            }

            var body = Coerce(Elab(lambda.Body, invoke.ReturnType == typeof(void) ? null : invoke.ReturnType, inner), invoke.ReturnType);
            return Expression.Lambda(target, Expression.Block(invoke.ReturnType, Record(standIn, parameters), body), parameters);
        }

        private LambdaExpression StandIn(string name, Type? target)
        {
            var invoke = target?.GetMethod("Invoke") ?? throw new DiagramException($"stand-in {name} can't be a {target?.Name ?? "value without a type"}");
            var parameters = invoke.GetParameters().Select(p => Expression.Parameter(p.ParameterType, p.Name)).ToList();
            var produce = Boxed(typeof(DiagramTests).GetMethod(nameof(Produce), BindingFlags.NonPublic | BindingFlags.Static)!, parameters, name, invoke.ReturnType);
            Expression body = invoke.ReturnType == typeof(void) ? Expression.Empty() : Expression.Convert(produce, invoke.ReturnType);
            return Expression.Lambda(target, Expression.Block(invoke.ReturnType, Record(name, parameters), body), parameters);
        }

        private MethodCallExpression Record(string? standIn, List<ParameterExpression> parameters) =>
            Expression.Call(Expression.Constant(rec), nameof(Recorder.Record), null,
                Expression.Constant(new[] { recordParam, standIn }.OfType<string>().ToArray()),
                Expression.Constant(parameters.Select(p => p.Type).ToArray()),
                Expression.NewArrayInit(typeof(object), parameters.Select(p => Expression.Convert(p, typeof(object)))));
    }
}
