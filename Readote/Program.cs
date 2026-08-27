using Readote;

NodeCollection nodeCollection = new();

DirectoryInfo cwd = new(Directory.GetCurrentDirectory());
foreach (var file in cwd.EnumerateFiles().Where(file => file.Name.EndsWith(".note.txt")))
{
    try
    {
        nodeCollection.LoadFromFile(file.Name);
    }
    catch (Exception)
    {
        Console.WriteLine($"""File "{file.Name}" has caused an exception.""");
        throw;
    }
}

if (args.Length == 0)
{
    Console.WriteLine("Usage: readote [ --all | --page | --list ] [ --tag key ] [ node ].");
    return;
}

string? myNode;
string[] flags;
if (args[^1].StartsWith("--") || (args.Length >= 2 && args[^2].Equals("--tag")))
{
    flags = args;
    myNode = null;
}
else
{
    flags = args[..^1];
    myNode = args[^1];
}

if (flags.Contains("--list"))
{
    foreach (var node in nodeCollection.Nodes.Keys)
    {
        NodeCollection.PrintTable(node, 0);
    }

    return;
}

var nodes = nodeCollection.SearchNode(myNode);
var keys = flags.Contains("--tag") ? [flags[flags.IndexOf("--tag") + 1]] : (string[])[];

if (flags.Contains("--all"))
{
    foreach (var node in nodes)
    {
        nodeCollection.PrintNode(node, keys);
    }

    foreach (var node in nodeCollection.Nodes.Keys.Except(nodes))
    {
        nodeCollection.PrintNode(node, [.. keys, myNode!]);
    }
}
else if (flags.Contains("--page"))
{
    foreach (var node in nodeCollection.Nodes.Keys)
    {
        foreach (var pageNode in nodes)
        {
            nodeCollection.PrintNode(node, keys, pageNode);
        }
    }
}
else
{
    foreach (var node in nodes)
    {
        nodeCollection.PrintNode(node, keys);
    }
}

