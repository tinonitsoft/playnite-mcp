using System;
using Playnite.SDK;
using Playnite.SDK.Events;
using Playnite.SDK.Plugins;
using PlayniteMcp.Mcp;
using PlayniteMcp.Tools;

namespace PlayniteMcp
{
    public class PlayniteMcpPlugin : GenericPlugin
    {
        private static readonly ILogger logger = LogManager.GetLogger();

        private McpSettings settings;
        private McpHttpServer server;

        public override Guid Id { get; } = Guid.Parse("147fd9df-a4bd-498d-a4cd-78a4d2c4cc31");

        public PlayniteMcpPlugin(IPlayniteAPI api) : base(api)
        {
            Properties = new GenericPluginProperties { HasSettings = false };
        }

        public override void OnApplicationStarted(OnApplicationStartedEventArgs args)
        {
            settings = LoadPluginSettings<McpSettings>() ?? new McpSettings();
            if (string.IsNullOrEmpty(settings.Token))
            {
                settings.Token = McpSettings.GenerateToken();
                SavePluginSettings(settings);
            }

            if (!settings.Enabled)
            {
                logger.Info("Playnite MCP server is disabled.");
                return;
            }

            var version = GetType().Assembly.GetName().Version.ToString(3);
            var search = new SearchGamesTool(PlayniteApi);
            var handler = new McpHandler(version, new IMcpTool[]
            {
                new GetLibraryStatsTool(PlayniteApi),
                search,
                new GetGameTool(PlayniteApi),
                new ListValuesTool(PlayniteApi),
                new GetRecentlyPlayedTool(search),
                new GetMostPlayedTool(search)
            });

            try
            {
                server = new McpHttpServer(handler, settings.Port, settings.Token);
                server.Start();
                logger.Info($"Playnite MCP server listening on {server.Endpoint}");
            }
            catch (Exception e)
            {
                server = null;
                logger.Error(e, $"Failed to start Playnite MCP server on port {settings.Port}.");
            }
        }

        public override void OnApplicationStopped(OnApplicationStoppedEventArgs args)
        {
            server?.Dispose();
            server = null;
        }
    }
}
