# ArtoDef MCP development rules

- The server is in `src/ArtoDef.Mcp`. `draft/` is the ARTO-Draft repository: change the engine there, then update the pointer.
- Never write over a file the server did not open or save. Only JSON-RPC goes to standard output.
- Keep user drawings and client data out of tests and commits. Run `dotnet test ArtoDefMcp.slnx`.
