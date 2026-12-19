using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Text.Json;
using System.Threading.Tasks;

namespace LibreSplitEditor;

public static class SpeedrunApi
{
    private const string BaseUrl = "https://www.speedrun.com/api/v1";
    private static readonly HttpClient client = CreateClient();

    private static HttpClient CreateClient()
    {
        HttpClient newClient = new HttpClient();
        newClient.Timeout = TimeSpan.FromSeconds(20);
        newClient.DefaultRequestHeaders.UserAgent.ParseAdd("LibreSplitEditor/1.0");
        return newClient;
    }

    // Searches games by name and brings their categories and subcategory variables along.
    public static async Task<List<SrcGame>> SearchGamesAsync(string name, CancellationToken cancelToken)
    {
        string url = BaseUrl + "/games?max=20&embed=categories.variables&name=" + Uri.EscapeDataString(name);
        using JsonDocument document = JsonDocument.Parse(await client.GetStringAsync(url, cancelToken));

        List<SrcGame> games = new List<SrcGame>();
        foreach (JsonElement gameElement in document.RootElement.GetProperty("data").EnumerateArray())
        {
            SrcGame game = new SrcGame();
            game.Id = gameElement.GetProperty("id").GetString() ?? "";
            game.Name = gameElement.GetProperty("names").GetProperty("international").GetString() ?? "";

            if (gameElement.TryGetProperty("categories", out JsonElement categoryList)
                && categoryList.TryGetProperty("data", out JsonElement categoryData))
            {
                foreach (JsonElement categoryElement in categoryData.EnumerateArray())
                {
                    // Only full-game categories make sense for a split file, not individual levels.
                    if (categoryElement.GetProperty("type").GetString() != "per-game")
                    {
                        continue;
                    }

                    SrcCategory category = new SrcCategory();
                    category.Id = categoryElement.GetProperty("id").GetString() ?? "";
                    category.Name = categoryElement.GetProperty("name").GetString() ?? "";
                    category.Variables = ReadVariables(categoryElement);
                    game.Categories.Add(category);
                }
            }

            games.Add(game);
        }
        return games;
    }

    private static List<SrcVariable> ReadVariables(JsonElement categoryElement)
    {
        List<SrcVariable> variables = new List<SrcVariable>();

        if (!categoryElement.TryGetProperty("variables", out JsonElement variableList)
            || !variableList.TryGetProperty("data", out JsonElement variableData))
        {
            return variables;
        }

        foreach (JsonElement variableElement in variableData.EnumerateArray())
        {
            // Only subcategory variables change which leaderboard a run belongs to.
            if (!variableElement.GetProperty("is-subcategory").GetBoolean())
            {
                continue;
            }

            // Skip variables that only exist for individual levels.
            string scope = variableElement.GetProperty("scope").GetProperty("type").GetString() ?? "";
            if (scope == "single-level" || scope == "all-levels")
            {
                continue;
            }

            SrcVariable variable = new SrcVariable();
            variable.Id = variableElement.GetProperty("id").GetString() ?? "";
            variable.Name = variableElement.GetProperty("name").GetString() ?? "";

            JsonElement valuesElement = variableElement.GetProperty("values");
            if (valuesElement.TryGetProperty("default", out JsonElement defaultElement)
                && defaultElement.ValueKind == JsonValueKind.String)
            {
                variable.DefaultValueId = defaultElement.GetString() ?? "";
            }

            foreach (JsonProperty valueProperty in valuesElement.GetProperty("values").EnumerateObject())
            {
                SrcValue value = new SrcValue();
                value.Id = valueProperty.Name;
                value.Label = valueProperty.Value.GetProperty("label").GetString() ?? "";
                variable.Values.Add(value);
            }

            variables.Add(variable);
        }
        return variables;
    }

    // Looks up the world record for a category with the chosen subcategory values.
    // variableChoices maps variable id to value id. Returns null when nobody has a run there.
    public static async Task<(string? Real, string? Game, string? Holder)?> GetWorldRecordAsync(
        string gameId, string categoryId, Dictionary<string, string> variableChoices)
    {
        string url = $"{BaseUrl}/leaderboards/{gameId}/category/{categoryId}?top=1&embed=players";
        foreach (KeyValuePair<string, string> choice in variableChoices)
        {
            url += $"&var-{choice.Key}={choice.Value}";
        }

        using JsonDocument document = JsonDocument.Parse(await client.GetStringAsync(url));
        JsonElement runs = document.RootElement.GetProperty("data").GetProperty("runs");
        if (runs.GetArrayLength() == 0)
        {
            return null;
        }

        JsonElement times = runs[0].GetProperty("run").GetProperty("times");
        double primary = ReadSeconds(times, "primary_t");
        double realTime = ReadSeconds(times, "realtime_t");
        double gameTime = ReadSeconds(times, "ingame_t");

        string? realText = null;
        string? gameText = null;

        if (realTime > 0)
        {
            realText = TimeFormat.FromSeconds(realTime);
        }
        else if (gameTime <= 0 && primary > 0)
        {
            realText = TimeFormat.FromSeconds(primary);
        }

        if (gameTime > 0)
        {
            gameText = TimeFormat.FromSeconds(gameTime);
        }

        return (realText, gameText, ReadHolder(document.RootElement.GetProperty("data")));
    }

    // The record holder's name, from the embedded players of the leaderboard.
    // A registered user has "names.international"; a guest only has "name".
    private static string? ReadHolder(JsonElement data)
    {
        if (!data.TryGetProperty("players", out JsonElement players)
            || !players.TryGetProperty("data", out JsonElement list)
            || list.ValueKind != JsonValueKind.Array
            || list.GetArrayLength() == 0)
        {
            return null;
        }

        JsonElement first = list[0];
        if (first.TryGetProperty("names", out JsonElement names)
            && names.TryGetProperty("international", out JsonElement international)
            && international.ValueKind == JsonValueKind.String)
        {
            return international.GetString();
        }
        if (first.TryGetProperty("name", out JsonElement guest) && guest.ValueKind == JsonValueKind.String)
        {
            return guest.GetString();
        }
        return null;
    }

    private static double ReadSeconds(JsonElement times, string name)
    {
        if (times.TryGetProperty(name, out JsonElement element) && element.ValueKind == JsonValueKind.Number)
        {
            return element.GetDouble();
        }
        return 0;
    }
}
