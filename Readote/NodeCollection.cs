using System.Text.RegularExpressions;

namespace Readote;

public partial class NodeCollection
{
    public record class Attribute(string Content, string? Source = null);

    public Dictionary<string, Dictionary<string, List<Attribute>>> Nodes { get; set; } = [];

    public void LoadFromFile(string path)
    {
        Stack<string> currNodes = [];
        string? currSource = null, currTag = null;

        var lines = File.ReadAllLines(path);
        for (var i = 0; i < lines.Length; i++)
        {
            // empty
            if (string.IsNullOrWhiteSpace(lines[i]) || lines[i].StartsWith('#'))
            {
                continue;
            }

            lines[i] = lines[i].Replace("\t", "    ");

            // white-space
            var indent = WhiteSpaceRegex().Match(lines[i]).Value.Length / 4;
            while (indent < currNodes.Count)
            {
                _ = currNodes.Pop();
            }

            if (indent < currNodes.Count + 1)
            {
                currTag = null;
            }

            // / Page=[...]
            // / End
            var match = DirectiveRegex().Match(lines[i]);
            if (match.Success)
            {
                if (lines[i].Trim().Length > match.Value.Length)
                {
                    throw new FormatException();
                }

                if (match.Groups[1].Value.Equals("Page"))
                {
                    currSource = match.Groups[2].Value[1..^1];
                    continue;
                }
                else if (match.Groups[1].Value.Equals("End"))
                {
                    currSource = null;
                    continue;
                }
            }

            // [...]: or {...}:
            match = NodeDefinitionRegex().Match(lines[i]);
            if (match.Success)
            {
                if (!string.IsNullOrWhiteSpace(lines[i][..match.Index]))
                {
                    throw new FormatException();
                }

                currNodes.Push(match.Groups[1].Value[1..^1]);
                lines[i] = lines[i].Replace(match.Value, null);
            }

            if (currNodes.Count > 0)
            {
                // (...)
                match = TagRegex().Match(lines[i]);
                if (match.Success)
                {
                    if (!string.IsNullOrWhiteSpace(lines[i][..match.Index]))
                    {
                        throw new FormatException();
                    }

                    currTag = match.Groups[1].Value;
                    lines[i] = lines[i].Replace(match.Value, null);
                }

                // ... \ ...
                if (!string.IsNullOrWhiteSpace(lines[i]))
                {
                    var node = currNodes.Peek();
                    _ = Nodes.TryAdd(node, []);
                    var tags = Nodes[node];

                    var tag = currTag ?? "[COMMON]";
                    _ = tags.TryAdd(tag, []);
                    var attrs = tags[tag];

                    foreach (var attr in lines[i].Split('\\'))
                    {
                        attrs.Add(new(attr.Trim(), currSource));
                    }
                }
            }
        }
    }

    public IEnumerable<string> SearchNode(string? subStr)
        => subStr is null ? Nodes.Keys : Nodes.Keys.Where(key => key.Contains(subStr));

    public static void PrintTable(object obj, int indent)
        => Console.WriteLine($"{new string(' ', indent * 4)}{obj}");

    public void PrintNode(string node, IEnumerable<string>? keys = null, string? source = null)
    {
        bool predicate(Attribute attr) => (keys is null || keys.All(attr.Content.Contains))
                && (source is null || (attr.Source is not null && attr.Source.Equals(source)));

        var tags = Nodes[node];
        if (!tags.Values.Any(tag => tag.Exists(predicate)))
        {
            return;
        }

        PrintTable(node, 0);

        foreach ((var tag, var attrs) in tags)
        {
            if (!attrs.Exists(predicate))
            {
                continue;
            }

            PrintTable(tag, 1);
            attrs.ForEach(attr =>
            {
                if (predicate(attr))
                {
                    PrintTable(NodeRegex2().Replace(NodeRegex1().Replace(attr.Content, "$1"), "$1"), 2);
                }
            });
        }
    }

    [GeneratedRegex(@"^ *")]
    private static partial Regex WhiteSpaceRegex();

    [GeneratedRegex(@"/ *(\w+)(?:=(\[.*?\]|{.*?}))?")]
    private static partial Regex DirectiveRegex();

    [GeneratedRegex(@"(\[.*?\]|{.*?}):")]
    private static partial Regex NodeDefinitionRegex();

    [GeneratedRegex(@"\((.*?)\)")]
    private static partial Regex TagRegex();

    [GeneratedRegex(@"\[(.*?)\]")]
    private static partial Regex NodeRegex1();

    [GeneratedRegex(@"{(.*?)}")]
    private static partial Regex NodeRegex2();
}
