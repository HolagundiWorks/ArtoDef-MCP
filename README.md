# ArtoDef MCP

An MCP server that drafts 2D architectural drawings without any window. Claude, or another MCP client, opens a DXF or
DWG, draws with AutoCAD-style command lines, looks at the result and saves a DXF.

It is forked from the server built into [ARTO Draft](https://github.com/HolagundiWorks/ARTO-Draft) and uses Draft's
drawing engine, linked here as the `draft` submodule. ARTO Draft's own server, which draws in the open window, is
unchanged; changes to one server do not reach the other.

## Build

Needs Windows and the .NET 10 SDK.

```powershell
git clone --recurse-submodules https://github.com/HolagundiWorks/ArtoDef-MCP.git
```

```powershell
dotnet publish src/ArtoDef.Mcp -c Release -o publish
```

## Connect Claude Code

```powershell
claude mcp add artodef -- "C:\path\to\publish\artodef-mcp.exe"
```

## Tools

| Tool | What it does |
| --- | --- |
| `new_drawing`, `open_drawing`, `save_drawing` | Start, open (DXF or DWG) and save (DXF) |
| `get_drawing`, `get_standards`, `list_entities`, `get_schedules`, `get_guide` | Read the drawing and how to draft |
| `run_commands`, `undo`, `redo` | Draw with command lines |
| `check_drawing`, `view_drawing` | Find what is missing; a picture |
| `export_drawing` | PNG or PDF into a `Presentation` folder beside the saved drawing |

## What it can touch

It reads and writes wherever the path given to it points, as your Windows user. It writes over only the DXF it opened or
saved itself, keeping a `.bak` copy of what was there. A DWG is never written; save it under a new `.dxf` name. The
client's online service receives what it reads from your drawing.

Developed by Holagundi Works · [office@hcworks.in](mailto:office@hcworks.in) · Made in Hosapete 🇮🇳

## Licence

Apache 2.0; see [LICENSE](LICENSE), [NOTICE](NOTICE) and [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
