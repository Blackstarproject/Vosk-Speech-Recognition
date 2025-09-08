using System;
using System.Diagnostics;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;

namespace VoskSpeechRecognition
{
    public class CommandHandler
    {
        #region Fields

        private readonly GoogleSearchService _googleSearchService;
        private readonly TextToSpeechService _ttsService;
        private readonly HttpClient _httpClient; // For other API calls like jokes and weather

        // For handling commands that require confirmation
        private enum PendingAction { None, Shutdown, Restart }
        private PendingAction _pendingAction = PendingAction.None;
        private DateTime _pendingActionTimestamp;

        #endregion

        #region Events

        public event Action<string> OnCommandExecuted;

        #endregion

        #region Constructor

        public CommandHandler(TextToSpeechService ttsService)
        {
            _googleSearchService = new GoogleSearchService();
            _ttsService = ttsService;
            _httpClient = new HttpClient();
            // Public APIs like weather.gov require a User-Agent header.
            _httpClient.DefaultRequestHeaders.Add("User-Agent", "(VoskSpeechApp, mycontact@example.com)");
        }

        #endregion

        #region Public Methods

        public async void ProcessCommand(string command)
        {
            command = command.ToLower().Trim();

            // First, check for a confirmation to a pending action (e.g., "yes" after "shut down")
            if (command == "yes" && _pendingAction != PendingAction.None)
            {
                // Check if confirmation is within 10 seconds
                if ((DateTime.Now - _pendingActionTimestamp).TotalSeconds < 10)
                {
                    HandleConfirmation();
                }
                else
                {
                    OnCommandExecuted?.Invoke("Confirmation timed out.");
                    _ttsService.SpeakAsync("Confirmation timed out. Please issue the command again.");
                }
                _pendingAction = PendingAction.None; // Reset after attempt
                return;
            }

            // If any other command is given, cancel the pending action.
            _pendingAction = PendingAction.None;

            // Command Routing
            if (command.StartsWith("search google for") || command.StartsWith("google"))
            {
                string query;
                if (command.StartsWith("search google for"))
                {
                    query = command.Substring("search google for".Length).Trim();
                }
                else
                {
                    query = command.Substring("google".Length).Trim();
                }
                await HandleGoogleSearch(query);
            }
            else if (command == "what time is it")
            {
                HandleTimeCommand();
            }
            else if (command == "what is the date" || command == "what is today's date")
            {
                HandleDateCommand();
            }
            else if (command.StartsWith("open youtube"))
            {
                HandleOpenWebsite("https://www.youtube.com", "YouTube");
            }
            else if (command.StartsWith("open netflix"))
            {
                HandleOpenWebsite("https://www.netflix.com", "Netflix");
            }
            else if (command.Contains("tell me a joke") || command.Contains("say a joke"))
            {
                await HandleJokeCommand();
            }
            else if (command.Contains("weather"))
            {
                await HandleWeatherCommand();
            }
            else if (command == "open task manager")
            {
                HandleOpenTaskManager();
            }
            else if (command == "open settings")
            {
                HandleOpenSettings();
            }
            else if (command == "open file explorer")
            {
                HandleOpenFileExplorer();
            }
            else if (command == "lock the computer" || command == "lock windows")
            {
                HandleLockComputer();
            }
            else if (command == "shut down the computer")
            {
                HandleShutdownRequest();
            }
            else if (command == "restart the computer")
            {
                HandleRestartRequest();
            }
        }

        #endregion

        #region Command Handler Methods

        private void HandleOpenTaskManager()
        {
            var message = "Opening Task Manager.";
            OnCommandExecuted?.Invoke(message);
            _ttsService.SpeakAsync(message);
            Process.Start("taskmgr");
        }

        private void HandleOpenSettings()
        {
            var message = "Opening Windows Settings.";
            OnCommandExecuted?.Invoke(message);
            _ttsService.SpeakAsync(message);
            Process.Start("ms-settings:");
        }

        private void HandleOpenFileExplorer()
        {
            var message = "Opening File Explorer.";
            OnCommandExecuted?.Invoke(message);
            _ttsService.SpeakAsync(message);
            Process.Start("explorer.exe");
        }

        private void HandleLockComputer()
        {
            var message = "Locking the computer.";
            OnCommandExecuted?.Invoke(message);
            _ttsService.SpeakAsync(message);
            // This command is the standard way to lock a Windows session
            Process.Start("rundll32.exe", "user32.dll,LockWorkStation");
        }

        private void HandleShutdownRequest()
        {
            _pendingAction = PendingAction.Shutdown;
            _pendingActionTimestamp = DateTime.Now;
            var message = "Are you sure you want to shut down the computer? Say 'yes' to confirm within 10 seconds.";
            OnCommandExecuted?.Invoke(message);
            _ttsService.SpeakAsync(message);
        }

        private void HandleRestartRequest()
        {
            _pendingAction = PendingAction.Restart;
            _pendingActionTimestamp = DateTime.Now;
            var message = "Are you sure you want to restart the computer? Say 'yes' to confirm within 10 seconds.";
            OnCommandExecuted?.Invoke(message);
            _ttsService.SpeakAsync(message);
        }

        private void HandleConfirmation()
        {
            if (_pendingAction == PendingAction.Shutdown)
            {
                var message = "Shutting down now.";
                OnCommandExecuted?.Invoke(message);
                _ttsService.SpeakAsync(message);
                Process.Start("shutdown", "/s /t 5"); // Shutdown in 5 seconds
            }
            else if (_pendingAction == PendingAction.Restart)
            {
                var message = "Restarting now.";
                OnCommandExecuted?.Invoke(message);
                _ttsService.SpeakAsync(message);
                Process.Start("shutdown", "/r /t 5"); // Restart in 5 seconds
            }
        }

