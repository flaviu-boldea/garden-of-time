using System.Reflection;
using System.Text.RegularExpressions;
using Xunit.Abstractions;

namespace GardenOfTime.Tests.Specs;

public class SpecCoverageTests(ITestOutputHelper output)
{
    private static readonly Regex CriterionLine =
        new(@"^\s*\d+\.\s+\*\*(?<id>GOT-\d+\.\d+)\*\*\s*(?<draft>\[draft\])?", RegexOptions.Compiled);

    private record Criterion(string Id, bool Draft, string File);

    private static string SpecsDir()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "specs");
            // Marker file avoids matching the case-insensitive tests/.../Specs source folder.
            if (File.Exists(Path.Combine(candidate, "_template.md"))) return candidate;
        }
        throw new DirectoryNotFoundException("specs/ folder not found above " + AppContext.BaseDirectory);
    }

    private static List<Criterion> ReadCriteria() =>
        Directory.GetFiles(SpecsDir(), "*.md")
            .Where(f => !Path.GetFileName(f).StartsWith('_') && !Path.GetFileName(f).Equals("README.md", StringComparison.OrdinalIgnoreCase))
            .OrderBy(f => f, StringComparer.Ordinal)
            .SelectMany(f => File.ReadLines(f)
                .Select(l => CriterionLine.Match(l))
                .Where(m => m.Success)
                .Select(m => new Criterion(m.Groups["id"].Value, m.Groups["draft"].Success, Path.GetFileName(f))))
            .ToList();

    private static HashSet<string> TestedIds() =>
        typeof(SpecCoverageTests).Assembly.GetTypes()
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static))
            .SelectMany(m => m.GetCustomAttributes<SpecAttribute>())
            .Select(a => a.Id)
            .ToHashSet(StringComparer.Ordinal);

    [Fact]
    public void Every_spec_criterion_has_a_linked_test_and_every_linked_test_has_a_criterion()
    {
        var criteria = ReadCriteria();
        var tested = TestedIds();
        var problems = new List<string>();

        Assert.NotEmpty(criteria);

        foreach (var dup in criteria.GroupBy(c => c.Id).Where(g => g.Count() > 1))
            problems.Add($"DUPLICATE id {dup.Key} in {string.Join(", ", dup.Select(c => c.File))}");

        var implemented = criteria.Where(c => tested.Contains(c.Id)).Select(c => c.Id).Distinct().ToList();
        var pending = criteria.Where(c => c.Draft && !tested.Contains(c.Id)).Select(c => c.Id).ToList();
        var missing = criteria.Where(c => !c.Draft && !tested.Contains(c.Id)).ToList();
        var staleDrafts = criteria.Where(c => c.Draft && tested.Contains(c.Id)).Select(c => c.Id).ToList();
        var unknown = tested.Except(criteria.Select(c => c.Id)).OrderBy(x => x).ToList();

        output.WriteLine($"IMPLEMENTED ({implemented.Count}): {string.Join(", ", implemented)}");
        output.WriteLine($"PENDING draft ({pending.Count}): {string.Join(", ", pending)}");
        output.WriteLine($"MISSING ({missing.Count}): {string.Join(", ", missing.Select(c => c.Id))}");

        problems.AddRange(missing.Select(c => $"MISSING test for {c.Id} ({c.File}); add [Spec(\"{c.Id}\")] or mark it [draft]"));
        problems.AddRange(unknown.Select(id => $"UNKNOWN spec id {id} referenced by a test but not defined in specs/*.md"));
        problems.AddRange(staleDrafts.Select(id => $"STALE draft {id} already has a test; remove the [draft] marker"));

        Assert.True(problems.Count == 0,
            "Spec/test mismatch:\n  " + string.Join("\n  ", problems) +
            $"\nImplemented: {string.Join(", ", implemented)}\nPending: {string.Join(", ", pending)}");
    }
}
