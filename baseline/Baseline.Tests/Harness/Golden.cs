using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Baseline.Tests.Harness;

/// <summary>
/// Golden files: what the old API answered, saved once, compared on every run.
///
/// A golden file holds the status code and the body. In record mode the file
/// is (re)written; in verify mode a mismatch fails the test, writes
/// NAME.actual.json next to the golden file, and lists the first differences.
///
/// ignore: property names (any depth, case-insensitive) whose value changes
/// between runs for reasons that are not behaviour, e.g. a timestamp set to
/// "now". Each one you add hides that field from the comparison forever, so
/// add a reason in the test.
/// </summary>
public static class Golden
{
    private const string Ignored = "<ignored>";
    private static readonly JsonSerializerOptions Pretty = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, // keep Polish letters readable
    };

    public static async Task Check(string name, HttpResponseMessage resp, params string[] ignore)
    {
        var actual = await Snapshot(resp, ignore);
        var rel = name.Replace('/', Path.DirectorySeparatorChar);
        var file = Path.Combine(Settings.GoldenDir, rel + ".json");
        var actualFile = Path.Combine(Settings.GoldenDir, rel + ".actual.json");

        if (Settings.Recording)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            await File.WriteAllTextAsync(file, actual.ToJsonString(Pretty) + "\n");
            File.Delete(actualFile);
            return;
        }

        if (!File.Exists(file))
            Assert.Fail($"No golden file {name}.json. Run once with BASELINE_MODE=record against the OLD API.");

        var expected = JsonNode.Parse(await File.ReadAllTextAsync(file));
        if (JsonNode.DeepEquals(expected, actual))
        {
            File.Delete(actualFile);
            return;
        }

        await File.WriteAllTextAsync(actualFile, actual.ToJsonString(Pretty) + "\n");
        var diffs = new List<string>();
        Diff(expected, actual, "$", diffs);
        Assert.Fail($"{name}: answer differs from the golden file ({diffs.Count} shown, max 10).\n"
                    + string.Join("\n", diffs) + $"\nFull answer: {actualFile}");
    }

    private static async Task<JsonObject> Snapshot(HttpResponseMessage resp, string[] ignore)
    {
        var text = await resp.Content.ReadAsStringAsync();
        JsonNode? body;
        try
        {
            body = text.Length == 0 ? null : JsonNode.Parse(text);
        }
        catch (JsonException)
        {
            body = JsonValue.Create(text); // HTML error page etc.: compare as text
        }
        if (body is not null && ignore.Length > 0)
            Mask(body, new HashSet<string>(ignore, StringComparer.OrdinalIgnoreCase));
        return new JsonObject { ["status"] = (int)resp.StatusCode, ["body"] = body };
    }

    private static void Mask(JsonNode node, HashSet<string> ignore)
    {
        switch (node)
        {
            case JsonObject obj:
                foreach (var key in obj.Select(p => p.Key).ToList())
                {
                    if (ignore.Contains(key)) obj[key] = Ignored;
                    else if (obj[key] is { } child) Mask(child, ignore);
                }
                break;
            case JsonArray arr:
                foreach (var child in arr)
                    if (child is not null) Mask(child, ignore);
                break;
        }
    }

    private static void Diff(JsonNode? a, JsonNode? b, string path, List<string> diffs)
    {
        if (diffs.Count >= 10 || JsonNode.DeepEquals(a, b)) return;
        if (a is JsonObject oa && b is JsonObject ob)
        {
            foreach (var key in oa.Select(p => p.Key).Union(ob.Select(p => p.Key)))
            {
                if (!ob.ContainsKey(key)) diffs.Add($"  {path}.{key}: missing in new answer");
                else if (!oa.ContainsKey(key)) diffs.Add($"  {path}.{key}: extra in new answer");
                else Diff(oa[key], ob[key], $"{path}.{key}", diffs);
                if (diffs.Count >= 10) return;
            }
            return;
        }
        if (a is JsonArray aa && b is JsonArray ab)
        {
            if (aa.Count != ab.Count) diffs.Add($"  {path}: {aa.Count} items before, {ab.Count} now");
            for (var i = 0; i < Math.Min(aa.Count, ab.Count) && diffs.Count < 10; i++)
                Diff(aa[i], ab[i], $"{path}[{i}]", diffs);
            return;
        }
        diffs.Add($"  {path}: {Short(a)} -> {Short(b)}");
    }

    private static string Short(JsonNode? n)
    {
        var s = n?.ToJsonString() ?? "null";
        return s.Length <= 80 ? s : s[..77] + "...";
    }
}
