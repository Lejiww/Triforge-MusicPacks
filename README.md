![Music packs](Package/banner.png)

# Music packs

**A fan-made mod for [Triforge](https://github.com/Lejiww/Triforge), with no link to Nintendo. There is no music in it: you bring your own packs.**

It plays music packs in place of the game's music: the MSU-1 and MSU Deluxe packs made for randomizers, or a folder of your own files.

- **One pack, or all of them shuffled**: each track then comes from a pack drawn at random.
- **Nothing is missing**: a track that no pack has keeps the game's music.
- **The change from one track to the next as you like it**: a cut, as in the game, or a fade from 0.25 to 4 seconds.
- **Every track heard from the menu**, without going to its place in the game.
- **MSU Deluxe**: a music for each area and each dungeon, when the pack has it.
- **Seven formats**, with their loop points: `.pcm` (MSU-1), `.opuz` (zelda3), `.flac`, `.ogg`, `.opus`, `.wav` and `.mp3`.

It asks for nothing on the Internet, and changes nothing in your saves.

## Get it

In Triforge's launcher, on the **Browse** page. It needs Triforge 1.0.0 or newer.

## First steps

1. In the launcher, open your profile's page, then **More** and **Open the folder**. Go to `Mods/MusicPacks/Packs`. The mod makes this folder the first
   time the game starts with it.
2. Put each pack there, extracted, in a folder of its own. The name of each file ends with the number of its track: `alttp_msu-2.pcm`, `my-pack-2.ogg`.
3. Start the game again, and choose the pack in **Options > Mods > Music packs**.

## The guide

Everything is explained in the **[wiki](https://github.com/Lejiww/Triforge-MusicPacks/wiki)**:

| Page | What you find there |
|---|---|
| [Adding packs](https://github.com/Lejiww/Triforge-MusicPacks/wiki/Adding-Packs) | Where the packs go, and how their files are named |
| [Choosing the music](https://github.com/Lejiww/Triforge-MusicPacks/wiki/Choosing-the-Music) | One pack, the shuffle, the volume |
| [Changes of track](https://github.com/Lejiww/Triforge-MusicPacks/wiki/Changes-of-Track) | The cut and the fades |
| [The list of tracks](https://github.com/Lejiww/Triforge-MusicPacks/wiki/Track-List) | The 34 tracks of the game and their numbers |
| [MSU Deluxe packs](https://github.com/Lejiww/Triforge-MusicPacks/wiki/MSU-Deluxe-Packs) | The number of each area, dungeon, house and cave |
| [Formats and loops](https://github.com/Lejiww/Triforge-MusicPacks/wiki/Formats-and-Loops) | Loop points, and how to make your own pack |
| [With the Randomizer](https://github.com/Lejiww/Triforge-MusicPacks/wiki/With-the-Randomizer) | The music of each dungeon and boss in the extended packs |

## Build it

You need the .NET SDK 9 or newer and Triforge on your computer (Windows, Linux or macOS):

```
git clone https://github.com/Lejiww/Triforge-MusicPacks
cd Triforge-MusicPacks
dotnet build
```

The first build asks where your Triforge is, and makes its own copy of it in `.triforge`. Then `dotnet run` plays the game with the mod, and
`dotnet publish -p:PublishProfile=Triforge` makes the mod's `.tfmod` file. [Building from source](https://github.com/Lejiww/Triforge-MusicPacks/wiki/Building-from-Source)
says the rest.

All of the code is in `src/MusicPacksMod.cs`. The sound itself is played by Triforge (`Game.Sound.UseMusicPack`,
[its documentation](https://github.com/Lejiww/Triforge/wiki/GameSound)).


## Questions, bugs, ideas

[Questions and problems](https://github.com/Lejiww/Triforge-MusicPacks/wiki/Questions-and-Problems) first, then the
[Discord server](https://discord.gg/kHYyqwqM4s) or the [issues](https://github.com/Lejiww/Triforge-MusicPacks/issues) of this repository.

## License

The code is under the MIT license, see [LICENSE](LICENSE). The music of a pack belongs to its authors.
