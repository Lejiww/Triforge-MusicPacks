using System.Text.RegularExpressions;
using Triforge.Api;

namespace MusicPacks;

/// <summary>A music pack: its name, where it is, the file of each of its tracks.</summary>
internal sealed record Pack(string Name, string Folder, SortedDictionary<int, string> Tracks, long Bytes)
{
    /// <summary>The areas and the dungeons have their own tracks.</summary>
    public bool Deluxe => Tracks.Keys.Any(t => t >= 35);

    /// <summary>"40 tracks", for the player.</summary>
    public string Count => Tracks.Count == 1 ? "1 track" : $"{Tracks.Count} tracks";

    /// <summary>The files put in the packs' folder itself, in no folder of their own: a pack too, whose files are the only ones it has there.</summary>
    public bool Loose { get; init; }

    private static readonly Regex TrackFile = new(@"(-?)(\d+)(\.[a-z0-9]+)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>The kinds of files a track is in, the preferred one first.</summary>
    public static readonly string[] Formats = Game.Sound.MusicPackFormats.ToArray();

    /// <summary>The track a file is, by the number at the end of its name (alttp_msu-2.pcm: 2); 0: none.</summary>
    public static int TrackOf(string file) => Read(file).Track;

    // (its number, how good its kind is, written "-2" as the packs' are and not "alt2")
    private static (int Track, int Format, bool Named) Read(string file)
    {
        string name = Path.GetFileName(file);
        if (name.StartsWith('.') || TrackFile.Match(name) is not { Success: true } m || !int.TryParse(m.Groups[2].Value, out int t) || t is < 1 or >= 0xf0)
            return default;
        int format = Array.IndexOf(Formats, m.Groups[3].Value.ToLowerInvariant());
        return format < 0 ? default : (t, format, m.Groups[1].Length != 0);
    }

    /// <summary>The pack of that folder, null when no music is in it.</summary>
    public static Pack In(string folder, bool loose = false)
    {
        var files = new List<(string Path, string In, int Track, int Format, bool Named, long Bytes)>();
        foreach (var f in new DirectoryInfo(folder).EnumerateFiles("*", new EnumerationOptions { RecurseSubdirectories = !loose, IgnoreInaccessible = true, MaxRecursionDepth = 8 }))
            if (Read(f.Name) is { Track: > 0 } r)
                files.Add((f.FullName, f.DirectoryName!, r.Track, r.Format, r.Named, f.Length));
        if (files.Count == 0)
            return null;
        // the folder with the most tracks is the pack; the others inside (other versions of some tracks) only bring what it lacks
        string main = files.GroupBy(f => f.In).OrderByDescending(g => g.Select(f => f.Track).Distinct().Count()).ThenBy(g => g.Key.Length).ThenBy(g => g.Key, StringComparer.Ordinal).First().Key;
        var tracks = new SortedDictionary<int, string>();
        foreach (var f in files.OrderBy(f => f.In != main).ThenBy(f => !f.Named).ThenBy(f => f.Format).ThenBy(f => f.Path, StringComparer.OrdinalIgnoreCase))
            tracks.TryAdd(f.Track, f.Path);
        return new Pack(loose ? "Files in the packs' folder" : Path.GetFileName(folder), folder, tracks, files.Sum(f => f.Bytes)) { Loose = loose };
    }

    /// <summary>The same files: nothing changed since.</summary>
    public bool Same(Pack other) => Name == other.Name && Bytes == other.Bytes && Tracks.SequenceEqual(other.Tracks);
}
