using System.Text.RegularExpressions;

namespace Readote;

public partial class NodeCollection
{
    public record class Attribute(string Content, string? Source = null);

    public Dictionary<string, Dictionary<string, List<Attribute>>> Nodes { get; set; } = [];

    public void LoadFromFile(string path)
    {
        List<string> currNodes = [];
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
            if (indent < currNodes.Count + 1)
            {
                currTag = null;
                if (indent < currNodes.Count)
                {
                    currNodes.RemoveRange(indent, currNodes.Count - indent);
                }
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

                currNodes.Add(match.Groups[1].Value[1..^1]);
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
                    var node = currNodes.Aggregate((a, b) => $"{a}:{b}");
                    _ = Nodes.TryAdd(node, []);
                    var tags = Nodes[node];

                    var tag = currTag ?? "[UNIVERSAL]";
                    _ = tags.TryAdd(tag, []);
                    var attrs = tags[tag];

                    foreach (var attr in lines[i].Split('\\'))
                    {
                        if (!string.IsNullOrWhiteSpace(attr))
                        {
                            attrs.Add(new(attr.Trim(), currSource ?? node));
                        }
                    }
                }
            }
        }
    }

    public IEnumerable<string> SearchNode(string? subStr)
        => subStr is null ? Nodes.Keys : Nodes.Keys.Where(key => key.Contains(subStr));

    public static void PrintTable(object obj, int indent, ConsoleColor? color = null)
    {
        if (color is null)
        {
            Console.WriteLine($"{new string(' ', indent * 4)}{obj}");
        }
        else
        {
            (var oldColor, Console.ForegroundColor) = (Console.ForegroundColor, color.Value);
            Console.WriteLine($"{new string(' ', indent * 4)}{obj}");
            Console.ForegroundColor = oldColor;
        }
    }

    public void PrintNode(string node, IEnumerable<string> keys, string? source = null)
    {
        bool predicate(Attribute attr) => (!keys.Any() || keys.All(attr.Content.Contains))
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
                    var texts = NodeRegex2().Replace(NodeRegex1().Replace(attr.Content, "$1"), "$1").Split('#');

                    PrintTable(SpecialSymbolRegex().Replace(texts[0].Trim(), "[$1]"), 2);

                    for (var i = 1; i < texts.Length; i++)
                    {
                        PrintTable(texts[i].Trim(), 2, ConsoleColor.DarkGreen);
                    }

                    PrintTable(string.Empty, 0);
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

    [GeneratedRegex(@"([+\-~])")]
    private static partial Regex SpecialSymbolRegex();

}
