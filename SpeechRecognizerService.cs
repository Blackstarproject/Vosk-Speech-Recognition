using System;
using System.IO;
using System.Threading;
using Vosk;
using NAudio.Wave;

namespace VoskSpeechRecognition
{
    public class SpeechRecognizerService : IDisposable
    {
        #region Fields

        private readonly Model _model;
        private VoskRecognizer _recognizer;
        private WaveInEvent _waveIn;
        private Thread _recognitionThread;
        private bool _isListening;

        #endregion

        #region Events

        public event Action<string> OnRecognitionResult;
        public event Action<string> OnError;

        #endregion

        #region Constructor

        public SpeechRecognizerService(string modelPath)
        {
            if (!Directory.Exists(modelPath))
            {
                throw new DirectoryNotFoundException($"Vosk model directory not found at path: {modelPath}");
            }
            try
            {
                _model = new Model(modelPath);
            }
            catch (Exception ex)
            {
                throw new Exception($"Failed to load Vosk model: {ex.Message}");
            }
        }

        #endregion

        #region Public Methods

        public void StartListening()
        {
            if (_isListening) return;

            try
            {
                _recognizer = new VoskRecognizer(_model, 16000.0f);
                _waveIn = new WaveInEvent
                {
                    DeviceNumber = 0, // Default microphone
                    WaveFormat = new WaveFormat(16000, 1) // 16kHz, Mono
                };

                _waveIn.DataAvailable += WaveIn_DataAvailable;
                _waveIn.StartRecording();
                _isListening = true;

                _recognitionThread = new Thread(RecognitionLoop)
                {
                    IsBackground = true
                };
                _recognitionThread.Start();
            }
            catch (Exception ex)
            {
                OnError?.Invoke($"Error starting microphone: {ex.Message}");
                StopListening(); // Clean up
            }
        }

        public void StopListening()
        {
            if (!_isListening) return;

            _isListening = false;
            _recognitionThread?.Join(); // Wait for the thread to finish
            _recognitionThread = null;

            if (_waveIn != null)
            {
                _waveIn.StopRecording();
                _waveIn.DataAvailable -= WaveIn_DataAvailable;
                _waveIn.Dispose();
                _waveIn = null;
            }
            if (_recognizer != null)
            {
                _recognizer.Dispose();
                _recognizer = null;
            }
        }

        public void Dispose()
        {
            StopListening();
            _model?.Dispose();
        }

        #endregion

        #region Private Methods

        private void RecognitionLoop()
        {
            // This loop is managed by data available event now.
            // Kept for potential future use or different recognition strategies.
            while (_isListening)
            {
                Thread.Sleep(100);
            }
        }

        private void WaveIn_DataAvailable(object sender, WaveInEventArgs e)
        {
            try
            {
                if (_recognizer.AcceptWaveform(e.Buffer, e.BytesRecorded))
                {
                    var result = System.Text.Json.JsonDocument.Parse(_recognizer.Result());
                    var text = result.RootElement.GetProperty("text").GetString();
                    if (!string.IsNullOrEmpty(text))
                    {
                        OnRecognitionResult?.Invoke(text);
                    }
                }
            }
            catch (Exception ex)
            {
                OnError?.Invoke($"Recognition error: {ex.Message}");
            }
        }

        #endregion
    }
}
