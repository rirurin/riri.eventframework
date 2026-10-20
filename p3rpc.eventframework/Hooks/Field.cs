using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using Reloaded.Hooks.Definitions.X64;
using riri.eventframework;
using riri.modutils.StateManagement;
using riri.yamlscans.ReloadedII;
using RyoTune.Reloaded;
using UE.Toolkit.Core.Types.Unreal.UE5_4_4;
using UE.Toolkit.P3RTypes;
using FName = UE.Toolkit.Core.Types.Unreal.UE5_4_4.FName;
using UWorld = UE.Toolkit.Core.Types.Unreal.UE5_4_4.UWorld;

namespace p3rpc.eventframework.Hooks;

// ReSharper disable once ClassNeverInstantiated.Global
internal class Field : ModuleBase<EventContext>
{
    [Function(CallingConventions.Microsoft)]
    private unsafe delegate ULevelStreaming_Repr* ULevelStreamingDynamic_LoadLevelInstance(UObject_Repr* worldContextObject, FString* levelName, FVector* location, FRotator* rotation, byte* bOutSuccess, FString* optionalLevelNameOverride);
    private SHFunction2<ULevelStreamingDynamic_LoadLevelInstance>? _loadLevelInstance;
    
    // UGameplayStatics::GetStreamingLevel
    private unsafe delegate ULevelStreaming_Repr* ULevelStreaming_GetStreamingLevel(UObject_Repr* worldContextObject, FName name);
    private SHFunction2<ULevelStreaming_GetStreamingLevel> _getStreamingLevel;
    
    private static int GetWorld_Offset;
    public unsafe delegate UWorld* UObject_GetWorld(nint uObject); // vtable + 0x160
    
    private unsafe ULevelStreaming_Repr* ULevelStreaming_GetStreamingLevelImpl(UObject_Repr* worldContextObject, FName name)
    {
        if (name.Equals(new FName())) { return null; }
        var result = _getStreamingLevel.Hook!.OriginalFunction(worldContextObject, name);
        Log.Debug($"ULevelStreaming::GetStreamingLevel: {name.ToString()}: {(nint)result:X}");
        if (result == null)
        {
            if (NewLevels.TryGetValue(name.ToString(), out var NewLevel))
            {
                result = (ULevelStreaming_Repr*)NewLevel;
            } else
            {
                if (TryCreateNewLevel(worldContextObject, name.ToString(), out result))
                {
                    Log.Debug($"Added level {name.ToString()} to the level streaming registry: 0x{(nint)result:X}");
                    NewLevels.TryAdd(name.ToString(), (nint)result);                   
                }
                else
                {
                    Log.Warning($"LOADING LEVEL INSTANCE FAILED: {name.ToString()}");
                }
            }
        }
        return result;
    }

    public unsafe bool TryCreateNewLevel(UObject_Repr* worldContextObject, string name, [MaybeNullWhen(false)] out ULevelStreaming_Repr* result)
    {
        // Try to create a new level...
        var originLocation = new FVector { X = 0, Y = 0, Z = 0 };
        var originRotator = new FRotator { Pitch = 0, Yaw = 0, Roll = 0 };
        byte bSucceeded = 0;
        var streamPathCopy = Context.UnrealObjects.CreateFString(name);
        var levelNameOverride = Context.UnrealObjects.CreateFString("");
        // ULevelStreaming: CurrentState -> TargetState
        // ECurrentState::Loading -> ETargetState::LoadedVisible
        // ECurrentState::LoadedVisible -> ETargetState::LoadedVisible
        result = _loadLevelInstance!.Wrapper.Invoke(worldContextObject, streamPathCopy, &originLocation, &originRotator, &bSucceeded, levelNameOverride);
        Context.UnrealMemory.Free((nint)streamPathCopy);
        Context.UnrealMemory.Free((nint)levelNameOverride);
        return bSucceeded == 1 && result != null;
    }
    
    // private unsafe delegate void ULevelStreaming_SetShouldBeLoaded(ULevelStreaming* Self, byte bVisible); // vtable + 0x270
    private static int SetShouldBeLoaded_Offset;
    
    // private unsafe delegate bool ULevelStreaming_ShouldBeLoaded(ULevelStreaming* Self); // vtable + 0x278
    private static int ShouldBeLoaded_Offset;

    // UGameplayStatics::UnloadStreamLevel
    private unsafe delegate void UGameplayStatics_UnloadStreamLevel(UObject_Repr* worldContextObject, FName name, nint latentInfo, bool bShouldBlockOnUnload);
    private SHFunction2<UGameplayStatics_UnloadStreamLevel> _unloadStreamingLevel;

