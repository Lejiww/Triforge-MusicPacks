using Triforge.Api;

namespace MusicPacks;

/// <summary>
/// Music packs, as the randomizer community plays them (MSU-1 and MSU Deluxe packs): each folder of the mod's Packs
/// folder is a pack, its files named ...-N.ext with N the game's track (.pcm .opuz .flac .ogg .opus .wav .mp3). Play
/// the game's own music, one pack, or a shuffle: each track from a pack drawn at random among those that have it.
/// The mod's page brings packs in (<see cref="PackFolder"/>) and plays their tracks (<see cref="PacksPage"/>). A track no pack has
/// keeps the game's music.
/// </summary>
public sealed class MusicPacksMod : Mod
{
    public override string Id => "MusicPacks";
    public override string Name => "Music packs";
    public override Version Version => new(1, 3, 0);
    public override string Author => "Triforge";
    public override string Website => "https://github.com/Lejiww/Triforge-MusicPacks";
    public override string Description =>
        "Play the game with MSU-1 and MSU Deluxe music packs. Add a pack from the game, as you downloaded it (.zip, .7z, .rar or its folder), " +
        "in Options > Audio > Music packs. Then play one pack, or shuffle the tracks of all of them. You can hear each track there, and choose " +
        "how one gives way to the next: a cut as in the game, or a fade.";

    /// <summary>The choice that draws each track from a pack at random.</summary>
    public const string Shuffled = "*";

    private readonly Dictionary<int, string> _shuffled = new();
    private PackFolder _folder;
    private PacksPage _page;

    // The game's tracks, numbered as the MSU-1 packs (the ones known for sure; a Deluxe pack's 35+ are its areas'
    // and dungeons' own versions).
    private static readonly Dictionary<int, string> kTrackNames = new()
    {
        [1] = "Title", [2] = "Hyrule Field", [3] = "Rain", [4] = "Bunny", [5] = "Lost Woods", [6] = "Prologue",
        [7] = "Kakariko", [8] = "Mirror warp", [9] = "Dark World", [10] = "Master Sword", [11] = "File select",
        [12] = "Soldiers", [16] = "Hyrule Castle", [17] = "Light World dungeon", [19] = "Victory", [20] = "Sanctuary",
        [21] = "Boss", [22] = "Dark World dungeon", [33] = "Ending", [34] = "Credits",
    };

    internal static string TrackName(int t) => kTrackNames.TryGetValue(t, out var n) ? n : t >= 35 ? "An area's or a dungeon's own" : "";

    /// <summary>What is played: "" the game's music, <see cref="Shuffled"/>, else a pack's name.</summary>
    internal string Mode
    {
        get => Context.Settings.Get("Mode", "");
        set
        {
            Context.Settings.Set("Mode", value);
            Apply();
        }
    }

    // The changes of track: the kinds of fade and their lengths.
    internal static readonly string[] TransitionNames = { "Cut (as the game)", "Crossfade", "Fade out, then in", "Fade in" };
    internal static readonly double[] Durations = { 0.25, 0.5, 1, 1.5, 2, 3, 4 };

    internal int Transition
    {
        get => Math.Clamp(Context.Settings.Get("Transition", 1), 0, TransitionNames.Length - 1);
        set
        {
            Context.Settings.Set("Transition", value);
            ApplyTransition();
        }
    }

    internal int Duration
    {
        get => Math.Clamp(Context.Settings.Get("FadeLength", 2), 0, Durations.Length - 1);
        set
        {
            Context.Settings.Set("FadeLength", value);
            ApplyTransition();
        }
    }

    private void ApplyTransition() => Game.Sound.SetMusicPackTransition((MusicTransition)Transition, Durations[Duration]);

    // Its part on the server: none - the music each player hears is their own.
    public override void LoadServer(ModServer server) { }

    public override void Load(ModContext ctx)
    {
        _folder = new PackFolder(ctx.PathOf("Packs"), ctx.Log);
        _folder.Start();
        ctx.Log($"{_folder.Packs.Count} music pack(s): " + string.Join(", ", _folder.Packs.Select(p => $"{p.Name} ({p.Tracks.Count} tracks{(p.Deluxe ? ", Deluxe" : "")})")));
        Shuffle();
        ApplyTransition();
        Apply();
        _page = new PacksPage(this, _folder);
        _folder.Changed += () =>
        {
            Shuffle();
            Apply();
            _page.Refresh();
        };
        _folder.Added += pack =>
        {
            if (Mode != Shuffled)
                Mode = pack.Name;
            Say(pack.Name, $"This music pack is added: {pack.Count}.");
        };
        _folder.Told += () =>
        {
            if (_folder.IsProblem)
                Say("Music packs", _folder.Said);
        };
        _folder.Unpack();
        ctx.AddMenu("Add, choose and hear music packs", _page.Main);
        ctx.AddOption(OptionsPage.Audio, "Music packs", "Add a music pack (MSU-1), choose the one you hear, listen to its tracks.", _page.Main);
        Game.Events.Program.FileGiven.Subscribe(Given);
    }

    // On the screen of the game, when the mod's page is not there to say it.
    private void Say(string title, string text)
    {
        if (!_page.IsOpen)
            Game.Ui.Notifications.Show(null, 0, title, text);
    }

    // An archive or a folder dropped on the window: a music pack, if there is music in it.
    private void Given(FileGivenArgs e)
    {
        if (e.Handled || !_folder.Add(e.File))
            return;
        e.Handled = true;
        if (_folder.Adding != null)
            Say("Music packs", $"Adding {e.Name}...");
    }

    // Each track from a pack drawn among those that have it.
    private void Shuffle()
    {
        _shuffled.Clear();
        var rng = new Random();
        foreach (int t in _folder.Packs.SelectMany(p => p.Tracks.Keys).Distinct())
        {
            var have = _folder.Packs.Where(p => p.Tracks.ContainsKey(t)).ToList();
            _shuffled[t] = have[rng.Next(have.Count)].Tracks[t];
        }
    }

    internal void ShuffleAgain()
    {
        Shuffle();
        Apply();
    }

    private void Apply()
    {
        string mode = Mode;
        if (mode == Shuffled && _folder.Packs.Count > 0)
            Game.Sound.UseMusicPack(t => _shuffled.TryGetValue(t, out var f) ? f : null);
        else if (_folder.Packs.FirstOrDefault(p => p.Name == mode) is { } pack)
            Game.Sound.UseMusicPack(t => pack.Tracks.TryGetValue(t, out var f) ? f : null);
        else
            Game.Sound.UseMusicPack(null);
    }

    internal string Playing() =>
        Game.Sound.MusicPackFilePlaying is { } f ? $"You hear {Path.GetFileName(f)}, of {_folder.Packs.Where(p => f.StartsWith(p.Folder, StringComparison.Ordinal)).MaxBy(p => p.Folder.Length)?.Name}." : "";
}
