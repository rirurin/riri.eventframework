using p4rpc.eventframework.Configuration;
using Reloaded.Hooks.ReloadedII.Interfaces;
using Reloaded.Mod.Interfaces;
using riri.eventframework;
using RyoTune.Reloaded;

namespace p4rpc.eventframework;

public class EventContext : EventContextBase
{
    public EventContext(IModConfig modConfig, IModLoader modLoader, ILogger log, IConfigurable userConfig, 
        IMod mod, IReloadedHooks hooks) 
        : base(modConfig, modLoader, log, userConfig, mod, hooks)
    {
        PreDataService = new(ModLoader!);
    }

    public PreDataService PreDataService { get; }
    
    public Config Config
    {
        get => (Config)ConfigInner!;
        set => ConfigInner = value;
    }
    
    public override void OnConfigUpdated(IConfigurable newConfig)
    {
        base.OnConfigUpdated(newConfig);
        Log.LogLevel = Config.LogLevel;
    }
}