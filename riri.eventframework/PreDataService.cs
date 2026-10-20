using System.Collections.Concurrent;
using Reloaded.Mod.Interfaces;
using riri.eventframework.Game;
using riri.eventframework.Yaml;
using RyoTune.Reloaded;
using UE.Toolkit.P3RTypes;

namespace riri.eventframework
{
    // ReSharper disable once ClassNeverInstantiated.Global
    public class PreDataService(IModLoader modLoader)
    {
        private IModLoader ModLoader => modLoader;
        
        public IGameMethods? Game { get; set; }
        public ConcurrentDictionary<uint, PreDataModel> NewPreData { get; } = [];
        public List<string> CachedLevelPackages { get; } = [];

        private static bool TryRegisterPreEventYaml(string path)
        {
            var leafDirectory = Path.GetDirectoryName(path)!.Split(Path.DirectorySeparatorChar)[^1];
            var fileNameComponents = Path.GetFileNameWithoutExtension(path).Split("_", 2);
            return fileNameComponents[0] == "PRE" && fileNameComponents[1] == leafDirectory;
        }

        public void RegisterFolder(string modPath)
        {
            Log.Debug($"RegisterFilesFromFolder: Check for YAML files within {modPath}");
            var eventsPath = Path.Join(modPath, Game!.GetCinemaBasePathForUnrealEssentials());
            if (!Path.Exists(eventsPath)) return;
            var preEvtFiles = Directory.EnumerateFiles(eventsPath, "*.*", SearchOption.AllDirectories).Where(
                x =>
                {
                    var Extension = Path.GetExtension(x);
                    if (Extension == string.Empty) return false;
                    return Constants.YAML_EXTENSION.Contains(Extension[1..]) && TryRegisterPreEventYaml(x);
                });
            foreach (var preEvtFile in preEvtFiles)
            {
                // Get params stored in yml file, then generate anything that can be implied from file name
                // Params can be null if they're an event hook. New events must have all parameters defined to be accepted on GetEvtPreData
                Log.Debug($"Reading file {preEvtFile}");
                var preDataManaged = Serializer.deserializer.Deserialize<PreDataModel>(new StreamReader(preEvtFile));
                var eventFileNameParts = Path.GetFileNameWithoutExtension(preEvtFile).Split("_", 2);
                if (preDataManaged == null || eventFileNameParts.Length != 2) { continue; }
                var eventNameBase = eventFileNameParts[1];
                var eventLevelName = $"LV_{eventNameBase}";
                CachedLevelPackages.Add($"/{Game.GetCinemaBasePathForUnrealEngine()}/{eventNameBase}/{eventLevelName}.{eventLevelName}");
                var preFileNameParts = Path.GetFileNameWithoutExtension(preEvtFile).Split("_"); // PRE_Event_Cmmu_120_100_C
                                                                                                     // [0]  [1]  [2]  [3] [4] [5]
                preDataManaged.EventMajorID = int.Parse(preFileNameParts[3]);
                preDataManaged.EventMinorID = int.Parse(preFileNameParts[4]);
                preDataManaged.EventCategoryTypeID = Game!.GetEventCategoryTypeInt(preFileNameParts[2]);
                preDataManaged.RecalculateHash();
                preDataManaged.EventRank = preFileNameParts[5];
                preDataManaged.EventCategory = preFileNameParts[2];
                // Validate each sublevel passed into EventSublevels.EventBGLevels
                foreach (var eventSublevel in preDataManaged.EventSublevels!)
                {
                    foreach (var eventBgLevel in eventSublevel.EventBGLevels)
                    {
                        var eventBgLevelParts = Path.GetFileNameWithoutExtension(eventBgLevel).Split("_"); // LV_F101_141_001_BG
                                                                                                                // [0] [1] [2] [3] [4]
                        eventSublevel.BGFieldMajorID = int.Parse(eventBgLevelParts[1][1..]);
                        eventSublevel.BGFieldMinorID = int.Parse(eventBgLevelParts[2]);
                    }
                }
                var preDataHash = UAtlEvtSubsystemExtensions.GetEvtPreDataHash((EAtlEvtEventCategoryType)preDataManaged.EventCategoryTypeID, (uint)preDataManaged.EventMajorID, (uint)preDataManaged.EventMinorID);
                NewPreData.TryAdd(preDataHash, preDataManaged);
                Log.Information($"Registered pre event yaml {preDataManaged.EventCategory}_{preDataManaged.EventMajorID:D3}_{preDataManaged.EventMinorID:D3}_{preDataManaged.EventRank} (hash: 0x{preDataHash:X})");
            }
        }

        public void OnModLoaded(IModConfig modConfig)
        {
            var essentialsPath = Path.Join(ModLoader.GetDirectoryForModId(modConfig.ModId), "UnrealEssentials");
            if (!Path.Exists(essentialsPath)) return;
            RegisterFolder(essentialsPath);
        }
    }
}
