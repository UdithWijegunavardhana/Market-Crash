using System.Linq;
using MarketCrash.Audio;
using UnityEditor;
using UnityEngine;

namespace MarketCrash.EditorTools
{
    /// <summary>Gathers every recording in one SoundBank, and adds the objects that play them.</summary>
    public static class AudioBuilder
    {
        private const string Folder = "Assets/MarketCrash/Audio/";
        private const float LongClipSeconds = 30f;
        private const float HenSeconds = 2.4f;

        public static Soundscape Build(Transform world)
        {
            NatureSounds.Build();
            var bank = ScriptableObject.CreateInstance<SoundBank>();
            bank.effects = new[]
            {
                Effect(Sound.Tap, 0.35f, "tap"),
                Effect(Sound.Refuse, 0.4f, "refuse"),
                Effect(Sound.Confirm, 0.35f, "confirm"),
                Effect(Sound.Plant, 0.7f, "plant_1", "plant_2"),
                Effect(Sound.Harvest, 0.8f, "harvest_1", "harvest_2", "harvest_3"),
                Effect(Sound.Coins, 0.7f, "coins_1", "coins_2"),
                Effect(Sound.Build, 0.7f, "build_1", "build_2"),
                Effect(Sound.Bell, 0.4f, "bell"),
                Effect(Sound.LevelUp, 0.5f, "level_up"),
                Effect(Sound.Hen, 0.5f, "hens"),
                Effect(Sound.Sheep, 0.4f, "sheep_1", "sheep_2"),
                Effect(Sound.Cow, 0.55f, "cow_1", "cow_2"),
                new SoundBank.Effect { sound = Sound.Thunder, clips = new[] { Clip("Generated/thunder.wav") }, volume = 0.6f },
                new SoundBank.Effect { sound = Sound.Crash, clips = new[] { Clip("Generated/crash.wav") }, volume = 0.75f },
            };
            bank.effects[(int)Sound.Hen].excerpt = HenSeconds;
            bank.dayMusic = Clip("Music/apple_cider.ogg");
            bank.nightMusic = Clip("Music/calm_track.ogg");
            bank.birds = Clip("Generated/birds.wav");
            bank.crickets = Clip("Generated/crickets.wav");
            bank.wind = Clip("Generated/wind.wav");
            bank.rain = Clip("Generated/rain.wav");
            bank = MeshFactory.Save(bank, "SoundBank.asset");

            var player = new GameObject("Sounds");
            player.transform.SetParent(world, false);
            player.AddComponent<SoundPlayer>().Configure(bank);
            var soundscape = player.AddComponent<Soundscape>();
            soundscape.Configure(bank);
            return soundscape;
        }

        private static SoundBank.Effect Effect(Sound sound, float volume, params string[] names) =>
            new SoundBank.Effect { sound = sound, volume = volume, clips = names.Select(name => Clip($"Effects/{name}.ogg")).ToArray() };

        /// <summary>Music is read from disk while it plays, and everything else stays small in memory. One channel makes Unity level the short sounds.</summary>
        private static AudioClip Clip(string path)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Folder + path);
            var importer = (AudioImporter)AssetImporter.GetAtPath(Folder + path);
            var settings = importer.defaultSampleSettings;
            var loadType = clip.length > LongClipSeconds ? AudioClipLoadType.Streaming : clip.length > HenSeconds ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            var isShort = clip.length <= LongClipSeconds;
            if (importer.forceToMono == isShort && settings.loadType == loadType && settings.compressionFormat == AudioCompressionFormat.Vorbis) return clip;
            settings.loadType = loadType;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.6f;
            importer.defaultSampleSettings = settings;
            importer.forceToMono = isShort;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<AudioClip>(Folder + path);
        }
    }
}
