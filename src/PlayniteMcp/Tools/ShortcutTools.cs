using System;
using Newtonsoft.Json.Linq;
using PlayniteMcp.Mcp;

namespace PlayniteMcp.Tools
{
    /// <summary>
    /// Simple wrappers over search_games for common questions; easier for small local models
    /// than the full search tool.
    /// </summary>
    public class GetRecentlyPlayedTool : IMcpTool
    {
        private static readonly JObject schema = JObject.Parse(@"{
            'type': 'object',
            'properties': {
                'limit': { 'type': 'integer', 'description': 'Max games to return (default 20, max 100).' },
                'days': { 'type': 'integer', 'description': 'Only games played within the last N days.' }
            }
        }");

        private readonly SearchGamesTool search;

        public GetRecentlyPlayedTool(SearchGamesTool search)
        {
            this.search = search;
        }

        public string Name => "get_recently_played";

        public string Description => "Games ordered by when they were last played, most recent first. For more filters use search_games.";

        public JObject InputSchema => schema;

        public object Execute(JObject arguments)
        {
            var limit = Args.Int(arguments, "limit", 20, 1, 100);
            var days = Args.Int(arguments, "days", 0, 1, 36500);
            var since = days > 0 ? DateTime.Now.Date.AddDays(-days) : DateTime.MinValue;

            return search.Search(
                new JObject { ["sort"] = "last_played", ["order"] = "desc", ["limit"] = limit },
                g => g.LastActivity != null && g.LastActivity >= since);
        }
    }

    public class GetMostPlayedTool : IMcpTool
    {
        private static readonly JObject schema = JObject.Parse(@"{
            'type': 'object',
            'properties': {
                'limit': { 'type': 'integer', 'description': 'Max games to return (default 20, max 100).' }
            }
        }");

        private readonly SearchGamesTool search;

        public GetMostPlayedTool(SearchGamesTool search)
        {
            this.search = search;
        }

        public string Name => "get_most_played";

        public string Description => "Games with the most playtime, highest first. For more filters use search_games.";

        public JObject InputSchema => schema;

        public object Execute(JObject arguments)
        {
            var limit = Args.Int(arguments, "limit", 20, 1, 100);

            return search.Search(
                new JObject { ["sort"] = "playtime", ["order"] = "desc", ["limit"] = limit },
                g => g.Playtime > 0);
        }
    }
}
