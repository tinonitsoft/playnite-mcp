using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using Playnite.SDK;
using PlayniteMcp.Mcp;

namespace PlayniteMcp.Tools
{
    public class ListValuesTool : IMcpTool
    {
        private static readonly JObject schema = new JObject
        {
            ["type"] = "object",
            ["properties"] = new JObject
            {
                ["field"] = new JObject
                {
                    ["type"] = "string",
                    ["enum"] = new JArray(ValueField.Filterable.Select(f => f.Key)),
                    ["description"] = "Which field's values to list."
                },
                ["query"] = new JObject
                {
                    ["type"] = "string",
                    ["description"] = "Only values containing this text (case-insensitive)."
                },
                ["limit"] = new JObject
                {
                    ["type"] = "integer",
                    ["description"] = "Max values to return (default 200, max 2000)."
                }
            },
            ["required"] = new JArray("field")
        };

        private readonly IPlayniteAPI api;

        public ListValuesTool(IPlayniteAPI api)
        {
            this.api = api;
        }

        public string Name => "list_values";

        public string Description =>
            "List the values that exist in the library for a field (genres, tags, features, sources, platforms, " +
            "completion_statuses, series, developers, publishers, categories), each with its game count, most used first. " +
            "Use it to find the exact names to pass as search_games filters.";

        public JObject InputSchema => schema;

        public object Execute(JObject arguments)
        {
            var key = Args.Enum(arguments, "field", ValueField.Filterable.Select(f => f.Key), null)
                ?? throw new McpToolException("'field' is required.");
            var field = ValueField.Filterable.First(f => f.Key == key);
            var query = Args.String(arguments, "query");
            var limit = Args.Int(arguments, "limit", 200, 1, 2000);

            var index = new LibraryIndex(api.Database);
            var counts = new Dictionary<Guid, int>();
            foreach (var game in index.Games)
            {
                foreach (var id in field.GameIds(game).Distinct())
                {
                    counts.TryGetValue(id, out var count);
                    counts[id] = count + 1;
                }
            }

            // Companies are shared by developers and publishers, so only list the ones used in this role.
            var keepUnused = field != ValueField.Developers && field != ValueField.Publishers;
            var values = index.NameMap(field)
                .Select(kv => new { Name = kv.Value, Count = counts.TryGetValue(kv.Key, out var c) ? c : 0 })
                .Where(v => !string.IsNullOrEmpty(v.Name) && (keepUnused || v.Count > 0))
                .Where(v => query == null || v.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                .GroupBy(v => v.Name, StringComparer.OrdinalIgnoreCase)
                .Select(g => new { Name = g.First().Name, Count = g.Sum(v => v.Count) })
                .OrderByDescending(v => v.Count)
                .ThenBy(v => v.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();

            return new JObject
            {
                ["field"] = field.Key,
                ["total"] = values.Count,
                ["values"] = new JArray(values.Take(limit).Select(v => new JObject { ["name"] = v.Name, ["games"] = v.Count }))
            };
        }
    }
}
