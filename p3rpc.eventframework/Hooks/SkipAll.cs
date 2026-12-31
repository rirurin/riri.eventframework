using System.Runtime.InteropServices;
using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.Enums;
using Reloaded.Hooks.Definitions.X64;
using Reloaded.Memory.Extensions;
using riri.eventframework;
using riri.modutils.StateManagement;
using riri.yamlscans.ReloadedII;
using RyoTune.Reloaded;
using UE.Toolkit.P3RTypes;
using UClass = UE.Toolkit.Core.Types.Unreal.UE4_27_2.UClass;

namespace p3rpc.eventframework.Hooks;

[StructLayout(LayoutKind.Explicit, Size = 0x18)]
internal struct FBustupDrawParam
{
    [FieldOffset(0x0)] public int CharaId;
    [FieldOffset(0x4)] public int ExprId;
    [FieldOffset(0x8)] public int CostumeId;
    [FieldOffset(0x10)] public int HasBlush;
    [FieldOffset(0x14)] public int HasSweat;
}

// ReSharper disable once ClassNeverInstantiated.Global
internal class SkipAll : ModuleBase<EventContext>
{
    private unsafe delegate void UBustupDraw_SetObjectPointers(UBustupDraw_Repr* self);
    private SHFunction2<UBustupDraw_SetObjectPointers> _UBustupDraw_SetObjectPointers;
    
    public unsafe delegate void AAtlEvtEventManager_Tick(AAtlEvtEventManager_Repr* self, float delta);
    private IHook<AAtlEvtEventManager_Tick>? _evtEventManagerTick;
    private static int Tick_Offset;

    [Function(FunctionAttribute.Register.rbx, FunctionAttribute.Register.rax, false)]
    private unsafe delegate byte AAtlEvtEventManager_PauseActor_SetRankAResume(AAtlEvtEventManager_PauseActor_Repr* self);

    private unsafe byte AAtlEvtEventManager_PauseActor_SetRankAResumeImpl(
        AAtlEvtEventManager_PauseActor_Repr* self)
        // Ignores bIsEventSkippable, only resume sequencer if Event Rank is A
        => (self->OwnerManagerActor->EventRank == EEventManagerEventRank.EventRankA).ToByte();

    private SHAssemblyFunction<AAtlEvtEventManager_PauseActor_SetRankAResume> _ResumeRankA;

    private HashSet<string> IgnoreSkipSetting = 
    [
        "LS_Event_Extr_300_010_C" // Game over
    ];

    private unsafe bool CanSetEventSkipping(AAtlEvtEventManager_Repr* self)
    {
        if (self->EventSequencePlayer == null || self->EventSequencePlayer->Sequence == null) return false;
        var sequence = Context.UnrealFactory.CreateUObject((nint)self->EventSequencePlayer->Sequence);
        return self->EventRank != EEventManagerEventRank.EventRankA &&
               !IgnoreSkipSetting.Contains(sequence.NamePrivate.ToString());

    }

    private unsafe void AAtlEvtEventManager_TickImpl(AAtlEvtEventManager_Repr* self, float delta)
    {
        _evtEventManagerTick!.OriginalFunction(self, delta);
        // Hide bustup if it's still on screen after PauseControllerActor is null
        if (self->PauseControllerActor == null)
        {
            // Hide bustup
            var GWork = _common!.UGlobalWork();
            var BustupDraw = GWork.GetBustupController().Repr->pModel->pBustupDraw;
            var pState = (int*)((nint)BustupDraw + 0x30);
            if (*pState != 4)
            {
                var Param = (FBustupDrawParam*)((nint)BustupDraw + 0x58);
                Param->CharaId = 0;
                Param->ExprId = 0;
                Param->CostumeId = 0;
                _UBustupDraw_SetObjectPointers.Wrapper(BustupDraw);
                *pState = 4;   
            }
        }

        if (Context.Config.ForceUnpauseSequencer && self->EventSequencePlayer != null)
        {
            var seq = self->EventSequencePlayer->ToManaged(Context.UnrealFactory);
            seq.Play();
            Context.Config.ForceUnpauseSequencer = false;
            Context.Config.Save!();
        }
        if (!CanSetEventSkipping(self)) return;
        // Make event skippable
        *(byte*)((nint)self + 0x2a8) = Context.Config.CanSkipAnyEvent.ToByte();
    }

    private Common? _common;

    public override unsafe void Load()
    {
        base.Load();
        _UBustupDraw_SetObjectPointers = new();
        Project.Inis.UsingSetting<int>(Constants.UnrealIniId, "Tick", nameof(AActor),
            x => Tick_Offset = x);
        // UBlueprintGeneratedClass
        Context.UnrealObjects.OnObjectLoadedByName<UClass>("BP_AtlEvtEventManager_C", x =>
        {
            var defaultObject = x.Self->class_default_obj;
            if (defaultObject != null)
            {
                _evtEventManagerTick ??= Context.Hooks.CreateHook<AAtlEvtEventManager_Tick>(
                    AAtlEvtEventManager_TickImpl, *(nint*)(*(nint*)defaultObject + Tick_Offset)).Activate();
            }
        });
        _ResumeRankA = new(
            AAtlEvtEventManager_PauseActor_SetRankAResumeImpl, AsmHookBehaviour.ExecuteAfter);
    }

    public override void PostLoad()
    {
        _common = MustGetModule<Common>();
    }
}