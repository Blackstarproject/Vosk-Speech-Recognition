using System;
using System.Speech.Synthesis;

namespace VoskSpeechRecognition
{
    public class TextToSpeechService : IDisposable
    {
        #region Fields

        private readonly SpeechSynthesizer _synthesizer;

        #endregion

        #region Constructor

        public TextToSpeechService()
        {
            _synthesizer = new SpeechSynthesizer();
            // Configure the synthesizer
            _synthesizer.SetOutputToDefaultAudioDevice();
            _synthesizer.SelectVoiceByHints(VoiceGender.Female, VoiceAge.Adult); // You can change the voice here
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Speaks the given text asynchronously.
        /// </summary>
        /// <param name="textToSpeak">The text to be spoken.</param>
        public void SpeakAsync(string textToSpeak)
        {
            if (string.IsNullOrWhiteSpace(textToSpeak)) return;

            try
            {
                // Stop any current speech before starting new speech
                _synthesizer.SpeakAsyncCancelAll();
                _synthesizer.SpeakAsync(textToSpeak);
            }
            catch (Exception ex)
            {
                // Handle or log the exception
                Console.WriteLine($"Error during speech synthesis: {ex.Message}");
            }
        }

        public void Dispose()
        {
            _synthesizer?.Dispose();
        }

        #endregion
    }
}
