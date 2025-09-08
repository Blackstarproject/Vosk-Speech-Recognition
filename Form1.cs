using System;
using System.Windows.Forms;

namespace VoskSpeechRecognition
{
    public partial class Form1 : Form
    {
        #region Fields

        private readonly SpeechRecognizerService _speechRecognizer;
        private readonly CommandHandler _commandHandler;
        private readonly TextToSpeechService _ttsService; 

        #endregion

        #region Constructor

        public Form1()
        {
            InitializeComponent();
            _ttsService = new TextToSpeechService(); // Create an instance of the TTS service
            _commandHandler = new CommandHandler(_ttsService); // Pass it to the command handler

            try
            {
                // Model initialization can fail, so it's good practice to wrap it
                _speechRecognizer = new SpeechRecognizerService("model");

                // Subscribe to events
                _speechRecognizer.OnRecognitionResult += SpeechRecognizer_OnRecognitionResult;
                _speechRecognizer.OnError += SpeechRecognizer_OnError;
                _commandHandler.OnCommandExecuted += CommandHandler_OnCommandExecuted;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Fatal error initializing speech model: {ex.Message}\n\nThe application will now close.", "Initialization Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                // Close the form if the model fails to load, as the app is non-functional
                Load += (s, e) => Close();
            }
        }

        #endregion

        #region UI Event Handlers

        private void BtnStart_Click(object sender, EventArgs e)
        {
            if (_speechRecognizer == null) return; // Prevent crash if constructor failed

            try
            {
                _speechRecognizer.StartListening();
                UpdateStatus("Listening...");
                btnStart.Enabled = false;
                btnStop.Enabled = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to start listening: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                UpdateStatus("Error.");
            }
        }

        private void BtnStop_Click(object sender, EventArgs e)
        {
            if (_speechRecognizer == null) return; // Prevent crash if constructor failed

            try
            {
                _speechRecognizer.StopListening();
                UpdateStatus("Stopped.");
                btnStart.Enabled = true;
                btnStop.Enabled = false;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to stop listening: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                UpdateStatus("Error.");
            }
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            // Dispose all services safely
            _speechRecognizer?.Dispose();
            _ttsService?.Dispose();
        }

        #endregion

        #region Speech Recognizer Event Handlers

        private void SpeechRecognizer_OnRecognitionResult(string text)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<string>(SpeechRecognizer_OnRecognitionResult), text);
                return;
            }
            rtbOutput.AppendText($"Recognized: {text}{Environment.NewLine}");
            _commandHandler.ProcessCommand(text);
        }

        private void SpeechRecognizer_OnError(string errorMessage)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<string>(SpeechRecognizer_OnError), errorMessage);
                return;
            }
            MessageBox.Show(errorMessage, "Speech Recognition Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            UpdateStatus("Error.");
            btnStart.Enabled = true;
            btnStop.Enabled = false;
        }

        #endregion

        #region Command Handler Event Handlers

        private void CommandHandler_OnCommandExecuted(string message)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<string>(CommandHandler_OnCommandExecuted), message);
                return;
            }
            rtbOutput.AppendText($"System: {message}{Environment.NewLine}");
            // Auto-scroll to the bottom
            rtbOutput.SelectionStart = rtbOutput.Text.Length;
            rtbOutput.ScrollToCaret();
        }

        #endregion

        #region Helper Methods

        private void UpdateStatus(string status)
        {
            lblStatus.Text = $"Status: {status}";
        }

        #endregion
    }
}

