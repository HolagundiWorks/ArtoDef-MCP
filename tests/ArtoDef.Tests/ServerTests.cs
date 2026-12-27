using Xunit;
using System.Text.Json.Nodes;

namespace ArtoDef.Tests;

public sealed class ServerTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("artodef-").FullName;

    public void Dispose() => Directory.Delete(folder, true);

    private static (bool Error, string Text) Call(Mcp server, string tool, JsonObject? arguments = null)
    {
        var reply = server.Handle(new JsonObject
        {
            ["jsonrpc"] = "2.0", ["id"] = 1, ["method"] = "tools/call",
            ["params"] = new JsonObject { ["name"] = tool, ["arguments"] = arguments ?? [] }
        })!["result"]!;
        return ((bool)reply["isError"]!, (string)reply["content"]![0]!["text"]!);
    }

    private static JsonObject Draw() => new() { ["commands"] = new JsonArray("WALL T 230 0,0 6000,0 6000,4000 0,4000 C") };

    private static JsonObject At(string path) => new() { ["path"] = path };

    [Fact]
    public void A_drawing_is_made_saved_and_opened_again()
    {
        var server = new Mcp();
        Assert.False(Call(server, "run_commands", Draw()).Error);
        var path = Path.Combine(folder, "plan.dxf");
        Assert.False(Call(server, "save_drawing", At(path)).Error);
        var other = new Mcp();
        Assert.False(Call(other, "open_drawing", At(path)).Error);
        Assert.Contains("WALL", Call(other, "list_entities").Text, StringComparison.OrdinalIgnoreCase);
        Assert.False(Call(other, "save_drawing").Error);
        Assert.True(File.Exists(path + ".bak"));
    }

    [Fact]
    public void Saving_never_takes_the_place_of_another_file()
    {
        var path = Path.Combine(folder, "kept.dxf");
        File.WriteAllText(path, "not mine");
        Assert.True(Call(new Mcp(), "save_drawing", At(path)).Error);
        Assert.Equal("not mine", File.ReadAllText(path));
    }

    [Fact]
    public void Bad_paths_and_damaged_files_are_refused()
    {
        var damaged = Path.Combine(folder, "damaged.dwg");
        File.WriteAllText(damaged, "nonsense");
        var server = new Mcp();
        Assert.True(Call(server, "open_drawing", At("plan.dxf")).Error);
        Assert.True(Call(server, "open_drawing", At(damaged)).Error);
        Assert.True(Call(server, "save_drawing", At(Path.Combine(folder, "a.txt"))).Error);
        Assert.True(Call(server, "export_drawing", new() { ["name"] = "a", ["format"] = "png" }).Error);
    }
}
