using Arto.Cad;
using System.Text.Json.Nodes;

namespace ArtoDef;

/// <summary>
/// How an agent's work lands where a person's would: each discipline has a tab, each tab draws on a layer, and each
/// kind of object has its own layer.
/// </summary>
public sealed partial class Mcp
{
    private static readonly Dictionary<string, string> LayerUse = new(StringComparer.OrdinalIgnoreCase)
    {
        ["A-WALL"] = "walls", ["A-DOOR"] = "doors", ["A-GLAZ"] = "windows", ["A-COLS"] = "columns", ["A-FLOR"] = "floors and finishes",
        ["A-FURN"] = "furniture", ["A-STRS"] = "stairs", ["A-ROOF"] = "roof", ["A-CLNG"] = "ceiling", ["A-ROOM"] = "rooms",
        ["A-ELEV"] = "elevations", ["A-SECT"] = "sections", ["A-LIFT"] = "lifts", ["A-DEMO"] = "to be demolished", ["A-EXIST"] = "existing",
        ["A-ANNO-TEXT"] = "text and leaders", ["A-ANNO-DIMS"] = "dimensions", ["A-ANNO-PATT"] = "hatching", ["A-ANNO-TTLB"] = "title block",
        ["A-ANNO-SYMB"] = "annotation symbols", ["A-ANNO-SECT"] = "section marks", ["A-ANNO-NOTE"] = "notes", ["A-GRID"] = "column grid",
        ["A-GRID-IDEN"] = "grid marks", ["A-LEVL"] = "level lines", ["S-COLS"] = "structural columns", ["S-BEAM"] = "beams",
        ["S-LINT"] = "lintels", ["S-FOOT"] = "footings", ["E-LITE"] = "lighting and switches", ["E-POWR"] = "power points",
        ["P-FIXT"] = "sanitary fittings", ["P-PIPE"] = "pipes and drains", ["M-HVAC"] = "air conditioning", ["L-SITE"] = "site and landscape",
        ["C-PROP"] = "property boundary", ["0"] = "block contents", ["S-SLAB"] = "slabs", ["A-HRAL"] = "railings",
        ["A-CASE"] = "counters and cabinets", ["A-ANNO-TAG"] = "tags", ["A-ANNO-SCHD"] = "schedule tables"
    };

    private static string LayerGuide() =>
        "The drawing has one set of layers, and tabs that show a discipline's part of it:\n" +
        string.Join('\n', Disciplines.Tabs.Where(t => t.Layer.Length > 0).Select(t =>
            $"- {t.Name} tab ({t.Title}): draws on {t.Layer}; shows " +
            string.Join(", ", LayerMap.Standard.Where(l => Disciplines.Shows(t.Name, l.Name)).Select(l => l.Name)))) +
        "\n\nWhat goes on each layer:\n" + string.Join('\n', LayerMap.Standard.Where(l => LayerUse.ContainsKey(l.Name)).Select(l => $"- {l.Name}: {LayerUse[l.Name]}")) +
        """


        Slabs go to S-SLAB, railings to A-HRAL, counters and cabinets to A-CASE, tags to A-ANNO-TAG, schedule tables to
        A-ANNO-SCHD. Walls, doors, windows, rooms, columns, beams, stairs, grids, dimensions, text, leaders and LIBRARY symbols go to
        their own layers by themselves. LINE, PLINE, RECTANG, CIRCLE, ARC, ELLIPSE, SPLINE and INSERT go to the current
        layer, so give run_commands a tab or a layer for them: tab "Electrical" for wiring, tab "Plumbing" for pipes,
        layer "A-FURN" for loose furniture drawn by hand, layer "L-SITE" for planting. Give level for another floor.
        Put each discipline in its own call with its tab. LAYER Set inside a script changes the layer for what follows.
        """;

    /// <summary>Opens the tab, layer and level asked for while the lines run, then puts back what the user had.</summary>
    private static Func<Drawing, Action>? Where(Drawing drawing, JsonObject arguments)
    {
        string Given(string name) => arguments[name]?.GetValue<string>()?.Trim() ?? "";
        var (tabName, layerName, levelName) = (Given("tab"), Given("layer"), Given("level"));
        if (tabName.Length + layerName.Length + levelName.Length == 0) return null;
        var tab = tabName.Length == 0 ? null : Disciplines.Tabs.FirstOrDefault(t => t.Name.Equals(tabName, StringComparison.OrdinalIgnoreCase))
            ?? throw new ArgumentException($"tab is one of {string.Join(", ", Disciplines.Tabs.Select(t => t.Name))}.");
        var layer = layerName.Length == 0 ? null
            : drawing.Layers.FirstOrDefault(l => l.Name.Equals(layerName, StringComparison.OrdinalIgnoreCase))
            ?? LayerMap.Standard.FirstOrDefault(l => l.Name.Equals(layerName, StringComparison.OrdinalIgnoreCase))
            ?? throw new ArgumentException($"There is no layer {layerName}; make it with LAYER New, or use a standard one.");
        var level = levelName.Length == 0 ? null
            : drawing.Levels.FirstOrDefault(l => l.Name.Equals(levelName, StringComparison.OrdinalIgnoreCase))?.Name
            ?? throw new ArgumentException($"There is no level {levelName}.");
        return d =>
        {
            var (hadTab, hadLayer, hadLevel) = (d.Tab, d.CurrentLayer, d.CurrentLevel);
            if (tab is not null) Disciplines.Open(d, tab);
            if (layer is not null)
            {
                if (d.Layers.All(l => !l.Name.Equals(layer.Name, StringComparison.OrdinalIgnoreCase))) d.Layers.Add(layer);
                d.CurrentLayer = layer.Name;
            }
            if (level is not null) d.CurrentLevel = level;
            return () => (d.Tab, d.CurrentLayer, d.CurrentLevel) = (hadTab, hadLayer, hadLevel);
        };
    }

    /// <summary>Where the new objects went, and a word on any that look to be in the wrong place.</summary>
    private static string Placed(Drawing drawing, IReadOnlyList<Entity> added)
    {
        if (added.Count == 0) return "";
        var lines = added.GroupBy(e => e.Layer, StringComparer.OrdinalIgnoreCase).Select(g =>
        {
            var tabs = Disciplines.Tabs.Where(t => t.Layer.Length > 0 && Disciplines.Shows(t.Name, g.Key)).Select(t => t.Name);
            return $"{g.Key}: {g.Count()} (tabs: {string.Join(", ", tabs)})";
        });
        var loose = added.Count(e => e.Layer.Equals("A-WALL", StringComparison.OrdinalIgnoreCase) && e is LineEntity or PolyEntity or CircleEntity or ArcEntity);
        return $"\nPlaced on {string.Join("; ", lines)}" + (loose > 0
            ? $"\n{loose} plain lines or curves are on A-WALL. If they are not walls, undo and give run_commands a tab or layer."
            : "");
    }
}
