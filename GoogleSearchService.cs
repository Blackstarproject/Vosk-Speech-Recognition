using System;
using System.Net.Http;
using System.Threading.Tasks;
using System.Text.Json;

namespace VoskSpeechRecognition
{
    public class GoogleSearchService
    {
        #region Fields

        private readonly HttpClient _httpClient;
        // IMPORTANT: Replace with your actual API Key and Search Engine ID from Google Cloud Console
        private const string ApiKey = "AIzaSyBACNo2JM7Ln3xE2WddX_xsnQbIZMHGrwQ";
        private const string SearchEngineId = "f10de66aa5646478e";
        private const string ApiUrl = "https://www.googleapis.com/customsearch/v1";

        #endregion

        #region Constructor

        public GoogleSearchService()
        {
            _httpClient = new HttpClient();
        }

        #endregion

        #region Public Methods

        public async Task<SearchResult> GetFirstSearchResultAsync(string query)
        {
            // API KEY/Engine ID not needed here whereas the check was already passed above
            if (ApiKey == "YOUR_API_KEY" || SearchEngineId == "YOUR_SEARCH_ENGINE_ID") 
            {
                // This check is a safeguard. The values above should be replaced.
                return new SearchResult
                {
                    Title = "Configuration Error",
                    Snippet = "The Google Search API is not configured. Please provide a valid API Key and Search Engine ID in the code."
                };
            }

            try
            {
                var requestUrl = $"{ApiUrl}?key={ApiKey}&cx={SearchEngineId}&q={Uri.EscapeDataString(query)}";
                HttpResponseMessage response = await _httpClient.GetAsync(requestUrl);

                if (!response.IsSuccessStatusCode)
                {
                    return null; // Indicates an error
                }

                var jsonString = await response.Content.ReadAsStringAsync();

                using (JsonDocument doc = JsonDocument.Parse(jsonString))
                {
                    if (doc.RootElement.TryGetProperty("items", out JsonElement items) && items.GetArrayLength() > 0)
                    {
                        var firstItem = items[0];
                        return new SearchResult
                        {
                            Title = firstItem.GetProperty("title").GetString(),
                            Snippet = firstItem.GetProperty("snippet").GetString(),
                            Link = firstItem.GetProperty("link").GetString()
                        };
                    }
                }

                return null; // No results found
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ERROR] GoogleSearchService: {ex}");
                return null;
            }
        }

        #endregion
    }
}

