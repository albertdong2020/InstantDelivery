using System.Collections;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Runtime.Versioning;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

// Contract baseline for class libraries that have no HTTP surface yet.
//
//   record <golden-dir> <bin-dir> <assembly>...   write what the OLD assemblies look like
//   verify <golden-dir> <bin-dir> <assembly>...   compare the NEW assemblies with that
//
// The same idea as the HTTP baseline: record the old one, compare the new one,
// never judge whether it is "right". It loads the compiled assemblies, so how
// the source is written does not matter, only what comes out.
//
// This process only reads metadata; it never runs a line of the new code.
// Default values need a real object, so a child process ("defaults") makes
// those. If the new code ends that process, the defaults are missing: a
// difference, not a pass.
//
// Exit code: 0 = same, 1 = differs, 2 = could not compare.

if (args is ["defaults", var bin, var only])
{
    var target = new FolderContext(Path.GetFullPath(bin)).LoadFromAssemblyPath(Path.Combine(Path.GetFullPath(bin), only + ".dll"));
    var all = new JsonObject();
    foreach (var type in Contract.Types(target))
        if (Contract.Defaults(type) is { } values) all[Contract.Name(type)] = values;
    Console.WriteLine(all.ToJsonString());
    return 0;
}

if (args.Length < 4 || args[0] is not ("record" or "verify"))
{
    Console.Error.WriteLine("usage: record|verify <golden-dir> <bin-dir> <assembly>...");
    return 2;
}

var json = new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
var (mode, goldenDir, binDir) = (args[0], args[1], Path.GetFullPath(args[2]));
var context = new FolderContext(binDir);
var failed = false;

foreach (var name in args.Skip(3))
{
    var dll = Path.Combine(binDir, name + ".dll");
    if (!File.Exists(dll))
    {
        Console.Error.WriteLine($"{name}: no {dll}");
        return 2;
    }
    var assembly = context.LoadFromAssemblyPath(dll);
    JsonObject actual;
    try
    {
        actual = Contract.Of(assembly);
        foreach (var (type, values) in DefaultsFromChild(binDir, name))
            if (actual[type] is JsonObject known) known["defaults"] = values?.DeepClone();
    }
    catch (Exception e) when (e is ReflectionTypeLoadException or FileNotFoundException or FileLoadException or TypeLoadException)
    {
        Console.Error.WriteLine($"{name}: cannot read the assembly: {e.Message}");
        return 2;
    }

    var golden = Path.Combine(goldenDir, name + ".json");
    if (mode == "record")
    {
        Directory.CreateDirectory(goldenDir);
        File.WriteAllText(golden, actual.ToJsonString(json).ReplaceLineEndings("\n") + "\n");
        Console.WriteLine($"{name}: recorded {actual.Count} types -> {golden}");
        continue;
    }

    if (!File.Exists(golden))
    {
        Console.Error.WriteLine($"{name}: no golden file {golden}");
        return 2;
    }
    var diffs = new List<string>();
    Diff.Compare(JsonNode.Parse(File.ReadAllText(golden)), actual, "", diffs);

    // Only the new side has to be .NET: this is not part of the recorded contract.
    var want = Environment.GetEnvironmentVariable("CONTRACT_TFM") is { Length: > 0 } v ? v : ".NETCoreApp,Version=v11.0";
    var tfm = assembly.GetCustomAttribute<TargetFrameworkAttribute>()?.FrameworkName;
    if (tfm != want) diffs.Add($"target framework: expected {want}, got {tfm}");

    failed |= diffs.Count > 0;
    Console.WriteLine(diffs.Count == 0 ? $"{name}: same ({actual.Count} types)" : $"{name}: {diffs.Count} differences (golden -> new)");
    foreach (var d in diffs.Take(40)) Console.WriteLine("  " + d);
    if (diffs.Count > 40) Console.WriteLine($"  ... and {diffs.Count - 40} more");
}
return failed ? 1 : 0;

static JsonObject DefaultsFromChild(string binDir, string name)
{
    var start = new ProcessStartInfo("dotnet") { RedirectStandardOutput = true, StandardOutputEncoding = Encoding.UTF8 };
    foreach (var arg in new[] { typeof(Contract).Assembly.Location, "defaults", binDir, name }) start.ArgumentList.Add(arg);
    using var child = Process.Start(start)!;
    var text = child.StandardOutput.ReadToEnd();
    child.WaitForExit();
    try
    {
        if (child.ExitCode == 0 && JsonNode.Parse(text) is JsonObject values) return values;
    }
    catch (JsonException) { }
    Console.Error.WriteLine($"{name}: could not create its objects (exit {child.ExitCode})");
    return [];
}

