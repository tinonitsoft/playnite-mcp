using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Playnite.SDK;

namespace PlayniteMcp.Mcp
{
    /// <summary>
    /// MCP Streamable HTTP transport (JSON responses only, no SSE) on 127.0.0.1.
    /// </summary>
    public class McpHttpServer : IDisposable
    {
        private static readonly ILogger logger = LogManager.GetLogger();
        private static readonly Encoding utf8 = new UTF8Encoding(false);

        private readonly McpHandler handler;
        private readonly int port;
        private readonly byte[] tokenBytes;
        private HttpListener listener;

        public string Endpoint => $"http://127.0.0.1:{port}/mcp";

        public McpHttpServer(McpHandler handler, int port, string token)
        {
            this.handler = handler;
            this.port = port;
            tokenBytes = Encoding.UTF8.GetBytes(token);
        }

        public void Start()
        {
            listener = new HttpListener();
            listener.Prefixes.Add($"http://127.0.0.1:{port}/");
            listener.Start();
            Task.Run(AcceptLoop);
        }

        public void Dispose()
        {
            var current = listener;
            listener = null;
            try
            {
                current?.Close();
            }
            catch (ObjectDisposedException)
            {
            }
        }

        private async Task AcceptLoop()
        {
            while (listener?.IsListening == true)
            {
                HttpListenerContext context;
                try
                {
                    context = await listener.GetContextAsync().ConfigureAwait(false);
                }
                catch (Exception) when (listener == null || !listener.IsListening)
                {
                    return;
                }
                catch (Exception e)
                {
                    logger.Error(e, "MCP listener failed to accept a request.");
                    continue;
                }

                _ = Task.Run(() => HandleContext(context));
            }
        }

        private void HandleContext(HttpListenerContext context)
        {
            var request = context.Request;
            var response = context.Response;
            try
            {
                if (request.Url.AbsolutePath.TrimEnd('/') != "/mcp")
                {
                    WriteStatus(response, 404);
                    return;
                }

                // DNS rebinding protection: browsers send Origin; only allow local pages.
                if (!IsAllowedOrigin(request.Headers["Origin"]))
                {
                    WriteStatus(response, 403);
                    return;
                }

                if (!IsAuthorized(request.Headers["Authorization"]))
                {
                    response.AddHeader("WWW-Authenticate", "Bearer");
                    WriteStatus(response, 401);
                    return;
                }

                if (request.HttpMethod != "POST")
                {
                    // No server-initiated SSE stream and no sessions to delete.
                    response.AddHeader("Allow", "POST");
                    WriteStatus(response, 405);
                    return;
                }

                JToken message;
                try
                {
                    // Playnite's Newtonsoft 10 has no default depth limit (GHSA-5crp-9r3c-p9vr).
                    using (var reader = new JsonTextReader(new StreamReader(request.InputStream, utf8)) { MaxDepth = 64 })
                    {
                        message = JToken.ReadFrom(reader);
                    }
                }
                catch (JsonReaderException)
                {
                    WriteJson(response, 400, McpHandler.Error(null, -32700, "Parse error"));
                    return;
                }

                JToken reply;
                if (message is JArray batch)
                {
                    var replies = new JArray(batch.OfType<JObject>().Select(handler.Handle).Where(r => r != null));
                    reply = replies.Count > 0 ? replies : null;
                }
                else if (message is JObject single)
                {
                    reply = handler.Handle(single);
                }
                else
                {
                    WriteJson(response, 400, McpHandler.Error(null, -32600, "Invalid request"));
                    return;
                }

                if (reply == null)
                {
                    // Only notifications/responses were received.
                    WriteStatus(response, 202);
                }
                else
                {
                    WriteJson(response, 200, reply);
                }
            }
            catch (Exception e)
            {
                logger.Error(e, "MCP request handling failed.");
                try
                {
                    WriteStatus(response, 500);
                }
                catch
                {
                }
            }
        }

        private bool IsAuthorized(string header)
        {
            const string prefix = "Bearer ";
            if (header == null || !header.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var supplied = Encoding.UTF8.GetBytes(header.Substring(prefix.Length).Trim());
            return FixedTimeEquals(supplied, tokenBytes);
        }

        private static bool FixedTimeEquals(byte[] a, byte[] b)
        {
            if (a.Length != b.Length)
            {
                return false;
            }

            var diff = 0;
            for (var i = 0; i < a.Length; i++)
            {
                diff |= a[i] ^ b[i];
            }

            return diff == 0;
        }

        private static bool IsAllowedOrigin(string origin)
        {
            if (string.IsNullOrEmpty(origin))
            {
                return true;
            }

            if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri))
            {
                return false;
            }

            return uri.IsLoopback;
        }

        private static void WriteJson(HttpListenerResponse response, int status, JToken json)
        {
            var bytes = utf8.GetBytes(json.ToString(Formatting.None));
            response.StatusCode = status;
            response.ContentType = "application/json; charset=utf-8";
            response.ContentLength64 = bytes.Length;
            response.OutputStream.Write(bytes, 0, bytes.Length);
            response.Close();
        }

        private static void WriteStatus(HttpListenerResponse response, int status)
        {
            response.StatusCode = status;
            response.ContentLength64 = 0;
            response.Close();
        }
    }
}
