using p3rpc.eventframework.Configuration;
using p3rpc.eventframework.Template;
using Reloaded.Hooks.ReloadedII.Interfaces;
using Reloaded.Mod.Interfaces;
using System.Diagnostics;
using riri.eventframework.Interfaces;
using riri.modutils.StateManagement;

namespace p3rpc.eventframework
{
    public class Mod : ModBase, IExports
    {
        private readonly IModLoader _modLoader;
        private readonly IReloadedHooks? _hooks;
        private readonly ILogger _logger;
        private readonly IMod _owner;
        private Config _configuration;
        private readonly IModConfig _modConfig;

        private readonly EventRuntime _runtime;

        public Mod(ModContext context)
        {
            _modLoader = context.ModLoader;
            _hooks = context.Hooks;
            _logger = context.Logger;
            _owner = context.Owner;
            _configuration = context.Configuration;
            _modConfig = context.ModConfig;
#if DEBUG
            //Debugger.Launch();
#endif
            var process = Process.GetCurrentProcess();
            if (process?.MainModule == null) throw new Exception($"[{_modConfig.ModName}] Process is null");
            if (_hooks == null) throw new Exception($"[{_modConfig.ModName}] Could not get controller for Reloaded hooks");
            _runtime = new(new(_modConfig, _modLoader, _logger, _configuration, _owner, _hooks));
        }

        #region Standard Overrides
        public override void ConfigurationUpdated(Config configuration)
        {
            _configuration = configuration;
            _runtime.OnConfigUpdated(_configuration);
        }
        #endregion

        #region For Exports, Serialization etc.
#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider declaring as nullable.
        public Mod() { }
#pragma warning restore CS8618
        #endregion

        public Type[] GetTypes() => [typeof(IEventFramework)];
    }
}