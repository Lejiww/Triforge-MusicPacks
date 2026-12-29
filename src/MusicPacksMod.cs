using System.Text.RegularExpressions;
using Triforge.Api;

namespace MusicPacks;

/// <summary>
/// Music packs, as the randomizer community plays them (MSU-1 and MSU Deluxe packs): each folder of the mod's Packs
/// folder is a pack, its files named ...-N.ext with N the game's track (.pcm .opuz .flac .ogg .opus .wav .mp3). Play
/// the game's own music, one pack, or "Shuffle": each track from a pack drawn at random among those that have it.
/// The tracks of a pack can be heard in the mod's page. A track no pack has keeps the game's music.
/// </summary>
public sealed class MusicPacksMod : Mod
{
    public override string Id => "MusicPacks";
    public override string Name => "Music packs";
    public override Version Version => new(1, 2, 1);
    public override string Author => "Triforge";
    public override string Website => "https://github.com/Lejiww/Triforge-MusicPacks";
    public override string Description =>
        "MSU-1 / MSU Deluxe music packs: drop each pack's folder in the mod's Packs folder (alttp_msu-N.pcm files, or " +
        ".opuz .flac .ogg .opus .wav .mp3), then play one pack or shuffle the tracks of all of them. Listen to the " +
        "tracks in the mod's page. Changes of track: a cut as in the game, or a fade of your choice.";

    private sealed record Pack(string Name, SortedDictionary<int, string> Tracks)
    {
        public bool Deluxe => Tracks.Keys.Any(t => t >= 35);
    }

    private readonly List<Pack> _packs = new();
    private readonly Dictionary<int, string> _shuffled = new();
    private ModContext _ctx;
    private string _folder = "";

    // The game's tracks, numbered as the MSU-1 packs (the ones known for sure; a Deluxe pack's 35+ are its areas'
    // and dungeons' own versions).
    private static readonly Dictionary<int, string> kTrackNames = new()
    {
        [1] = "Title", [2] = "Hyrule Field", [3] = "Rain", [4] = "Bunny", [5] = "Lost Woods", [6] = "Prologue",
        [7] = "Kakariko", [8] = "Mirror warp", [9] = "Dark World", [10] = "Master Sword", [11] = "File select",
        [12] = "Soldiers", [16] = "Hyrule Castle", [17] = "Light World dungeon", [19] = "Victory", [20] = "Sanctuary",
        [21] = "Boss", [22] = "Dark World dungeon", [33] = "Ending", [34] = "Credits",
    };

    private static string TrackName(int t) =>
        kTrackNames.TryGetValue(t, out var n) ? n : t >= 35 ? "Deluxe: an area's / dungeon's own" : "";

    // The choice: "" the game's music, "*" shuffle, else a pack's name.
    private string Mode
    {
        get => _ctx.Settings.Get("Mode", "");
        set => _ctx.Settings.Set("Mode", value);
    }

    // The changes of track: the kinds of fade and their lengths.
    private static readonly string[] kTransitionNames = { "Cut (as the game)", "Crossfade", "Fade out, then in", "Fade in" };
    private static readonly double[] kDurations = { 0.25, 0.5, 1, 1.5, 2, 3, 4 };

    private int Transition
    {
        get => Math.Clamp(_ctx.Settings.Get("Transition", 1), 0, kTransitionNames.Length - 1);
        set => _ctx.Settings.Set("Transition", value);
    }

    private int Duration
    {
        get => Math.Clamp(_ctx.Settings.Get("FadeLength", 2), 0, kDurations.Length - 1);
        set => _ctx.Settings.Set("FadeLength", value);
    }

    private void ApplyTransition() =>
        Game.Sound.SetMusicPackTransition((MusicTransition)Transition, kDurations[Duration]);

    // Its part on the server: none - the music each player hears is their own.
    public override void LoadServer(ModServer server) { }