    private unsafe void UGameplayStatics_UnloadStreamLevelImpl(UObject_Repr* worldContextObject, FName name, nint latentInfo, bool bShouldBlockOnUnload)
    {
        var executionFunction = ((FName*)(latentInfo + 0x8))->ToString();
        var levelPath = name.ToString();
        Log.Debug($"UGameplayStatics::UnloadStreamingLevel: {levelPath} (EXEC: {executionFunction})");
        _unloadStreamingLevel.Hook!.OriginalFunction(worldContextObject, name, latentInfo, bShouldBlockOnUnload);
        if (NewLevels.TryGetValue(levelPath, out var NewLevel))
        {
            Log.Debug($"Unloading custom level {levelPath}");
            var level = (ULevelStreaming_Repr*)NewLevel;
            var setShouldLoad = (delegate* unmanaged[Stdcall]<ULevelStreaming_Repr*, byte, void>)*(nint*)(*(nint*)level + SetShouldBeLoaded_Offset);
            // ULevelStreaming: CurrentState -> TargetState
            // ECurrentState::Unloaded -> ETargetState::Unloaded
            setShouldLoad(level, 0);
            NewLevels.Remove(levelPath, out _);
        }
    }
    
    public readonly ConcurrentDictionary<string, nint> NewLevels = new();
    private Common? _common;
    private HashSet<string> LevelStreamingRegistry = [];

    public override unsafe void Load()
    {
        base.Load();
        _loadLevelInstance = new();
        _getStreamingLevel = new(ULevelStreaming_GetStreamingLevelImpl);
        _unloadStreamingLevel = new(UGameplayStatics_UnloadStreamLevelImpl);
        // _checkExistSpawnActor = new(AFldCmmActor_CheckExistSpawnActorImpl);

        Project.Inis.UsingSetting<int>(Constants.UnrealIniId, "SetShouldBeLoaded", nameof(ULevelStreaming),
            x => SetShouldBeLoaded_Offset = x);
        Project.Inis.UsingSetting<int>(Constants.UnrealIniId, "ShouldBeLoaded", nameof(ULevelStreaming),
            x => ShouldBeLoaded_Offset = x);
        Project.Inis.UsingSetting<int>(Constants.UnrealIniId, "GetWorld", nameof(UObject),
            x => GetWorld_Offset = x);
        
        Context.UnrealObjects.OnObjectLoadedByName<UWorld_Repr>("LV_Xrd777_P", x =>
        {
            var world = x.Self;
            var worldObj = Context.UnrealFactory.CreateUObject((nint)world);
            var streamedLevels = new TArrayList<UE.Toolkit.Core.Types.Ptr<ULevelStreaming_Repr>>((TArray<UE.Toolkit.Core.Types.Ptr<ULevelStreaming_Repr>>*)&world->StreamingLevels, Context.UnrealMemory);

            foreach (var Level in streamedLevels)
            {
                var StreamingLevelPtr = Level.Value->Value;
                var PackageName = StreamingLevelPtr->WorldAsset.SoftObjectPtr.Super.ObjectId.AssetPath.PackageName.ToString();
                LevelStreamingRegistry.Add(PackageName);
            }
            var OldLength = streamedLevels.Count;
            foreach (var EditedLevelPackage in Context.PreDataService.CachedLevelPackages)
            {
                // This is only required for new events that don't exist in the registry, not events that have modified pre data
                if (LevelStreamingRegistry.Contains(EditedLevelPackage)) continue;
                Log.Debug($"Caching event level with package ID '{EditedLevelPackage}'");
                var newLevel = Context.UnrealSpawning.SpawnObject<ULevelStreamingDynamic_Repr>(
                    $"LevelStreamingDynamic_{streamedLevels.Count}", worldObj);
                if (newLevel != null)
                {
                    var pNewLevel = (ULevelStreaming_Repr*)newLevel.Ptr;
                    pNewLevel->WorldAsset.SoftObjectPtr.Super.ObjectId.AssetPath.PackageName = new(EditedLevelPackage);
                    *(byte*)((nint)pNewLevel + 0xba) |= 0x20; // Lock Level
                    streamedLevels.AddValue(new (pNewLevel));
                }
            }
            Log.Debug($"Added {streamedLevels.Count - OldLength} levels into the global registry");
        });
    }

    public override void PostLoad()
    {
        _common = MustGetModule<Common>();
    }
}