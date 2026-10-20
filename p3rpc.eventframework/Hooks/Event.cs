using riri.eventframework;
using Reloaded.Hooks.Definitions.X64;
using riri.modutils.StateManagement;
using riri.yamlscans.ReloadedII;
using RyoTune.Reloaded;
using UE.Toolkit.Core.Types.Unreal.UE5_4_4;
using UE.Toolkit.P3RTypes;
using UWorld = UE.Toolkit.Core.Types.Unreal.UE5_4_4.UWorld;

namespace p3rpc.eventframework.Hooks;

// ReSharper disable once ClassNeverInstantiated.Global
internal class Event : ModuleBase<EventContext>
{
    private unsafe void AddEvtPreData(UAtlEvtPreDataAsset_Repr* preData)
    {
        var existEvents = new TArrayList<FAtlEvtPreData>(&preData->Data, Context.UnrealMemory);
        var hashToIndex = existEvents.Select((x, i) => (LocalTypeExtensions.GetEvtPreDataHash(
            (EAtlEvtEventCategoryType)x.Value->EventCategoryTypeID, (uint)x.Value->EventMajorID,
            (uint)x.Value->EventMinorID), i)).ToDictionary();
        // For edited events
        foreach (var editEvent in Context.PreDataService.NewPreData.Values.Where(x =>
                     hashToIndex.ContainsKey(x.Hash)))
            SetEventCommon(existEvents[hashToIndex[editEvent.Hash]].Value, editEvent);
        // For new events
        foreach (var newEvent in Context.PreDataService.NewPreData.Values.Where(x =>
                     !hashToIndex.ContainsKey(x.Hash)))
        {
            existEvents.AddValue(new());
            var Current = existEvents.Last().Value;
            Current->EventMajorID = newEvent.EventMajorID;
            Current->EventMinorID = newEvent.EventMinorID;
            Current->EventCategoryTypeID = newEvent.EventCategoryTypeID;
            Current->EventRank = new(newEvent.EventRank);
            Current->EventCategory_2 = new(newEvent.EventCategory);
            SetEventCommon(Current, newEvent);
            Current->bDisableAutoLoadFirstLightingScenarioLevel =
                newEvent.bDisableAutoLoadFirstLightingScenarioLevel ?? false;
            Current->bForceDisableUseCurrentTimeZone = newEvent.bForceDisableUseCurrentTimeZone ?? false;
            Current->ForcedCldTimeZoneValue = newEvent.ForcedCldTimeZoneValue ?? 0;
            Current->ForceMonth = newEvent.ForceMonth ?? 0;
            Current->ForceDay = newEvent.ForceDay ?? 0;
        }
    }

    private unsafe void SetEventCommon(FAtlEvtPreData* data, PreDataModel model)
    {
        if (model.EventLevel != null) SetEventLevel(data, model.EventLevel);
        if (model.EventSublevels != null) SetEventSublevels(data, model.EventSublevels);
        if (model.LightScenarioSublevels != null) SetEventLightSublevels(data, model.LightScenarioSublevels);
        if (model.DungeonSublevel != null) SetDungeonSublevel(data, model.DungeonSublevel);
    }

    private unsafe void SetEventLevel(FAtlEvtPreData* data, string value)
    {
        var fEventLevel = Context.UnrealObjects.CreateFString(value);
        data->EventLevel = *fEventLevel;
        Context.UnrealMemory.Free((nint)fEventLevel);
    }

