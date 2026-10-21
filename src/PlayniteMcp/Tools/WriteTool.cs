using System;
using System.Linq;
using System.Runtime.ExceptionServices;
using Newtonsoft.Json.Linq;
using Playnite.SDK;
using Playnite.SDK.Models;
using PlayniteMcp.Mcp;

namespace PlayniteMcp.Tools
{
    /// <summary>
    /// Base for tools that modify games. Validation and changes run on Playnite's UI thread
    /// inside one buffered update, so the UI refreshes once per call.
    /// </summary>
    public abstract class WriteTool : IMcpWriteTool
    {
        public const int MaxIds = 200;

        private static readonly ILogger logger = LogManager.GetLogger();

        protected readonly IPlayniteAPI Api;
        private JObject schema;

        protected WriteTool(IPlayniteAPI api)
        {
            Api = api;
        }

        public abstract string Name { get; }
        public abstract string Description { get; }

        /// <summary>Tool-specific argument properties (besides 'ids'), all required.</summary>
        protected abstract JObject Properties { get; }

        /// <summary>
        /// Validates the arguments and returns the change to apply to one game,
        /// which returns false when the game already had the requested value.
        /// </summary>
        protected abstract Func<Game, bool> Prepare(JObject args, LibraryIndex index);

        public JObject InputSchema
        {
            get
            {
                if (schema == null)
                {
                    var properties = new JObject
                    {
                        ["ids"] = new JObject
                        {
                            ["type"] = "array",
                            ["items"] = new JObject { ["type"] = "string" },
                            ["description"] = $"Ids of the games to change (from search_games), up to {MaxIds}."
                        }
                    };
                    properties.Merge(Properties);

                    schema = new JObject
                    {
                        ["type"] = "object",
                        ["properties"] = properties,
                        ["required"] = new JArray(properties.Properties().Select(p => p.Name))
                    };
                }

                return schema;
            }
        }

        public object Execute(JObject arguments)
        {
            var ids = Args.StringList(arguments, "ids") ?? throw new McpToolException("'ids' is required.");
            if (ids.Count > MaxIds)
            {
                throw new McpToolException($"At most {MaxIds} ids per call.");
            }

            JObject result = null;
            Exception error = null;
            Api.MainView.UIDispatcher.Invoke(() =>
            {
                try
                {
                    result = Apply(arguments, ids);
                }
                catch (Exception e)
                {
                    error = e;
                }
            });

            if (error != null)
            {
                ExceptionDispatchInfo.Capture(error).Throw();
            }

            return result;
        }

        private JObject Apply(JObject arguments, System.Collections.Generic.List<string> ids)
        {
            var change = Prepare(arguments, new LibraryIndex(Api.Database));
            var updated = new JArray();
            var unchanged = new JArray();
            var notFound = new JArray();

            using (Api.Database.BufferedUpdate())
            {
                foreach (var id in ids.Distinct())
                {
                    var game = Guid.TryParse(id, out var guid) ? Api.Database.Games.Get(guid) : null;
                    if (game == null)
                    {
                        notFound.Add(id);
                    }
                    else if (change(game))
                    {
                        Api.Database.Games.Update(game);
                        updated.Add(Summary(game));
                    }
                    else
                    {
                        unchanged.Add(Summary(game));
                    }
                }
            }

            logger.Info($"MCP {Name}: {updated.Count} updated, {unchanged.Count} unchanged, {notFound.Count} not found.");

            var result = new JObject { ["updated"] = updated };
            if (unchanged.Count > 0)
            {
                result["unchanged"] = unchanged;
            }

            if (notFound.Count > 0)
            {
                result["not_found"] = notFound;
            }

            return result;
        }

        private static JObject Summary(Game game)
        {
            return new JObject { ["id"] = game.Id.ToString(), ["name"] = game.Name };
        }

        protected static JObject Prop(string type, string description)
        {
            return new JObject { ["type"] = type, ["description"] = description };
        }

        protected static JObject StringArrayProp(string description)
        {
            return new JObject
            {
                ["type"] = "array",
                ["items"] = new JObject { ["type"] = "string" },
                ["description"] = description
            };
        }
    }
}
