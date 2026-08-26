using System.Text.RegularExpressions;

Dictionary<string, Dictionary<string, List<Attribute>>> nodes = [];

DirectoryInfo cwd = new(Directory.GetCurrentDirectory());
foreach (var file in cwd.EnumerateFiles().Where(file => file.Name.EndsWith(".note.txt")))
{
    Stack<string> currTargets = [];
    string? currSource = null, currTag = null;

    var lines = File.ReadAllLines(file.Name);
    for (var i = 0; i < lines.Length; i++)
    {
        // empty
        if (string.IsNullOrWhiteSpace(lines[i]))
        {
            continue;
        }

        lines[i] = lines[i].Replace("\t", "    ");

        // whitespace
        var indent = lines[i].ToList().FindIndex(c => !c.Equals(' ')) / 4;
        while (indent < currTargets.Count)
        {
            _ = currTargets.Pop();
        }

        if (indent < currTargets.Count + 1)
        {
            currTag = null;
        }

        // / Page=[...]
        // / End
        var match = Regex.Match(lines[i], @"/ *(\w+)(?:=(\[.*?\]|{.*?}))?");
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
        match = Regex.Match(lines[i], @"(\[.*?\]|{.*?}):");
        if (match.Success)
        {
            if (!string.IsNullOrWhiteSpace(lines[i][..match.Index]))
            {
                throw new FormatException();
            }

            currTargets.Push(match.Groups[1].Value[1..^1]);
            lines[i] = lines[i].Replace(match.Value, null);
        }

        if (currTargets.Count > 0)
        {
            // (...)
            match = Regex.Match(lines[i], @"\((.*?)\)");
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
                var target = currTargets.Peek();
                _ = nodes.TryAdd(target, []);
                var tags = nodes[target];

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

if (args.Length == 0)
{
    Console.WriteLine("Usage: readote [ --all | --page ] [ --tag key ] target.");
    return;
}

string? myTarget;
string[] flags;
if (args[^1].StartsWith("--") || (args.Length >= 2 && args[^2].Equals("--tag")))
{
    flags = args;
    myTarget = null;
}
else
{
    flags = args[..^1];
    myTarget = args[^1];
}

var keys = flags.Contains("--tag") ? [flags[flags.IndexOf("--tag") + 1]] : (string[])[];

if (flags.Contains("--all"))
{
    if (myTarget is null)
    {
        foreach (var target in nodes.Keys)
        {
            PrintTarget(target, keys);
        }
    }
    else
    {
        PrintTarget(myTarget, keys);
        foreach (var target in nodes.Keys)
        {
            if (!target.Equals(myTarget))
            {
                PrintTarget(target, [.. keys, myTarget]);
            }
        }
    }
}
else if (flags.Contains("--page"))
{
    if (myTarget is null)
    {
        Console.WriteLine("Invalid page identifier.");
    }
    else
    {
        PrintTarget(myTarget, keys);
        foreach (var target in nodes.Keys)
        {
            if (!target.Equals(myTarget))
            {
                PrintTarget(target, keys, myTarget);
            }
        }
    }
}
else
{
    if (myTarget is null)
    {
        foreach (var target in nodes.Keys)
        {
            PrintTarget(target, keys);
        }
    }
    else
    {
        PrintTarget(myTarget, keys);
    }
}

static void PrintTable(object obj, int indent)
    => Console.WriteLine($"{new string(' ', indent * 4)}{obj}");

void PrintTarget(string target, string[]? keys = null, string? source = null)
{
    bool predicate(Attribute attr) => (keys is null || keys.All(attr.Content.Contains))
            && (source is null || (attr.Source is not null && attr.Source.Equals(source)));

    var tags = nodes.TryGetValue(target, out var value) ? value
        : nodes.First(node =>
        {
            if (node.Key.Contains(target))
            {
                target = node.Key;
                return true;
            }

            return false;
        }).Value;
    if (!tags.Any(pairs => pairs.Value.Exists(predicate)))
    {
        return;
    }

    PrintTable(target, 0);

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
                PrintTable(attr.Content, 2);
            }
        });
    }
}

public record class Attribute(string Content, string? Source = null);
