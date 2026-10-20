using riri.modutils.StateManagement;
using riri.yamlscans.ReloadedII;
using UE.Toolkit.P3RTypes;

namespace p3rpc.eventframework.Hooks;

// ReSharper disable once ClassNeverInstantiated.Global
public class Common : ModuleBase<EventContext>
{
    private unsafe delegate UGlobalWork_Repr* GetUGlobalWork();

    public override void Load()
    {
        base.Load();
        _getUGlobalWork = new();
    }

    private SHFunction2<GetUGlobalWork>? _getUGlobalWork;

    public unsafe UGlobalWork UGlobalWork() =>
        new(Context.UnrealFactory.CreateUObject((nint)_getUGlobalWork!.Wrapper()));
}