# Music packs

**A fan-made mod for [Triforge](https://github.com/Lejiww/Triforge), with no link to Nintendo. There is no music in it: you bring your own
packs.**

It plays music packs in place of the game's music: the MSU-1 and MSU Deluxe packs made for randomizers, or a folder of your own files. Play
one pack, or shuffle the tracks of all of them. A track that no pack has keeps the game's music.

## Get it

In Triforge's launcher, on the **Browse** page. It needs Triforge 1.0.0 or newer.

## Add your packs

1. In the launcher, open your profile's folder (the profile's page, **More**), then `Mods/MusicPacks/Packs`.
2. Put each pack there, in a folder of its own.
3. Start the game again.

The name of each file ends with the number of its track: `alttp_msu-2.pcm`, `my-pack-2.ogg`. The formats are `.pcm` (MSU-1), `.opuz` (zelda3),
`.flac`, `.ogg`, `.opus`, `.wav` and `.mp3`. A track goes back to its loop point: the one of the `.pcm` file, the `LOOPSTART` tag, or the
`smpl` chunk of a `.wav`.

| Track | Where | Track | Where |
|---|---|---|---|
| 1 | Title | 11 | File select |
| 2 | Hyrule Field | 12 | Soldiers |
| 3 | Rain | 16 | Hyrule Castle |
| 4 | Bunny | 17 | Light World dungeon |
| 5 | Lost Woods | 19 | Victory |
| 6 | Prologue | 20 | Sanctuary |
| 7 | Kakariko | 21 | Boss |
| 8 | Mirror warp | 22 | Dark World dungeon |
| 9 | Dark World | 33 | Ending |
| 10 | Master Sword | 34 | Credits |

From 35 on, the tracks are those of an MSU Deluxe pack: one for each area or dungeon.

## Use it

In **Options > Mods > Music packs**: the pack played or the shuffle, how one track gives way to the next (a cut as in the game, or a fade), and
a page for each pack to listen to its tracks.

It asks for nothing on the Internet.

## Build it

On Windows, with the .NET SDK 9 or newer and Triforge on your computer:

```
git clone https://github.com/Lejiww/Triforge-MusicPacks
cd Triforge-MusicPacks
dotnet build
```

The first build asks where your Triforge is, and makes its own copy of it in `.triforge`. Then `dotnet run` plays the game with the mod, and
`dotnet publish -p:PublishProfile=Triforge` makes the mod's `.tfmod` file, in `.triforge\Packages`.

All of it is in `src/MusicPacksMod.cs`. The sound itself is played by Triforge (`Game.Sound.UseMusicPack`,
[its documentation](https://github.com/Lejiww/Triforge/wiki/GameSound)).

A bug, an idea: the [Discord server](https://discord.gg/kHYyqwqM4s), or the issues of this repository.

## License

MIT, see [LICENSE](LICENSE).
