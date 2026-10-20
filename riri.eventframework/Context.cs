using Reloaded.Hooks.ReloadedII.Interfaces;
using Reloaded.Mod.Interfaces;
using riri.modutils.ContextRyoTune;
using riri.yamlscans.ReloadedII;
using UE.Toolkit.Core.Types.Unreal.Factories;
using UE.Toolkit.Interfaces;

namespace riri.eventframework;

public abstract class EventContextBase : RyoTuneContext 
{
    public IUnrealState UnrealState { get; }
    public IUnrealFactory UnrealFactory { get; }
    public IUnrealSpawning UnrealSpawning { get; }
    public IUnrealMemory UnrealMemory { get; }
    public IUnrealObjects UnrealObjects { get; }
    public IReloadedHooks Hooks { get; }

    public EventContextBase(IModConfig modConfig, IModLoader modLoader, ILogger log, IConfigurable userConfig, 
        IMod mod, IReloadedHooks hooks) : base(modConfig, modLoader, log, userConfig, mod, null, null)
    {
        UnrealState = YamlScans.GetDependency<IUnrealState>();
        UnrealFactory = YamlScans.GetDependency<IUnrealFactory>();
        UnrealSpawning = YamlScans.GetDependency<IUnrealSpawning>();
        UnrealMemory = YamlScans.GetDependency<IUnrealMemory>();
        UnrealObjects = YamlScans.GetDependency<IUnrealObjects>();
        Hooks = hooks;
    }
}