/// <summary>Loads dependencies from the same folder, so old and new Newtonsoft.Json never mix.</summary>
internal sealed class FolderContext(string dir) : AssemblyLoadContext
{
    protected override Assembly? Load(AssemblyName name)
    {
        var path = Path.Combine(dir, name.Name + ".dll");
        return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
    }
}

internal static class Contract
{
    private const BindingFlags Declared =
        BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    public static IEnumerable<Type> Types(Assembly assembly) =>
        assembly.GetExportedTypes().OrderBy(t => t.FullName, StringComparer.Ordinal);

    public static JsonObject Of(Assembly assembly)
    {
        var result = new JsonObject();
        foreach (var type in Types(assembly))
            result[Name(type)] = type.IsEnum ? EnumOf(type) : TypeOf(type);
        return result;
    }

    private static JsonObject EnumOf(Type type)
    {
        var members = new JsonObject();
        foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.Static))
            members[field.Name] = new JsonObject
            {
                ["value"] = Convert.ToInt64(field.GetRawConstantValue()),
                ["attributes"] = Attributes(field),
            };
        return new JsonObject
        {
            ["kind"] = "enum of " + Name(Enum.GetUnderlyingType(type)),
            ["attributes"] = Attributes(type),
            ["members"] = members,
        };
    }

    private static JsonObject TypeOf(Type type)
    {
        var properties = new JsonObject();
        foreach (var p in type.GetProperties(Declared).OrderBy(p => p.Name, StringComparer.Ordinal))
            properties[p.Name] = new JsonObject
            {
                ["type"] = Name(p.PropertyType),
                ["get"] = p.GetMethod?.IsPublic ?? false,
                ["set"] = p.SetMethod is not { IsPublic: true } set ? "no"
                    : set.ReturnParameter.GetRequiredCustomModifiers().Any(t => t.Name == "IsExternalInit") ? "init" : "yes",
                ["required"] = p.GetCustomAttributesData().Any(a => a.AttributeType.Name == "RequiredMemberAttribute"),
                ["nullable"] = Nullability(p),
                ["attributes"] = Attributes(p),
            };
        var methods = type.GetMethods(Declared | BindingFlags.NonPublic)
            .Where(m => !m.IsSpecialName && (m.IsPublic || m.IsFamily))
            .Select(m => $"{Access(m)}{(m.IsStatic ? "static " : "")}{(m.IsVirtual ? "virtual " : "")}{Name(m.ReturnType)} {m.Name}({Parameters(m)})"
                         + string.Concat(Attributes(m).Select(a => " " + a)))
            .Concat(type.GetConstructors(Declared | BindingFlags.NonPublic).Where(c => !c.IsStatic && (c.IsPublic || c.IsFamily))
                .Select(c => $"{Access(c)}new({Parameters(c)})"))
            .Concat(type.GetFields(Declared).Select(f => $"field {(f.IsStatic ? "static " : "")}{Name(f.FieldType)} {f.Name}"))
            .Order(StringComparer.Ordinal);
        var result = new JsonObject
        {
            ["kind"] = type.IsInterface ? "interface" : type.IsValueType ? "struct"
                : type is { IsAbstract: true, IsSealed: true } ? "static class" : type.IsAbstract ? "abstract class" : "class",
            ["base"] = type.BaseType is { } b ? Name(b) : null,
            ["interfaces"] = new JsonArray([.. type.GetInterfaces().Select(Name).Order(StringComparer.Ordinal).Select(n => (JsonNode)n)]),
            ["attributes"] = Attributes(type),
            ["properties"] = properties,
            ["members"] = new JsonArray([.. methods.Select(m => (JsonNode)m)]),
        };
        return result;
    }

    private static string Access(MethodBase m) => m.IsPublic ? "" : "protected ";

    /// <summary>Names and default values count: callers use them. "this" makes it an extension method.</summary>
    private static string Parameters(MethodBase m) =>
        (m.GetCustomAttributesData().Any(a => a.AttributeType.Name == "ExtensionAttribute") ? "this " : "")
        + string.Join(", ", m.GetParameters().Select(p =>
            $"{Name(p.ParameterType)} {p.Name}{(p.HasDefaultValue ? $" = {p.RawDefaultValue ?? "null"}" : "")}"));

    /// <summary>
    /// Property values of a freshly created object. "= new AddressDto()" is
    /// behaviour: without it, a request that leaves the address out gets null.
    /// </summary>
    public static JsonObject? Defaults(Type type)
    {
        if (type.IsAbstract || type.ContainsGenericParameters || type.GetConstructor(Type.EmptyTypes) is null) return null;
        var instance = Activator.CreateInstance(type);
        var values = new JsonObject();
        foreach (var p in type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                     .Where(p => p.CanRead && p.GetIndexParameters().Length == 0).OrderBy(p => p.Name, StringComparer.Ordinal))
            values[p.Name] = p.GetValue(instance) switch
            {
                null => "null",
                string s => $"\"{s}\"",
                ICollection c => $"{c.Count} items",
                var v when v.GetType().IsPrimitive || v is decimal || v.GetType().IsEnum || v is DateTime
                    => FormattableString.Invariant($"{v}"),
                var v => "new " + Name(v.GetType()),
            };
        return values;
    }

    /// <summary>
    /// With &lt;Nullable&gt;enable, ASP.NET Core treats every non-nullable reference
    /// property as [Required]. The old code has no annotations ("Unknown").
    /// </summary>
    private static string? Nullability(PropertyInfo p) =>
        p.PropertyType.IsValueType ? null : new NullabilityInfoContext().Create(p).ReadState.ToString();

    private static JsonArray Attributes(MemberInfo member) =>
        [.. member.GetCustomAttributesData()
            .Where(a => a.AttributeType.Namespace != typeof(CompilerGeneratedAttribute).Namespace
                        && a.AttributeType.Name is not ("DefaultMemberAttribute" or "NullableAttribute" or "NullableContextAttribute"))
            .Select(a => $"{Name(a.AttributeType)}({string.Join(", ", a.ConstructorArguments.Select(Value).Concat(
                a.NamedArguments.OrderBy(n => n.MemberName, StringComparer.Ordinal).Select(n => $"{n.MemberName} = {Value(n.TypedValue)}")))})")
            .Order(StringComparer.Ordinal).Select(s => (JsonNode)s)];

    private static string Value(CustomAttributeTypedArgument arg) => arg.Value switch
    {
        null => "null",
        string s => $"\"{s}\"",
        Type t => $"typeof({Name(t)})",
        IEnumerable<CustomAttributeTypedArgument> items => $"[{string.Join(", ", items.Select(Value))}]",
        var v => FormattableString.Invariant($"{v}"),
    };

    /// <summary>Full name without assembly names: those differ between the frameworks and do not matter.</summary>
    public static string Name(Type type)
    {
        if (type.IsGenericParameter) return type.Name;
        if (type.IsArray) return Name(type.GetElementType()!) + "[]";
        var name = type.IsGenericType ? type.GetGenericTypeDefinition().FullName! : type.FullName ?? type.Name;
        return type.IsGenericType ? $"{name[..name.IndexOf('`')]}<{string.Join(", ", type.GetGenericArguments().Select(Name))}>" : name;
    }
}

internal static class Diff
{
    public static void Compare(JsonNode? a, JsonNode? b, string path, List<string> diffs)
    {
        if (JsonNode.DeepEquals(a, b)) return;
        if (a is JsonObject oa && b is JsonObject ob)
        {
            foreach (var key in oa.Select(p => p.Key).Union(ob.Select(p => p.Key)))
            {
                var at = path.Length == 0 ? key : $"{path} / {key}";
                if (!ob.ContainsKey(key)) diffs.Add($"{at}: missing");
                else if (!oa.ContainsKey(key)) diffs.Add($"{at}: extra");
                else Compare(oa[key], ob[key], at, diffs);
            }
            return;
        }
        if (a is JsonArray aa && b is JsonArray ab)
        {
            var (old, now) = (Texts(aa), Texts(ab));
            diffs.AddRange(old.Except(now).Select(s => $"{path}: missing {s}"));
            diffs.AddRange(now.Except(old).Select(s => $"{path}: extra {s}"));
            return;
        }
        diffs.Add($"{path}: {a?.ToJsonString() ?? "null"} -> {b?.ToJsonString() ?? "null"}");
    }

    private static List<string> Texts(JsonArray array) => [.. array.Select(n => n?.ToString() ?? "null")];
}
