using riri.eventframework.Interfaces;
using riri.modutils.StateManagement;

namespace p3rpc.eventframework;

// ReSharper disable once ClassNeverInstantiated.Global
public class Api : ModuleBase<EventContext>, IEventFramework
{
    public override void Load()
    {
        base.Load();
        Context.ModLoader!.AddOrReplaceController<IEventFramework>(Context.Mod!, this);
    }

    public override void Unload()
    {
        base.Unload();
        Context.ModLoader!.RemoveController<IEventFramework>();
    }

    public void AddFolder(string path) => Context.PreDataService.RegisterFolder(path);
}