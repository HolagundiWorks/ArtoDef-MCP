using Arto.Cad;
using System.Text.Json.Nodes;

namespace ArtoDef;

/// <summary>How an agent goes about drafting, detailing and presenting; served as a tool and as MCP prompts.</summary>
public sealed partial class Mcp
{
    private static readonly (string Name, string Title, string Text)[] Guides =
    [
        ("drafting", "Draft a plan", """
            1. get_drawing, then get_standards. Note the units, whether the project is metric or imperial, and what a typed number means (draftUnit).
               If the project system is not set and nothing is drawn, ask the user which, then: PROJECT project.system metric|imperial.
            2. Set the levels if there is more than one floor: LEVEL New First 3000, LEVEL Set Ground.
            3. Outer walls first as one closed run, on centre lines, choosing the wall type: WALL S WT1 0,0 9000,0 9000,6000 0,6000 C.
               Then inner walls, each starting and ending on another wall so the junctions clean up.
            4. Doors and windows: DOOR W <width> <middle on wall> <point on the swing side near the hinge>; WINDOW W <width> <middle>.
               Take widths from get_standards so codes match the schedules.
            5. Columns, beams and slab when asked: GRID, COLUMN, BEAM, SLAB x1,y1 x2,y2 (tab "Structural"). Stairs: STAIR.
               Lighting and power go in calls with tab "Electrical", fittings and pipes with tab "Plumbing", and the
               plot, planting and vehicles with tab "Site". get_guide "layers" lists where each thing belongs.
            6. ROOM and a point inside each room, with its name. Furniture and fittings from LIBRARY ?.
               Keep each section and elevation on its own level named Section-... or Elevation-..., never on a floor, and
               never draw legends or notes beside the plan: keep them with LEGEND Electrical|Plumbing|Air, or NOTE (title, then
               the text with \n between rows); ARTO Sheets places them on the sheets. Walls and columns are hatched by material
               by themselves (MATHATCH), so do not HATCH them.
            7. view_drawing to look, check_drawing to find gaps, fix, and tell the user what you assumed.
            Think in real sizes: rooms people can use, 900 (3') clear passages or wider, doors that do not clash.
            """),
        ("detailing", "Detail a drawing", """
            1. get_drawing and check_drawing. Fix free wall ends and openings outside walls before anything is annotated.
            2. "SIZING  Compact" (two spaces: the whole drawing), Cozy or Regular, picks a text height that reads (or TEXTSIZE).
            3. AUTODIM All gives the outer chains (openings, walls, overall). Add inner sizes with DIMLINEAR; DIMCONTINUE carries a chain on.
            4. Specifications: SPEC a code with its description, material, finish and make, and give walls and openings their codes (STANDARDS, WALLTYPE).
            5. TAG objects to say what they are; LEADER for notes; HATCH for materials; LINTEL and LEVELMARK where levels matter.
            6. SCHEDULE Openings, Finishes, Walls, Specifications, Areas places a table beside the plan. get_schedules reads them.
            7. SECTION and ELEVATION are generated from the plan; put them clear of it, then dimension their heights.
            8. view_drawing with a region to read details closely; text must not overlap lines or other text.
               Look at each tab on its own (view_drawing tab "Electrical") to see what that sheet will show.
            """),
        ("presentation", "Make a presentation drawing", """
            1. Rooms must be named (ROOM): the tints and area figures come from them.
            2. Furnish from LIBRARY ?, add planting and vehicles for a site, set NORTH.
            3. Turn off what a client does not need: LAYER OFF for working dimensions or grids (turn them back on afterwards).
            4. view_drawing with style "colour" and roomColours true; adjust until it reads at a glance.
            5. export_drawing to PNG or PDF, with a paper size and scale. Say where the file was written.
            The room colours are part of the picture only; they are not added to the drawing.
            """)
    ];

    private static JsonArray PromptList() => new(Guides.Select(g => (JsonNode)new JsonObject
    {
        ["name"] = g.Name, ["title"] = g.Title, ["description"] = g.Title + " in ArtoDef.",
        ["arguments"] = new JsonArray(new JsonObject { ["name"] = "brief", ["description"] = "What is wanted", ["required"] = false })
    }).ToArray());

    private static JsonObject PromptOf(string name, string brief)
    {
        var guide = Guides.FirstOrDefault(g => g.Name == name);
        if (guide.Name is null) throw new ArgumentException($"Unknown prompt {name}.");
        var text = $"{guide.Title} on the drawing open in ArtoDef.\n{(brief.Length > 0 ? $"The brief: {brief}\n" : "")}\nWork like this:\n{guide.Text}";
        return new JsonObject
        {
            ["description"] = guide.Title,
            ["messages"] = new JsonArray(new JsonObject
            {
                ["role"] = "user", ["content"] = new JsonObject { ["type"] = "text", ["text"] = text }
            })
        };
    }
}
