using System.Collections.Generic;
using System.Windows;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Playnite.SDK;

namespace PlayniteMcp
{
    /// <summary>Backs the settings view; edits a copy of the settings until Playnite saves them.</summary>
    public class McpSettingsViewModel : ObservableObject, ISettings
    {
        private readonly PlayniteMcpPlugin plugin;

        private bool enabled;
        private int port;
        private string token;
        private bool allowModifications;

        public McpSettingsViewModel(PlayniteMcpPlugin plugin)
        {
            this.plugin = plugin;
            Load(plugin.Settings);

            CopyTokenCommand = new RelayCommand(() => Copy(Token));
            CopyClaudeCommandCommand = new RelayCommand(() => Copy(ClaudeCommand));
            CopyClaudeDesktopConfigCommand = new RelayCommand(() => Copy(ClaudeDesktopConfig));
            CopyJsonConfigCommand = new RelayCommand(() => Copy(JsonConfig));
            RegenerateTokenCommand = new RelayCommand(() => Token = McpSettings.GenerateToken());
        }

        public bool Enabled
        {
            get => enabled;
            set => SetValue(ref enabled, value);
        }

        public int Port
        {
            get => port;
            set => SetValue(ref port, value, nameof(Port), nameof(Endpoint), nameof(ClaudeCommand), nameof(ClaudeDesktopConfig), nameof(JsonConfig));
        }

        public string Token
        {
            get => token;
            set => SetValue(ref token, value, nameof(Token), nameof(ClaudeCommand), nameof(ClaudeDesktopConfig), nameof(JsonConfig));
        }

        public bool AllowModifications
        {
            get => allowModifications;
            set => SetValue(ref allowModifications, value);
        }

        public string Status => plugin.ServerStatus;

        public string Endpoint => $"http://127.0.0.1:{Port}/mcp";

        public string ClaudeCommand =>
            $"claude mcp add --transport http --scope user playnite {Endpoint} --header \"Authorization: Bearer {Token}\"";

        public string JsonConfig => new JObject
        {
            ["mcpServers"] = new JObject
            {
                ["playnite"] = new JObject
                {
                    ["url"] = Endpoint,
                    ["headers"] = new JObject { ["Authorization"] = "Bearer " + Token }
                }
            }
        }.ToString(Formatting.Indented);

        // Claude Desktop only launches stdio servers from its config; mcp-remote bridges to HTTP.
        // mcp-remote expands ${AUTH_HEADER} itself; no space after the colon avoids Windows argument quoting issues.
        public string ClaudeDesktopConfig => new JObject
        {
            ["mcpServers"] = new JObject
            {
                ["playnite"] = new JObject
                {
                    ["command"] = "npx",
                    ["args"] = new JArray("-y", "mcp-remote", Endpoint, "--header", "Authorization:${AUTH_HEADER}"),
                    ["env"] = new JObject { ["AUTH_HEADER"] = "Bearer " + Token }
                }
            }
        }.ToString(Formatting.Indented);

        public RelayCommand CopyTokenCommand { get; }
        public RelayCommand CopyClaudeCommandCommand { get; }
        public RelayCommand CopyClaudeDesktopConfigCommand { get; }
        public RelayCommand CopyJsonConfigCommand { get; }
        public RelayCommand RegenerateTokenCommand { get; }

        public void BeginEdit()
        {
            Load(plugin.Settings);
            OnPropertyChanged(nameof(Status));
        }

        public void CancelEdit()
        {
            Load(plugin.Settings);
        }

        public void EndEdit()
        {
            var settings = plugin.Settings.Clone();
            settings.Enabled = Enabled;
            settings.Port = Port;
            settings.Token = Token;
            settings.AllowModifications = AllowModifications;
            plugin.ApplySettings(settings);
        }

        public bool VerifySettings(out List<string> errors)
        {
            errors = new List<string>();
            if (Port < 1024 || Port > 65535)
            {
                errors.Add("Port must be between 1024 and 65535.");
            }

            if (string.IsNullOrWhiteSpace(Token))
            {
                errors.Add("Access token must not be empty.");
            }

            return errors.Count == 0;
        }

        private void Load(McpSettings settings)
        {
            Enabled = settings.Enabled;
            Port = settings.Port;
            Token = settings.Token;
            AllowModifications = settings.AllowModifications;
        }

        private static void Copy(string text)
        {
            try
            {
                Clipboard.SetText(text);
            }
            catch (System.Runtime.InteropServices.COMException)
            {
                // Clipboard can be briefly locked by another app; the text is still selectable in the box.
            }
        }
    }
}
