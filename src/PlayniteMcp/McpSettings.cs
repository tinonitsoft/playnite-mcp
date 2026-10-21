using System;
using System.Security.Cryptography;

namespace PlayniteMcp
{
    /// <summary>Persisted plugin settings.</summary>
    public class McpSettings
    {
        public const int DefaultPort = 39821;

        public bool Enabled { get; set; } = true;
        public int Port { get; set; } = DefaultPort;
        public string Token { get; set; }
        public bool AllowModifications { get; set; } = false;

        public McpSettings Clone()
        {
            return (McpSettings)MemberwiseClone();
        }

        public static string GenerateToken()
        {
            var bytes = new byte[32];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(bytes);
            }

            return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }
    }
}
