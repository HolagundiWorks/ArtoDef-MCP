using Arto.Cad;

namespace ArtoDef;

public sealed partial class Mcp
{
    private const long LargestFile = 200 * 1024 * 1024;

    private static string Full(string path, params string[] kinds)
    {
        if (!Path.IsPathFullyQualified(path)) throw new ArgumentException("Give the full path of the file.");
        if (!kinds.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase))
            throw new ArgumentException($"The file must end in {string.Join(" or ", kinds)}.");
        return Path.GetFullPath(path);
    }

    private string Open(string path)
    {
        var full = Full(path, ".dxf", ".dwg");
        var info = new FileInfo(full);
        if (!info.Exists) throw new ArgumentException($"There is no file {full}.");
        if (info.Length > LargestFile) throw new ArgumentException("The file is too large.");
        var dwg = info.Extension.Equals(".dwg", StringComparison.OrdinalIgnoreCase);
        DxfLoad load;
        try { load = dwg ? DwgImport.Read(full) : Dxf.Read(File.ReadAllBytes(full)); }
        // A damaged file can fail inside the readers in any way, and the server has to stay up.
        catch (Exception exception) { throw new InvalidDataException($"{info.Name} could not be read: {exception.Message}"); }
        current = Fresh(load.Drawing);
        // A DWG is not written back, so it has to be saved under a new .dxf name.
        file = dwg ? null : full;
        return $"Opened {info.Name}: {load.Drawing.Entities.Count} objects.";
    }

    private string Save(string? path)
    {
        var target = string.IsNullOrWhiteSpace(path)
            ? file ?? throw new ArgumentException("Give a path ending in .dxf.")
            : Full(path, ".dxf");
        var own = string.Equals(target, file, StringComparison.OrdinalIgnoreCase);
        if (!own && File.Exists(target)) throw new ArgumentException($"{target} is already there. Choose another name.");
        if (own && File.Exists(target)) File.Copy(target, target + ".bak", true);
        Dxf.Save(current.Drawing, target);
        file = target;
        return $"Saved {target}";
    }
}
