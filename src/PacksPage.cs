using Triforge.Api;

namespace MusicPacks;

/// <summary>The mod's page: adding a pack, the packs' folder, the music to hear, each pack with its tracks, the changes of track.</summary>
internal sealed class PacksPage(MusicPacksMod mod, PackFolder folder)
{
    private int _version;   // the page's lines are made again when it changes

    /// <summary>The page is open: what is done is said on it.</summary>
    public bool IsOpen { get; private set; }

    public void Refresh() => _version++;

    public ModMenu Main()
    {
        IsOpen = true;
        var packs = folder.Packs;
        var menu = new ModMenu("Music packs", packs.Count switch { 0 => "No pack yet", 1 => "1 pack", var n => $"{n} packs" })
        {
            KeepsSound = true,   // (what is chosen is heard at once)
            OnClose = () => IsOpen = false,
        }.RemadeWhen(() => (_version, folder.Adding != null), Main);
        if (folder.Adding is { } adding)
            menu.Button("Stop adding it", adding.Cancel, help: "Nothing of it is kept.")
                .Text(() => $"Adding {adding.File.Name}: {(int)(adding.Progress * 100)}%");
        else
            menu.Screen("Add a music pack...", Choose,
                help: "Choose the pack as you downloaded it: a .zip, .7z or .rar file, or its folder. It is put in its place and you hear it at once." +
                      (OperatingSystem.IsAndroid() ? "" : "\n\nYou can also drop it on the game's window."));
        menu.Screen("Open the packs' folder", OpenFolder,
                help: $"The folder where your packs are. A folder, a .zip, a .7z or a .rar you put in it shows here by itself.\n\n{folder.Folder}")
            .Text(() =>
            {
                folder.Look();
                return folder.Said;
            })
            .Header("The music you hear");
        var (names, modes) = Choices();
        menu.Choice("Music", names, () => Math.Max(0, Array.IndexOf(modes, mod.Mode)), i => mod.Mode = modes[i],
            help: "The game's own music, one of your packs, or a shuffle: each track comes from a pack drawn at random. A track that a pack does not have keeps the game's music.");
        if (packs.Count > 1)
            menu.Button("Shuffle again", mod.ShuffleAgain, help: "Draws all the tracks again. They are also drawn each time the game starts.", enabled: () => mod.Mode == MusicPacksMod.Shuffled);
        menu.Text(mod.Playing)
            .Header("Your packs");
        if (packs.Count == 0)
            menu.Text("There is none yet: add one with the first line of this page.");
        foreach (var pack in packs)
            menu.Submenu($"{pack.Name}  ({pack.Count})", () => Of(pack), help: "Hear its tracks, play the game with it, or remove it.");
        return menu.Header("Changes of track")
            .Choice("Transition", MusicPacksMod.TransitionNames, () => mod.Transition, i => mod.Transition = i,
                help: "How one track gives way to the next: a cut as the game does, a crossfade (both are heard for a moment), the old one fading out and then the new one fading in, " +
                      "or the new one fading in. With a fade, the music goes on through a door. An item found or a victory always starts at once.")
            .Choice("Fade length", MusicPacksMod.Durations.Select(d => FormattableString.Invariant($"{d:0.##} s")).ToArray(), () => mod.Duration, i => mod.Duration = i,
                help: "How long the fade lasts. For a fade out then in: the two together.", enabled: () => mod.Transition != 0)
            .Header("Making a pack")
            .Text("A pack is a folder of music files whose names end with the number of the track: alttp_msu-1.pcm, alttp_msu-2.pcm... " +
                  "They can be .pcm (MSU-1), .opuz, .flac, .ogg, .opus, .wav or .mp3.");
    }

    private (string[] Names, string[] Modes) Choices()
    {
        var all = new List<(string Name, string Mode)> { ("The game's music", "") };
        all.AddRange(folder.Packs.Select(p => (p.Name, p.Name)));
        if (folder.Packs.Count > 1)
            all.Add(("Shuffle (all packs)", MusicPacksMod.Shuffled));
        return (all.Select(c => c.Name).ToArray(), all.Select(c => c.Mode).ToArray());
    }

    private void Choose() => Game.Ui.Files.Choose("Choose a music pack", PackFolder.Archives, file => folder.Add(file), Pack.Formats);

    private void OpenFolder()
    {
        if (!mod.Context.OpenFolder("Packs"))
            folder.Say($"Nothing here can show a folder. Your packs are in {folder.Folder}");
    }

    // A pack: played with, its tracks heard one by one, removed.
    private ModMenu Of(Pack pack)
    {
        ModMenu menu = null;
        menu = new ModMenu(pack.Name, $"{pack.Count}{(pack.Deluxe ? ", MSU Deluxe" : "")}, {Math.Max(1, pack.Bytes >> 20)} MB")
        {
            KeepsSound = true,
            OnClose = Game.Sound.StopPreview,
        };
        menu.Button("Play the game with it", () => mod.Mode = pack.Name, enabled: () => mod.Mode != pack.Name,
                help: pack.Deluxe ? "It is an MSU Deluxe pack: the areas and the dungeons have music of their own." : "A track it does not have keeps the game's music.")
            .Submenu("Remove it...", () => Leaving(pack, menu), help: "Deletes its files from the packs' folder.")
            .Header("Hear a track")
            .Button("Stop", Game.Sound.StopPreview, help: "Stops the track you hear here.")
            .Text(mod.Playing);
        foreach (var (t, file) in pack.Tracks)
            menu.Button($"{t}  {MusicPacksMod.TrackName(t)}".TrimEnd(), () => Game.Sound.PreviewMusic(file), help: Path.GetFileName(file));
        return menu;
    }

    private ModMenu Leaving(Pack pack, ModMenu page)
    {
        ModMenu menu = null;
        menu = new ModMenu($"Remove {pack.Name}?")
            .Text(pack.Loose ? $"The music files that are in the packs' folder itself ({pack.Count}) are deleted. This cannot be undone."
                : $"Its folder and its {Math.Max(1, pack.Bytes >> 20)} MB of music are deleted from the packs' folder. This cannot be undone.")
            .Button("Keep it", () => menu.Close())
            .Button("Remove it", () =>
            {
                Game.Sound.StopPreview();
                folder.Remove(pack);
                menu.Close();
                page.Close();
            });
        return menu;
    }
}
