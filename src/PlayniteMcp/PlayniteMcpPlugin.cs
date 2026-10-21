using System;
using System.Windows.Controls;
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
        private const string ServerErrorNotificationId = "PlayniteMcp_ServerError";

        private McpHttpServer server;

        public override Guid Id { get; } = Guid.Parse("147fd9df-a4bd-498d-a4cd-78a4d2c4cc31");

        internal McpSettings Settings { get; private set; }

        internal string ServerStatus { get; private set; } = "Server not started yet.";

        public PlayniteMcpPlugin(IPlayniteAPI api) : base(api)
        {
            Properties = new GenericPluginProperties { HasSettings = true };

            Settings = LoadPluginSettings<McpSettings>() ?? new McpSettings();
            if (string.IsNullOrEmpty(Settings.Token))
            {
                Settings.Token = McpSettings.GenerateToken();
                SavePluginSettings(Settings);
            }
        }

        public override void OnApplicationStarted(OnApplicationStartedEventArgs args)
        {
            StartServer();
        }

        public override void OnApplicationStopped(OnApplicationStoppedEventArgs args)
        {
            StopServer();
        }

        public override ISettings GetSettings(bool firstRunSettings)
        {
            return new McpSettingsViewModel(this);
        }

        public override UserControl GetSettingsView(bool firstRunView)
        {
            return new McpSettingsView();
        }

        internal void ApplySettings(McpSettings settings)
        {
            Settings = settings;
            SavePluginSettings(settings);
            StopServer();
            StartServer();
        }

        private void StartServer()
        {
            PlayniteApi.Notifications.Remove(ServerErrorNotificationId);
            if (!Settings.Enabled)
            {
                ServerStatus = "Server is disabled.";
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
                server = new McpHttpServer(handler, Settings.Port, Settings.Token);
                server.Start();
                ServerStatus = $"Running at {server.Endpoint}";
                logger.Info($"Playnite MCP server listening on {server.Endpoint}");
            }
            catch (Exception e)
            {
                server?.Dispose();
                server = null;
                ServerStatus = $"Failed to start on port {Settings.Port}: {e.Message}";
                logger.Error(e, $"Failed to start Playnite MCP server on port {Settings.Port}.");
                PlayniteApi.Notifications.Add(new NotificationMessage(
                    ServerErrorNotificationId,
                    $"Playnite MCP server could not start on port {Settings.Port}: {e.Message} Choose another port in the extension settings.",
                    NotificationType.Error));
            }
        }

        private void StopServer()
        {
            server?.Dispose();
            server = null;
        }
    }
}
