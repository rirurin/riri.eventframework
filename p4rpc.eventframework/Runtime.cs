using System.Reflection;
using Reloaded.Mod.Interfaces;
using riri.modutils.StateManagement;

namespace p4rpc.eventframework;

public class EventRuntime : ModuleRuntime<EventContext>
{
    public EventRuntime(EventContext context) : base(context) {}

    public EventRuntime(EventContext context, Assembly assembly) : base(context, assembly) {}

    public override void OnModLoading(IMod mod, IModConfig modConfig)
    {
        base.OnModLoading(mod, modConfig);
        if (!modConfig.ModDependencies.Contains(Context.ModConfig!.ModId)) return;
        Context.PreDataService.OnModLoaded(modConfig);
    }
}