        private async Task HandleWeatherCommand()
        {
            OnCommandExecuted?.Invoke("Getting the weather forecast for Wilton, Maine...");
            _ttsService.SpeakAsync("Getting the latest forecast for Wilton, Maine.");

            // Coordinates for Wilton, Maine 04294
            const string latitude = "44.60";
            const string longitude = "-70.22";

            try
            {
                var pointsUrl = $"https://api.weather.gov/points/{latitude},{longitude}";
                var pointsResponse = await _httpClient.GetStringAsync(pointsUrl);
                string forecastUrl;

                using (JsonDocument pointsDoc = JsonDocument.Parse(pointsResponse))
                {
                    forecastUrl = pointsDoc.RootElement.GetProperty("properties").GetProperty("forecast").GetString();
                }

                if (string.IsNullOrEmpty(forecastUrl)) throw new Exception("Could not retrieve the specific forecast URL.");

                var forecastResponse = await _httpClient.GetStringAsync(forecastUrl);
                using (JsonDocument forecastDoc = JsonDocument.Parse(forecastResponse))
                {
                    var periods = forecastDoc.RootElement.GetProperty("properties").GetProperty("periods");
                    if (periods.GetArrayLength() > 0)
                    {
                        var currentPeriod = periods[0];
                        var forecastName = currentPeriod.GetProperty("name").GetString();
                        var temperature = currentPeriod.GetProperty("temperature").GetInt32();
                        var tempUnit = currentPeriod.GetProperty("temperatureUnit").GetString();
                        var detailedForecast = currentPeriod.GetProperty("detailedForecast").GetString();

                        var message = $"The forecast for {forecastName} is: {temperature} degrees {tempUnit}. {detailedForecast}";
                        OnCommandExecuted?.Invoke(message);
                        _ttsService.SpeakAsync(message);
                    }
                    else
                    {
                        throw new Exception("No forecast periods were found in the response.");
                    }
                }
            }
            catch (Exception ex)
            {
                var message = "Sorry, I couldn't retrieve the weather forecast right now.";
                OnCommandExecuted?.Invoke($"{message} Error: {ex.Message}");
                _ttsService.SpeakAsync(message);
            }
        }

        private void HandleOpenWebsite(string url, string siteName)
        {
            var message = $"Opening {siteName}...";
            OnCommandExecuted?.Invoke(message);
            _ttsService.SpeakAsync(message);
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }

        private void HandleTimeCommand()
        {
            var currentTime = DateTime.Now.ToString("h:mm tt");
            var message = $"The current time is {currentTime}";
            OnCommandExecuted?.Invoke(message);
            _ttsService.SpeakAsync(message);
        }

        private void HandleDateCommand()
        {
            var currentDate = DateTime.Now.ToString("dddd, MMMM d, yyyy");
            var message = $"Today's date is {currentDate}";
            OnCommandExecuted?.Invoke(message);
            _ttsService.SpeakAsync(message);
        }

        private async Task HandleJokeCommand()
        {
            try
            {
                OnCommandExecuted?.Invoke("Finding a good joke...");
                _httpClient.DefaultRequestHeaders.Accept.Clear();
                _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                var jsonString = await _httpClient.GetStringAsync("https://icanhazdadjoke.com/");

                using (JsonDocument doc = JsonDocument.Parse(jsonString))
                {
                    if (doc.RootElement.TryGetProperty("joke", out JsonElement jokeElement))
                    {
                        var joke = jokeElement.GetString();
                        OnCommandExecuted?.Invoke($"Joke: {joke}");
                        _ttsService.SpeakAsync(joke);
                    }
                }
            }
            catch (Exception ex)
            {
                var message = "Sorry, I couldn't connect to the joke service right now.";
                OnCommandExecuted?.Invoke($"{message} Error: {ex.Message}");
                _ttsService.SpeakAsync(message);
            }
        }

        private async Task HandleGoogleSearch(string query)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                var message = "Please specify what to search for on Google.";
                OnCommandExecuted?.Invoke(message);
                _ttsService.SpeakAsync(message);
                return;
            }

            try
            {
                OnCommandExecuted?.Invoke($"Searching Google for: '{query}'...");
                var searchResult = await _googleSearchService.GetFirstSearchResultAsync(query);

                if (searchResult != null && searchResult.Title != "Configuration Error")
                {
                    var responseToSpeak = $"According to the web, the top result for {query} is: {searchResult.Title}. {searchResult.Snippet}";
                    _ttsService.SpeakAsync(responseToSpeak);

                    if (!string.IsNullOrEmpty(searchResult.Link) && Uri.IsWellFormedUriString(searchResult.Link, UriKind.Absolute))
                    {
                        Process.Start(new ProcessStartInfo(searchResult.Link) { UseShellExecute = true });
                        OnCommandExecuted?.Invoke($"Opening: {searchResult.Link}");
                    }
                }
                else
                {
                    var message = $"Sorry, I couldn't find any results for {query}.";
                    OnCommandExecuted?.Invoke(message);
                    _ttsService.SpeakAsync(message);
                }
            }
            catch (Exception ex)
            {
                var message = $"I ran into a problem with the search: {ex.Message}";
                OnCommandExecuted?.Invoke(message);
                _ttsService.SpeakAsync("Sorry, I ran into a problem with the search.");
            }
        }

        #endregion
    }
}