    public override void Load(ModContext ctx)
    {
        _ctx = ctx;
        _folder = ctx.PathOf("Packs");
        Directory.CreateDirectory(_folder);
        var formats = Game.Sound.MusicPackFormats.ToList();
        var trackFile = new Regex(@"(\d+)(\.[a-z0-9]+)$", RegexOptions.IgnoreCase);
        foreach (var dir in Directory.GetDirectories(_folder).OrderBy(d => d, StringComparer.OrdinalIgnoreCase))
        {
            var tracks = new SortedDictionary<int, string>();
            foreach (var file in Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories))
            {
                if (trackFile.Match(Path.GetFileName(file)) is not { Success: true } m || !int.TryParse(m.Groups[1].Value, out int t)
                    || t is < 1 or >= 0xf0)
                    continue;
                int rank = formats.IndexOf(m.Groups[2].Value.ToLowerInvariant());
                if (rank < 0)
                    continue;
                // several formats of one track: the preferred one (formats' order)
                if (!tracks.TryGetValue(t, out var had) || rank < formats.IndexOf(Path.GetExtension(had).ToLowerInvariant()))
                    tracks[t] = file;
            }
            if (tracks.Count > 0)
                _packs.Add(new Pack(Path.GetFileName(dir), tracks));
            else
                ctx.LogWarning($"{Path.GetFileName(dir)}: no music file named ...-N (N the track), skipped");
        }
        ctx.Log($"{_packs.Count} music pack(s): " + string.Join(", ", _packs.Select(p => $"{p.Name} ({p.Tracks.Count} tracks{(p.Deluxe ? ", Deluxe" : "")})")));
        Shuffle();
        ApplyTransition();
        Apply();
        ctx.AddMenu("Music", BuildMenu);
    }

    // Each track from a pack drawn among those that have it.
    private void Shuffle()
    {
        _shuffled.Clear();
        var rng = new Random();
        foreach (int t in _packs.SelectMany(p => p.Tracks.Keys).Distinct())
        {
            var have = _packs.Where(p => p.Tracks.ContainsKey(t)).ToList();
            _shuffled[t] = have[rng.Next(have.Count)].Tracks[t];
        }
    }

    private void Apply()
    {
        string mode = Mode;
        if (mode == "*" && _packs.Count > 0)
            Game.Sound.UseMusicPack(t => _shuffled.TryGetValue(t, out var f) ? f : null);
        else if (_packs.FirstOrDefault(p => p.Name == mode) is { } pack)
            Game.Sound.UseMusicPack(t => pack.Tracks.TryGetValue(t, out var f) ? f : null);
        else
            Game.Sound.UseMusicPack(null);
    }

    private static string Playing() =>
        Game.Sound.MusicPackFilePlaying is { } f ? $"Now playing: {Path.GetFileName(Path.GetDirectoryName(f))} / {Path.GetFileName(f)}" : "";

    private ModMenu BuildMenu()
    {
        var names = new List<string> { "The game's music" };
        names.AddRange(_packs.Select(p => p.Name));
        if (_packs.Count > 1)
            names.Add("Shuffle (all packs)");
        int Current()
        {
            string m = Mode;
            if (m == "*" && _packs.Count > 1) return names.Count - 1;
            int i = _packs.FindIndex(p => p.Name == m);
            return i < 0 ? 0 : i + 1;
        }
        var menu = new ModMenu("Music packs", $"{_packs.Count} pack(s)")
            .Choice("Music", names.ToArray(), Current, i =>
                {
                    Mode = i == 0 ? "" : _packs.Count > 1 && i == names.Count - 1 ? "*" : _packs[i - 1].Name;
                    Apply();
                },
                help: "The game's own music, one pack, or Shuffle: each track from a pack drawn at random among those that " +
                      "have it. A track a pack lacks keeps the game's music. Changes at once.")
            .Button("Shuffle again", () => { Shuffle(); Apply(); },
                help: "Draws every track again (Shuffle is drawn anew each time the game starts).",
                enabled: () => Mode == "*")
            .Text(() => Mode == "" ? "Playing the game's music."
                : Mode == "*" ? $"Shuffle: {_shuffled.Count} tracks from {_packs.Count} packs."
                : _packs.FirstOrDefault(p => p.Name == Mode) is { } p ? $"{p.Name}: {p.Tracks.Count} tracks{(p.Deluxe ? " (MSU Deluxe: areas and dungeons have their own)" : "")}." : "")
            .Text(Playing)
            .Header("Changes of track")
            .Choice("Transition", kTransitionNames, () => Transition, i => { Transition = i; ApplyTransition(); },
                help: "How one track gives way to the next: a cut as the game does, a crossfade (both heard a moment), " +
                      "the old one fading out then the new one fading in, or the new one fading in. Fanfares (an item, " +
                      "a victory) always start at once. With a fade, the music goes on through a change of place (a door, " +
                      "a dungeon's entrance): no silence between the two tracks.")
            .Choice("Fade length", kDurations.Select(d => $"{d:0.##} s").ToArray(), () => Duration,
                i => { Duration = i; ApplyTransition(); },
                help: "How long the fade lasts (for a fade out then in: both halves together). Try it in Listen below.",
                enabled: () => Transition != 0);
        if (_packs.Count > 0)
            menu.Header("Listen");
        foreach (var pack in _packs)
            menu.Submenu($"Listen to {pack.Name}", () => ListenMenu(pack),
                help: "Every track of the pack: choose one to hear it (the game stays paused). Leaving stops it.");
        return menu
            .Header("Adding packs")
            .Text("Put each pack in a folder of its own in Mods/MusicPacks/Packs, in the profile's folder (the launcher opens it: " +
                  "the profile's page, More). Its files are named ...-1, ...-2... (alttp_msu-1.pcm, " +
                  "ALttP-msu-Deluxe-1.pcm...), in .pcm (MSU-1), .opuz (zelda3), .flac, .ogg, .opus, .wav or .mp3. " +
                  "Then start the game again. Loop points: the .pcm's, LOOPSTART tags, a .wav's smpl chunk.");
    }

    private ModMenu ListenMenu(Pack pack)
    {
        var m = new ModMenu($"Listen: {pack.Name}", $"{pack.Tracks.Count} tracks");
        m.OnClose = Game.Sound.StopPreview;
        m.KeepsSound = true;   // the track chosen is heard, the game paused
        m.Button("Stop", Game.Sound.StopPreview, help: "Stops the track playing here (the game's music comes back after the menus).");
        m.Text(Playing);
        foreach (var (t, file) in pack.Tracks)
        {
            string label = $"{t,3}  {TrackName(t)}".TrimEnd() + $"   ({Path.GetExtension(file).TrimStart('.')})";
            m.Button(label, () => Game.Sound.PreviewMusic(file), help: Path.GetFileName(file));
        }
        return m;
    }
}
