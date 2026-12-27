using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using SkiaSharp;

var utf8 = new UTF8Encoding(false);
using var input = new StreamReader(Console.OpenStandardInput(), utf8);
await using var output = new StreamWriter(Console.OpenStandardOutput(), utf8) { AutoFlush = true, NewLine = "\n" };

var fontFile = Path.Combine(AppContext.BaseDirectory, "NotoSans-Regular.ttf");
var server = new ArtoDef.Mcp(File.Exists(fontFile) ? SKTypeface.FromFile(fontFile) : null);

while (await input.ReadLineAsync() is { } line)
{
    JsonObject? request;
    try { request = JsonNode.Parse(line) as JsonObject; }
    catch (JsonException) { continue; }
    if (request is not null && server.Handle(request) is { } answer) await output.WriteLineAsync(answer.ToJsonString());
}
