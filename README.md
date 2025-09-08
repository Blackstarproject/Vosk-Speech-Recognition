# Vosk-Speech-Recognition
See the Read Me File....
This application is designed as a robust and extensible voice assistant foundation. It's built on the principle of 
Separation of Concerns, where each major function is handled by its own dedicated class. 
This makes the code easier to manage, debug, and expand upon.

Here is a breakdown of the entire application:

High-Level Concept:
The application's core purpose is to listen for spoken commands through a microphone, interpret those commands, perform an action
based on them (in this case, a Google search), and then provide spoken feedback to the user, confirming the action and its result.

Core Technologies Used:
Vosk API: An powerful, offline, open-source speech recognition toolkit. It's responsible for the heavy lifting of converting the raw 
audio stream from your microphone into text. Being offline is a key advantage for privacy and performance.

NAudio: A popular .NET audio library. Its role here is to capture the audio from your microphone in the correct format
(16-bit, 16000 Hz, mono) that Vosk requires.

System.Speech.Synthesis: This is the .NET Framework's built-in library for Text-to-Speech (TTS). It provides the voice that reads 
the search results back to you.

Google Custom Search JSON API: This is the web service that allows the application to perform a Google search and receive clean,
structured results (in JSON format) containing the title, a descriptive snippet, and a direct link for the top result.

Architectural Breakdown (The Role of Each Class)
This application is divided into several specialized classes:

Form1.cs (The User Interface & Orchestrator)

Role: This is the main window of the application. Its primary job is to manage the UI elements (buttons, text box) and to 
initialize and connect all the backend services.

Functionality: It creates instances of the SpeechRecognizerService, CommandHandler, and TextToSpeechService. 
It then subscribes to their events, acting as the central hub that ensures when one service has a result (like recognized text), 
it gets passed to the correct service for processing (the CommandHandler).

SpeechRecognizerService.cs (The Ears)

Role: This class is a dedicated wrapper for both the Vosk and NAudio libraries. Its sole responsibility is to manage the audio input 
and speech-to-text conversion.

Functionality: It starts and stops the microphone capture, feeds the audio data to the Vosk model, and raises an OnRecognitionResult 
event whenever it successfully recognizes a complete phrase or sentence. This keeps all the complex, low-level audio logic isolated 
from the rest of the application.

CommandHandler.cs (The Brain)

Role: This is the application's central logic processor. It receives the plain text from the SpeechRecognizerService and decides 
what to do with it.

Functionality: It parses the recognized command (e.g., looking for keywords like "search google for"). Based on the command, 
it delegates the task to the appropriate service. For a search command, it calls the GoogleSearchService and then uses the 
TextToSpeechService to announce the result.

GoogleSearchService.cs (The Connection to the Web)

Role: This class, which you have open in the Canvas, handles all communication with the Google Search API.

Functionality: It takes a simple text query, constructs the proper HTTP request URL (including your API key and Search Engine ID), 
sends the request to Google's servers, and parses the JSON response it gets back. It then packages the relevant data into a simple 
SearchResult object.

TextToSpeechService.cs (The Voice)

Role: A simple service dedicated to converting text into spoken audio.

Functionality: It wraps the .NET SpeechSynthesizer class. It has one primary method, SpeakAsync, which takes a string and reads it 
aloud without blocking the rest of the application.

SearchResult.cs (The Data Container)

Role: A simple data structure class.

Functionality: Its only job is to hold the data for a single search result (Title, Snippet, and Link). This is much cleaner than 
passing complex JSON objects between your services.

Step-by-Step Execution Flow
When you say "Search Google for the weather," here is what happens in sequence:

The SpeechRecognizerService captures your voice and Vosk translates it to the text "search google for the weather".

The service fires an event, which Form1 catches.

Form1 passes the text to the CommandHandler.

The CommandHandler sees the keywords "search google for" and extracts the query "the weather".

It calls the GoogleSearchService with the query.

The GoogleSearchService sends a request to Google's API and gets back the title and snippet for the top result.

The CommandHandler receives this result and constructs a sentence like, "According to the web, the top result is: Weather - 
The Weather Channel..."

It passes this sentence to the TextToSpeechService, which speaks it aloud.

Simultaneously, the CommandHandler opens the result's link in your default web browser.

This clean, modular design makes the application very powerful and easy to extend. To add new voice commands, you only need to
modify the CommandHandler—none of the other classes need to be touched.