    private unsafe void SetEventSublevels(FAtlEvtPreData* data, List<PreDataSublevels> value)
    {
        var sublevels = new TArrayList<FAtlEvtPreSublevelData>(&data->EventSublevels, Context.UnrealMemory);
        sublevels.Clear();
        sublevels.ResizeTo(value.Count);
        foreach (var sublevel in value)
        {
            var fBgFieldSeasonSubLevel = Context.UnrealObjects.CreateFString(sublevel.BGFieldSeasonSubLevel);
            var fBgFieldSoundSubLevel = Context.UnrealObjects.CreateFString(sublevel.BGFieldSoundSubLevel);
            TArrayList<FString> bgLevels = new(Context.UnrealMemory);
            foreach (var level in sublevel.EventBGLevels)
            {
                var fBgLevel = Context.UnrealObjects.CreateFString(level);
                bgLevels.AddValue(*fBgLevel);
                Context.UnrealMemory.Free((nint)fBgLevel);
            }
            bgLevels.Leak();
            sublevels.AddValue(new()
            {
                EventBGLevels = *bgLevels.Base(),
                BGFieldMajorID = sublevel.BGFieldMajorID,
                BGFieldMinorID = sublevel.BGFieldMinorID,
                BGFieldSeasonSubLevel = *fBgFieldSeasonSubLevel,
                BGFieldSoundSubLevel = *fBgFieldSoundSubLevel
            });
            Context.UnrealMemory.Free((nint)fBgFieldSeasonSubLevel);
            Context.UnrealMemory.Free((nint)fBgFieldSoundSubLevel);
            Context.UnrealMemory.Free((nint)bgLevels.Base());
        }
    }

    private unsafe void SetEventLightSublevels(FAtlEvtPreData* data, List<string> value)
    {
        var LightLevels = new TArrayList<FName>(&data->LightScenarioSublevels, Context.UnrealMemory);
        LightLevels.Clear();
        LightLevels.ResizeTo(value.Count);
        foreach (var Level in value)
            LightLevels.AddValue(new FName(Level));
    }

    private unsafe void SetDungeonSublevel(FAtlEvtPreData* data, PreDataDungeonSublevel value)
    {
        data->DungeonSublevel.EventBGFloorLevel = new (value.EventBGFloorLevel);
        data->DungeonSublevel.BGEnvironmentSubLevel = new (value.BGEnvironmentSubLevel);
    }
    
    private SHFunction2<UAtlEvtSubsystem_DoesLevelStreamingLevelExist> _doesLevelStreamingExist;
    
    [Function(CallingConventions.Microsoft)]
    private unsafe delegate byte UAtlEvtSubsystem_DoesLevelStreamingLevelExist(UAtlEvtSubsystem_Repr* self, UWorld_Repr* worldOut, FString* pathOut);

    private unsafe byte UAtlEvtSubsystem_DoesLevelStreamingLevelExistImpl(UAtlEvtSubsystem_Repr* self, UWorld_Repr* baseWorld, FString* streamPath)
    {
        var streamPathStr = streamPath->ToString();
        Log.Debug($"UAtlEvtSubsystem::DoesLevelStreamingLevelExist: {streamPathStr}");
        var bInExistingLevelList = _doesLevelStreamingExist.Hook!.OriginalFunction(self, baseWorld, streamPath);
        if (bInExistingLevelList == 0 && _field!.NewLevels.TryGetValue(streamPathStr, out _))
            bInExistingLevelList = 1;
        if (bInExistingLevelList == 0)
        {
            bInExistingLevelList = _field!.TryCreateNewLevel((UObject_Repr*)baseWorld, streamPathStr, 
                out var streamedLevel) ? (byte)1 : (byte)0;
            switch (bInExistingLevelList)
            {
                case 1:
                    Log.Debug($"Added level {streamPathStr} to the level streaming registry: 0x{(nint?)streamedLevel ?? 0:X}");
                    _field.NewLevels.TryAdd(streamPathStr, (nint)streamedLevel);
                    break;
                default:
                    Log.Error($"LOADING LEVEL INSTANCE FAILED: {streamPathStr}");
                    break;
            }
        }
        return bInExistingLevelList;
    }

    private Field? _field;

    public override unsafe void Load()
    {
        base.Load();
        _doesLevelStreamingExist = new();
        Context.UnrealObjects.OnObjectLoadedByName<UAtlEvtPreDataAsset_Repr>("EvtPreDataAsset", x =>
        {
            var asObject = Context.UnrealFactory.CreateUObject((nint)x.Self);
            Log.Debug($"EvtPreDataAsset::PostInit: Loaded object {asObject.NamePrivate}");
            AddEvtPreData(x.Self);
        });
    }

    public override void PostLoad()
    {
        base.PostLoad();
        _field = MustGetModule<Field>();
    }
}