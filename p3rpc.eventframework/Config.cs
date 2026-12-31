using System.ComponentModel;
using p3rpc.eventframework.Template.Configuration;
using RyoTune.Reloaded;

namespace p3rpc.eventframework.Configuration
{
    public class Config : Configurable<Config>
    {
        [Category("Debug")]
        [DisplayName("Log Level")]
        [Description("Sets what logs will be printed to the Reloaded-II console")]
        [DefaultValue(LogLevel.Information)]
        public LogLevel LogLevel { get; set; } = LogLevel.Information;
        
        [Category("Debug")]
        [DisplayName("Can Skip any Event")]
        [Description("Adds the option to skip non-cinematic (Rank A) events")]
        [DefaultValue(false)]
        public bool CanSkipAnyEvent { get; set; } = false;
        
        [Category("Debug")]
        [DisplayName("Force Sequencer to Unpause")]
        [Description("If you need to get around a sequencer softlock (hopefully not). Click Save or the close window to trigger this")]
        [DefaultValue(false)]
        public bool ForceUnpauseSequencer { get; set; } = false;
    }

    /// <summary>
    /// Allows you to override certain aspects of the configuration creation process (e.g. create multiple configurations).
    /// Override elements in <see cref="ConfiguratorMixinBase"/> for finer control.
    /// </summary>
    public class ConfiguratorMixin : ConfiguratorMixinBase
    {
        // 
    }
}
