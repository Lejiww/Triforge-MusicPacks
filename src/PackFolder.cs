using Triforge.Api;

namespace MusicPacks;

/// <summary>
/// The mod's Packs folder. What is in it is looked at again while the mod's page is open, beside the game: a pack put there by hand
/// is seen without starting the game again. A .zip, a .7z or a .rar in it is unpacked, in a folder of the same name. <see cref="Add"/> brings
/// a pack from anywhere.
/// </summary>
internal sealed class PackFolder(string folder, Action<string> log)
{
    /// <summary>The packs' files as they are downloaded.</summary>
    public static readonly string[] Archives = { ".zip", ".7z", ".rar" };

    private readonly Dictionary<string, DateTime> _failed = new();   // archives of the folder that gave no pack, as they were
    private readonly Queue<PlayerFile> _next = new();   // given while another was being added
    private Task<List<Pack>> _looking;
    private long _looked;

    public string Folder => folder;
    public List<Pack> Packs { get; private set; } = new();

    /// <summary>What is being added, null: nothing.</summary>
    public FileUnpacking Adding { get; private set; }

    /// <summary>What was done last, for the page; <see cref="IsProblem"/>: it did not go well.</summary>
    public string Said { get; private set; } = "";
    public bool IsProblem { get; private set; }

    /// <summary>The packs are others than before.</summary>
    public event Action Changed;
    /// <summary>The player added this pack.</summary>
    public event Action<Pack> Added;
    /// <summary>There is something new in <see cref="Said"/>.</summary>
    public event Action Told;

    private void Tell(string what, bool problem = false)
    {
        (Said, IsProblem) = (what, problem);
        if (what.Length != 0)
            log(what);
        Told?.Invoke();
    }

    /// <summary>Something to say on the page.</summary>
    public void Say(string what) => Tell(what, true);

