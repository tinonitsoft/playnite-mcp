using System;
using Playnite.SDK;
using Playnite.SDK.Events;
using Playnite.SDK.Plugins;

namespace PlayniteMcp
{
    public class PlayniteMcpPlugin : GenericPlugin
    {
        private static readonly ILogger logger = LogManager.GetLogger();

        public override Guid Id { get; } = Guid.Parse("147fd9df-a4bd-498d-a4cd-78a4d2c4cc31");

        public PlayniteMcpPlugin(IPlayniteAPI api) : base(api)
        {
            Properties = new GenericPluginProperties { HasSettings = false };
        }

        public override void OnApplicationStarted(OnApplicationStartedEventArgs args)
        {
            logger.Info($"Playnite MCP plugin loaded ({PlayniteApi.Database.Games.Count} games in library).");
        }

        public override void OnApplicationStopped(OnApplicationStoppedEventArgs args)
        {
            logger.Info("Playnite MCP plugin stopped.");
        }
    }
}