    /// <summary>The packs there are, when the game starts.</summary>
    public void Start()
    {
        Directory.CreateDirectory(folder);
        // (left by a game closed while it unpacked one)
        foreach (string half in Directory.GetDirectories(folder, "*.part"))
            try { Directory.Delete(half, true); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { log(ex.Message); }
        Packs = Read();
        foreach (string dir in Directory.GetDirectories(folder).Where(d => Packs.All(p => p.Folder != d)))
            log($"{Path.GetFileName(dir)}: no music file named ...-N (N the track), skipped");
    }

    private List<Pack> Read()
    {
        var packs = Directory.GetDirectories(folder).Where(d => !d.EndsWith(".part", StringComparison.OrdinalIgnoreCase))
            .OrderBy(d => d, StringComparer.OrdinalIgnoreCase).Select(d => Pack.In(d)).Where(p => p != null).ToList();
        if (Pack.In(folder, loose: true) is { } loose)
            packs.Add(loose);
        return packs;
    }

    /// <summary>Looks at the folder again, once a second at most: called at each frame of the page.</summary>
    public void Look()
    {
        if (_looking is { IsCompleted: true })
        {
            if (_looking.IsCompletedSuccessfully)
                Take(_looking.Result);
            _looking = null;
            Unpack();
        }
        if (_looking != null || Adding != null || Environment.TickCount64 - _looked < 1000)
            return;
        _looked = Environment.TickCount64;
        _looking = Task.Run(Read);
    }

    private void Take(List<Pack> packs)
    {
        if (packs.Count == Packs.Count && packs.Zip(Packs).All(p => p.First.Same(p.Second)))
            return;
        Packs = packs;
        Changed?.Invoke();
    }

    /// <summary>An archive put in the folder by hand: unpacked beside it (one still being copied waits).</summary>
    public void Unpack()
    {
        if (Adding != null)
            return;
        foreach (var file in new DirectoryInfo(folder).EnumerateFiles().Where(f => Archives.Contains(f.Extension.ToLowerInvariant()) && !f.Name.StartsWith('.')))
        {
            if (Directory.Exists(Path.Combine(folder, Name(file.Name))) || DateTime.UtcNow - file.LastWriteTimeUtc < TimeSpan.FromSeconds(3) && DateTime.UtcNow >= file.LastWriteTimeUtc
                || _failed.TryGetValue(file.Name, out var when) && when == file.LastWriteTimeUtc || !Readable(file.FullName))
                continue;
            _failed[file.Name] = file.LastWriteTimeUtc;   // (taken away by Remove)
            Add(PlayerFile.FromPath(file.FullName));
            return;
        }
    }

    private static bool Readable(string file)
    {
        try
        {
            using var _ = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    private static string Name(string file)
    {
        string name = Archives.Contains(Path.GetExtension(file).ToLowerInvariant()) ? Path.GetFileNameWithoutExtension(file) : file;
        name = string.Concat(name.Select(c => c < ' ' || "<>:\"/\\|?*".Contains(c) ? '-' : c)).Trim(' ', '.');
        return name.Length == 0 ? "Music pack" : name;
    }

    /// <summary>Brings a pack in, from the file or the folder the player chose; false: it is not one.</summary>
    public bool Add(PlayerFile file)
    {
        if (!file.IsFolder && !Archives.Contains(file.Kind))
            return false;
        string name = Name(file.Name);
        if (Adding != null)
        {
            _next.Enqueue(file);
            Tell($"{file.Name} comes after {Adding.File.Name}.");
        }
        else if (Directory.Exists(Path.Combine(folder, name)))
            Tell($"There is a pack named {name} already. To add it again, remove that one first.", true);
        else
        {
            Adding = file.Unpack(Path.Combine(folder, name), inside => Pack.TrackOf(inside) > 0 ? inside : null, Over);
            if (_next.Count == 0 && !IsProblem)
                Tell("");
        }
        return true;
    }

    private void Over(FileUnpacking work)
    {
        Adding = null;
        End(work);
        if (_next.TryDequeue(out var next))
            Add(next);
    }

    private void End(FileUnpacking work)
    {
        if (work.IsCancelled)
        {
            Tell($"{work.File.Name} was not added.");
            return;
        }
        if (work.Error != null)
        {
            Tell($"{work.File.Name}: {work.Error}", true);
            return;
        }
        Take(Read());
        if (Packs.FirstOrDefault(p => p.Folder == work.Folder) is not { } pack)
        {
            Tell(work.Names.Any(n => Archives.Contains(Path.GetExtension(n).ToLowerInvariant()))
                ? $"{work.File.Name} holds other archives. Unpack it, then add the one with the music."
                : $"No music in {work.File.Name}. A pack holds files named like alttp_msu-1.pcm, alttp_msu-2.pcm...", true);
            return;
        }
        Tell($"{pack.Name} is added: {pack.Count}.");
        Added?.Invoke(pack);
    }

    /// <summary>Takes a pack away, its files and the archive it came from when that is in the folder too.</summary>
    public void Remove(Pack pack)
    {
        Take(Packs.Where(p => p != pack).ToList());
        (_looking, _looked) = (null, Environment.TickCount64 + 3000);   // (not seen again while it goes)
        Task.Run(() =>
        {
            for (int i = 0; ; i++)
                try
                {
                    if (pack.Loose)
                        foreach (string file in Directory.GetFiles(folder).Where(f => Pack.TrackOf(f) > 0))
                            File.Delete(file);
                    else if (Directory.Exists(pack.Folder))
                        Directory.Delete(pack.Folder, true);
                    foreach (string file in Directory.GetFiles(folder).Where(f => Archives.Contains(Path.GetExtension(f).ToLowerInvariant()) && Name(Path.GetFileName(f)) == pack.Name))
                        File.Delete(file);
                    return;
                }
                // (the track that was playing is let go a moment later)
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    if (i == 20)
                    {
                        log($"{pack.Name}: {ex.Message}");
                        return;
                    }
                    Thread.Sleep(100);
                }
        });
        Tell($"{pack.Name} is removed.");
    }
}
