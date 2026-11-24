// AI-GENERATED STARTING POINT (Claude, Anthropic) - keep this label for the COMP6038 AI-use disclosure.
// Reviewed and modified by: [Luke Byca], [23/11/26]
// The question controls, method switch, voice confirmation, spoken replies, and visionOS preview layout were AI-assisted with OpenAI Codex.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class AskPanel : MonoBehaviour
{
    [Header("References on the Experiment object")]
    public SpatialLlmClient client;
    public SceneCapture capture;

    [Header("Geometry in this room")]
    public GeometricAskPanel geometry;

    private enum AnswerMethod { Model, Geometry }

    private const float PanelWidth = 440f;
    private const int RecordingLimitSeconds = 20;
    private const string ConfirmationPrompt = "Say send or cancel.";
    private const string VoicePreference = "TalkToTheRoom.ReplyVoice";
    private static readonly (string Name, string Label)[] ReplyVoices =
    {
        ("", "Mac default"),
        ("Daniel", "Daniel (UK)"),
        ("Samantha", "Samantha (US)")
    };
    private static readonly Color32 SelectedColor = new Color32(39, 101, 166, 255);
    private static readonly Color32 ButtonColor = new Color32(56, 68, 87, 255);

    private Canvas canvas;
    private InputField questionField;
    private Button askButton;
    private Text askLabel;
    private Text rearLabel;
    private Text answerLabel;
    private Text infoLabel;
    private Button modelButton;
    private Button geometryButton;
    private AnswerMethod answerMethod;
    private Button settingsButton;
    private Text settingsLabel;
    private GameObject settingsPanel;
    private Button rearButton;
    private Button objectsButton;
    private Text objectsButtonLabel;
    private ScrollRect objectsPanel;
    private Text objectsLabel;
    private Text voiceLabel;
    private Image[] voiceChoices;
    private int selectedVoice;
    private Process speechProcess;
    private bool playbackFailed;
    private bool speakReplies;
    private Button microphoneButton;
    private Text microphoneLabel;
    private AudioClip recording;
    private Coroutine voiceSession;
    private bool voiceInputBusy;
    private bool busy;
    private bool includeRear;

    private bool CanUseModel => client != null && capture != null && capture.frontCamera != null;
    private bool CanUseSelectedMethod => answerMethod == AnswerMethod.Geometry ? geometry != null : CanUseModel;

    // The Play to Device Host needs a world-space canvas for the question panel.
    private static bool UseWorldSpaceCanvas()
    {
#if UNITY_VISIONOS && UNITY_EDITOR
        return UnityEditor.XR.VisionOS.VisionOSSettings.currentSettings?.appMode ==
            UnityEditor.XR.VisionOS.VisionOSSettings.AppMode.RealityKit;
#elif UNITY_VISIONOS
        return true;
#else
        return false;
#endif
    }

    private void Start()
    {
        if (EventSystem.current == null)
        {
            var events = new GameObject("Room Question Events", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.transform.SetParent(transform, false);
        }

        var ui = new GameObject("Ask the room UI", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        canvas = ui.GetComponent<Canvas>();
        speakReplies = Application.platform == RuntimePlatform.OSXEditor;
        bool showMicrophone = speakReplies && client != null && client.UsesDeepSeek;
        float panelHeight = showMicrophone ? 348 : 273;

        if (UseWorldSpaceCanvas() && capture != null && capture.frontCamera != null)
        {
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = capture.frontCamera;
            ui.transform.SetParent(capture.frontCamera.transform, false);
            ui.transform.localPosition = new Vector3(-0.28f, 0.18f, 1f);
            ui.transform.localScale = Vector3.one * 0.001f;
            var canvasRect = (RectTransform)ui.transform;
            canvasRect.sizeDelta = new Vector2(PanelWidth, panelHeight);
        }
        else
        {
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = ui.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
        }

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var panel = AddImage("Question panel", ui.transform, new Color32(22, 28, 38, 244));
        SetRect(panel.rectTransform, 12, 12, PanelWidth, panelHeight);

        var title = AddText("Title", panel.transform, font, 20, TextAnchor.MiddleLeft);
        SetRect(title.rectTransform, 14, 7, PanelWidth - 140, 30);
        title.fontStyle = FontStyle.Bold;
        title.text = "Ask the room";

        const float methodWidth = (PanelWidth - 36) / 2;
        string modelName = client != null && client.UsesDeepSeek ? "DeepSeek" : "Gemini";
        modelButton = AddButton(modelName, panel.transform, font, ButtonColor, out Text modelLabel);
        SetRect((RectTransform)modelButton.transform, 14, 43, methodWidth, 60);
        modelLabel.text = modelName;
        modelButton.onClick.AddListener(() => SelectMethod(AnswerMethod.Model));

        geometryButton = AddButton("Geometry", panel.transform, font, ButtonColor, out Text geometryLabel);
        SetRect((RectTransform)geometryButton.transform, 22 + methodWidth, 43, methodWidth, 60);
        geometryLabel.text = "Geometry";
        geometryButton.onClick.AddListener(() => SelectMethod(AnswerMethod.Geometry));
        answerMethod = !CanUseModel && geometry != null ? AnswerMethod.Geometry : AnswerMethod.Model;

        AddSettings(panel.transform, font, panelHeight);

        var fieldImage = AddImage("Question input", panel.transform, new Color32(45, 56, 70, 255));
        SetRect(fieldImage.rectTransform, 14, 111, PanelWidth - 124, 37);
        questionField = fieldImage.gameObject.AddComponent<InputField>();
        questionField.targetGraphic = fieldImage;
        questionField.lineType = InputField.LineType.SingleLine;
        questionField.contentType = InputField.ContentType.Standard;
        questionField.keyboardType = TouchScreenKeyboardType.Default;
        questionField.characterLimit = 512;

        var questionText = AddText("Question text", fieldImage.transform, font, 16, TextAnchor.MiddleLeft);
        questionText.supportRichText = false;
        StretchInside(questionText.rectTransform, 9);
        questionField.textComponent = questionText;

        var placeholder = AddText("Question placeholder", fieldImage.transform, font, 16, TextAnchor.MiddleLeft);
        StretchInside(placeholder.rectTransform, 9);
        placeholder.color = new Color32(185, 199, 212, 255);
        placeholder.text = "Type or dictate a question";
        questionField.placeholder = placeholder;

        if (showMicrophone)
        {
            microphoneButton = AddButton("Voice question", panel.transform, font, SelectedColor, out microphoneLabel);
            SetRect((RectTransform)microphoneButton.transform, 14, 160, PanelWidth - 28, 60);
            microphoneLabel.fontSize = 21;
            microphoneButton.onClick.AddListener(ToggleVoiceQuestion);
            placeholder.text = "Type a question";
        }

        askButton = AddButton("Ask", panel.transform, font, ButtonColor, out askLabel);
        SetRect((RectTransform)askButton.transform, PanelWidth - 102, 111, 88, 37);
        askButton.onClick.AddListener(() => SubmitQuestion(questionField.text));

        questionField.onValueChanged.AddListener(_ => UpdateInputControls());
        if (!TouchScreenKeyboard.isSupported)
            questionField.onSubmit.AddListener(SubmitQuestion);

        answerLabel = AddText("Answer", panel.transform, font, 17, TextAnchor.UpperLeft);
        SetRect(answerLabel.rectTransform, 14, showMicrophone ? 233 : 162, PanelWidth - 28, 76);
        answerLabel.resizeTextForBestFit = true;
        answerLabel.resizeTextMinSize = 13;
        answerLabel.resizeTextMaxSize = 17;
        answerLabel.supportRichText = false;
        answerLabel.text = showMicrophone ? "" : "Enter a question, then select Ask.";

        infoLabel = AddText("Response details", panel.transform, font, 13, TextAnchor.MiddleLeft);
        SetRect(infoLabel.rectTransform, 14, panelHeight - 39, PanelWidth - 28, 31);
        infoLabel.color = new Color32(185, 199, 212, 255);
        infoLabel.supportRichText = false;
        UpdateMethodControls();
        UpdateInputControls();
    }

    private void SelectMethod(AnswerMethod method)
    {
        if (busy || voiceInputBusy || method == answerMethod) return;

        answerMethod = method;
        StopSpeaking();
        answerLabel.text = "";
        infoLabel.text = "";
        SetObjectList("");
        ShowObjectList(false);
        UpdateMethodControls();
        UpdateInputControls();
    }

    private void UpdateMethodControls()
    {
        bool useGeometry = answerMethod == AnswerMethod.Geometry;
        modelButton.image.color = useGeometry ? ButtonColor : SelectedColor;
        geometryButton.image.color = useGeometry ? SelectedColor : ButtonColor;
        rearButton.gameObject.SetActive(!useGeometry);
        objectsButton.gameObject.SetActive(useGeometry);
    }

    private void AddSettings(Transform panel, Font font, float panelHeight)
    {
        settingsButton = AddButton("Settings", panel, font, ButtonColor, out settingsLabel);
        SetRect((RectTransform)settingsButton.transform, PanelWidth - 118, 8, 104, 28);
        settingsButton.onClick.AddListener(() => SetSettingsVisible(!settingsPanel.activeSelf));

        var background = AddImage("Question settings", panel, new Color32(22, 28, 38, 244));
        SetRect(background.rectTransform, 0, panelHeight + 8, PanelWidth, speakReplies ? 123 : 53);
        settingsPanel = background.gameObject;

        rearButton = AddButton("Rear view", background.transform, font, ButtonColor, out rearLabel);
        SetRect((RectTransform)rearButton.transform, 14, 10, 164, 33);
        rearButton.onClick.AddListener(ToggleRearView);
        rearButton.interactable = capture != null && capture.rearCamera != null;
        rearLabel.text = "Rear view: Off";

        objectsButton = AddButton("Recognised objects", background.transform, font, ButtonColor, out objectsButtonLabel);
        SetRect((RectTransform)objectsButton.transform, 14, 10, 164, 33);
        objectsButton.onClick.AddListener(() => ShowObjectList(!objectsPanel.gameObject.activeSelf));

        if (speakReplies)
        {
            var voiceButton = AddButton("Voice replies", background.transform, font, ButtonColor, out voiceLabel);
            SetRect((RectTransform)voiceButton.transform, 186, 10, 164, 33);
            voiceButton.onClick.AddListener(ToggleVoiceReplies);
            voiceLabel.text = "Reply audio: On";
            AddVoiceChoices(background.transform, font);
        }

        var objectList = AddImage("Recognised objects", panel, new Color32(22, 28, 38, 244));
        objectList.gameObject.AddComponent<RectMask2D>();
        objectsPanel = objectList.gameObject.AddComponent<ScrollRect>();
        objectsPanel.horizontal = false;
        objectsPanel.movementType = ScrollRect.MovementType.Clamped;
        objectsLabel = AddText("Object list", objectList.transform, font, 14, TextAnchor.UpperLeft);
        objectsLabel.supportRichText = false;
        objectsPanel.content = objectsLabel.rectTransform;
        SetObjectList("");
        ShowObjectList(false);
        SetSettingsVisible(false);
    }

    private void SetSettingsVisible(bool visible)
    {
        settingsPanel.SetActive(visible);
        settingsLabel.text = visible ? "Close" : "Settings";
        var settingsRect = (RectTransform)settingsPanel.transform;
        float top = -settingsRect.anchoredPosition.y + (visible ? settingsRect.rect.height + 8 : 0);
        SetRect((RectTransform)objectsPanel.transform, 0, top, PanelWidth, 192);
    }

    private void SetObjectList(string text)
    {
        objectsLabel.text = text;
        SetRect(objectsLabel.rectTransform, 10, 8, PanelWidth - 20, 0);
        objectsLabel.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, objectsLabel.preferredHeight + 8);
        objectsButton.interactable = text.Length > 0;
    }

    private void ShowObjectList(bool show)
    {
        objectsPanel.gameObject.SetActive(show);
        objectsButtonLabel.text = show ? "Hide recognised objects" : "Show recognised objects";
        if (show) objectsPanel.verticalNormalizedPosition = 1;
    }

    private void ToggleRearView()
    {
        includeRear = !includeRear;
        rearLabel.text = includeRear ? "Rear view: On" : "Rear view: Off";
    }

    private void ToggleVoiceReplies()
    {
        speakReplies = !speakReplies;
        voiceLabel.text = speakReplies ? "Reply audio: On" : "Reply audio: Off";
        if (!speakReplies) StopSpeaking();
    }

    private void AddVoiceChoices(Transform panel, Font font)
    {
        var label = AddText("Reply voice label", panel, font, 15, TextAnchor.MiddleLeft);
        SetRect(label.rectTransform, 14, 51, PanelWidth - 28, 21);
        label.text = "Reply voice";

        voiceChoices = new Image[ReplyVoices.Length];
        const float gap = 8;
        float width = (PanelWidth - 28 - gap * (ReplyVoices.Length - 1)) / ReplyVoices.Length;
        for (int i = 0; i < ReplyVoices.Length; i++)
        {
            int index = i;
            var option = AddButton(ReplyVoices[i].Label, panel, font, Color.white, out Text title);
            SetRect((RectTransform)option.transform, 14 + i * (width + gap), 77, width, 32);
            title.text = ReplyVoices[i].Label;
            voiceChoices[i] = option.image;
            option.onClick.AddListener(() => SelectReplyVoice(index));
        }
        selectedVoice = Mathf.Clamp(PlayerPrefs.GetInt(VoicePreference, 0), 0, ReplyVoices.Length - 1);
        UpdateVoiceChoices();
    }

    private void SelectReplyVoice(int index)
    {
        selectedVoice = index;
        PlayerPrefs.SetInt(VoicePreference, selectedVoice);
        PlayerPrefs.Save();
        UpdateVoiceChoices();
    }

    private void UpdateVoiceChoices()
    {
        for (int i = 0; i < voiceChoices.Length; i++)
            voiceChoices[i].color = i == selectedVoice ? SelectedColor : ButtonColor;
    }

    private bool SpeakText(string reply)
    {
        StopSpeaking();
        playbackFailed = false;

        try
        {
            string voice = ReplyVoices[selectedVoice].Name;
            speechProcess = Process.Start(new ProcessStartInfo
            {
                FileName = "/usr/bin/say",
                Arguments = voice.Length == 0 ? "-f -" : "-v " + voice + " -f -",
                UseShellExecute = false,
                RedirectStandardInput = true
            });
            if (speechProcess == null)
            {
                infoLabel.text = "Could not start spoken playback.";
                return false;
            }

            // Pass plain text on stdin so the reply is never interpreted as shell arguments
            // or as embedded speech synthesizer commands.
            using var input = speechProcess.StandardInput;
            input.WriteLine(reply.Replace('[', ' ').Replace(']', ' '));
            return true;
        }
        catch (Exception e) when (e is IOException || e is InvalidOperationException ||
            e is System.ComponentModel.Win32Exception)
        {
            StopSpeaking();
            infoLabel.text = "Could not play the spoken reply.";
            return false;
        }
    }

    private void StopSpeaking()
    {
        if (speechProcess == null) return;
        try
        {
            if (!speechProcess.HasExited) speechProcess.Kill();
        }
        catch (Exception e) when (e is InvalidOperationException || e is System.ComponentModel.Win32Exception)
        {
            // The speech player may have already finished.
        }
        finally
        {
            speechProcess.Dispose();
            speechProcess = null;
        }
    }

    private void ToggleVoiceQuestion()
    {
        if (voiceInputBusy)
        {
            CancelVoiceQuestion();
            infoLabel.text = "Cancelled. The question was not sent.";
            return;
        }

        if (busy || !CanUseSelectedMethod) return;
        StopSpeaking();
        SetSettingsVisible(false);
        questionField.DeactivateInputField();
        voiceSession = StartCoroutine(AskByVoice());
    }

    private IEnumerator AskByVoice()
    {
        voiceInputBusy = true;
        UpdateInputControls();
        yield return null;

        string confirmedQuestion = null;
        try
        {
            string question = null;
            yield return ListenAndTranscribe(false, text => question = text);
            if (string.IsNullOrWhiteSpace(question)) yield break;

            questionField.text = question;
            infoLabel.text = "Reading the question back...";
            string prompt = "I heard: " + question + " " + ConfirmationPrompt;
            for (int attempt = 0; attempt < 2; attempt++)
            {
                if (!SpeakText(prompt)) yield break;
                while (speechProcess != null) yield return null;
                if (playbackFailed) yield break;

                // Let playback finish on the output device before opening the microphone again.
                yield return new WaitForSecondsRealtime(0.35f);
                string command = null;
                yield return ListenAndTranscribe(true, text => command = text);
                Confirmation confirmation = ParseVoiceCommand(command);
                if (confirmation == Confirmation.Send)
                {
                    confirmedQuestion = questionField.text;
                    break;
                }
                if (confirmation == Confirmation.Cancel)
                {
                    infoLabel.text = "Cancelled. The question was not sent.";
                    break;
                }

                if (attempt == 0)
                {
                    infoLabel.text = "Confirmation unclear. Wait for Listening, then say Send or Cancel.";
                    prompt = "I didn't catch that. " + ConfirmationPrompt;
                }
                else if (!string.IsNullOrWhiteSpace(command))
                {
                    infoLabel.text = "Confirmation unclear. Review the text and select Ask to send.";
                }
            }
        }
        finally
        {
            EndRecording();
            voiceSession = null;
            voiceInputBusy = false;
            UpdateInputControls();
        }

        if (confirmedQuestion != null) SubmitQuestion(confirmedQuestion);
    }

    private enum Confirmation { None, Send, Cancel }

    private static Confirmation ParseVoiceCommand(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return Confirmation.None;
        string command = Regex.Replace(text.ToLowerInvariant(), @"[\p{P}\s]+", " ").Trim();

        // Transcripts can repeat the instruction. Only accept complete send instructions.
        const string sendInstruction = @"send(?: (?:it|(?:(?:the|this|a|my) )?questions?))?";
        if (Regex.IsMatch(command, $@"\A(?:please )?{sendInstruction}(?: {sendInstruction})*(?: please)?\z"))
            return Confirmation.Send;

        switch (command)
        {
            case "cancel":
            case "cancel the question":
            case "cancel this question":
            case "please cancel the question":
            case "cancel the question please":
            case "don t send":
            case "don t send the question":
            case "do not send":
            case "do not send the question":
                return Confirmation.Cancel;
        }
        return command.Replace(" ", "") switch
        {
            "发送" or "發送" or "发送问题" or "發送問題" or "确认发送" or "確認發送" => Confirmation.Send,
            "取消" or "取消问题" or "取消問題" or "不要发送" or "不要發送" => Confirmation.Cancel,
            _ => Confirmation.None
        };
    }

    private IEnumerator ListenAndTranscribe(bool confirmation, Action<string> receive)
    {
        if (Microphone.devices.Length == 0)
        {
            infoLabel.text = "No microphone available. Check macOS microphone permissions.";
            yield break;
        }

        int timeLimit = confirmation ? 12 : RecordingLimitSeconds;
        Microphone.GetDeviceCaps(null, out int minimumRate, out int maximumRate);
        int captureRate = AudioSettings.outputSampleRate;
        if (captureRate <= 0) captureRate = SpeechWav.SampleRate;
        if (minimumRate > 0) captureRate = Mathf.Max(captureRate, minimumRate);
        if (maximumRate > 0) captureRate = Mathf.Min(captureRate, maximumRate);
        recording = Microphone.Start(null, false, timeLimit, captureRate);
        if (recording == null)
        {
            infoLabel.text = "Could not start the microphone. Allow access for Unity and try again.";
            yield break;
        }

        infoLabel.text = confirmation ? "Listening for confirmation. Say Send or Cancel." :
            "Listening. Pause when you finish.";
        var detector = new SpeechPauseDetector(recording.frequency, recording.channels);
        int recordedFrames = 0;
        double start = Time.realtimeSinceStartupAsDouble;
        double waitForSpeech = confirmation ? 8 : 7;
        const float pause = 1.05f;
        while (Time.realtimeSinceStartupAsDouble - start < timeLimit)
        {
            recordedFrames = Mathf.Clamp(Mathf.Max(recordedFrames, Microphone.GetPosition(null)), 0, recording.samples);
            detector.Inspect(recording, recordedFrames);
            if (detector.HasSpeech && detector.SilenceSeconds >= pause) break;
            if (!detector.HasSpeech && Time.realtimeSinceStartupAsDouble - start >= waitForSpeech) break;
            yield return null;
        }

        byte[] wav = null;
        if (detector.HasSpeech)
        {
            int padding = recording.frequency / 5;
            int first = Mathf.Max(0, detector.StartFrame - padding);
            int last = Mathf.Min(recordedFrames, detector.EndFrame + padding);
            wav = SpeechWav.Encode(recording, last - first, first);
        }
        EndRecording();

        if (wav == null)
        {
            infoLabel.text = confirmation ? "No confirmation heard. Review the text before selecting Ask." :
                "No speech heard. Check the microphone and try again.";
            yield break;
        }

        infoLabel.text = confirmation ? "Checking confirmation..." : "Transcribing the question...";
        yield return client.Transcribe(wav, (transcript, error) =>
        {
            if (error != null) infoLabel.text = error;
            else receive(transcript);
        });
    }

    private void EndRecording()
    {
        if (recording == null) return;
        Microphone.End(null);
        Destroy(recording);
        recording = null;
    }

    private void CancelVoiceQuestion()
    {
        if (voiceSession != null) StopCoroutine(voiceSession);
        voiceSession = null;
        voiceInputBusy = false;
        EndRecording();
        StopSpeaking();
        if (canvas != null) UpdateInputControls();
    }

    private void Update()
    {
        if (speechProcess == null || !speechProcess.HasExited) return;
        playbackFailed = speechProcess.ExitCode != 0;
        if (playbackFailed) infoLabel.text = "Could not play the spoken prompt.";
        StopSpeaking();
    }

    private void SubmitQuestion(string question)
    {
        if (busy || voiceInputBusy || string.IsNullOrWhiteSpace(question) || !CanUseSelectedMethod)
            return;

        questionField.DeactivateInputField();
        StopSpeaking();
        StartCoroutine(AskRoutine(question.Trim()));
    }

    private void UpdateInputControls()
    {
        questionField.interactable = !voiceInputBusy;
        askButton.interactable = !busy && !voiceInputBusy && !string.IsNullOrWhiteSpace(questionField.text) &&
            CanUseSelectedMethod;
        askLabel.text = busy ? "Asking..." : "Ask";
        settingsButton.interactable = !voiceInputBusy;
        modelButton.interactable = !busy && !voiceInputBusy && CanUseModel;
        geometryButton.interactable = !busy && !voiceInputBusy && geometry != null;
        if (microphoneButton != null)
        {
            microphoneButton.interactable = !busy && CanUseSelectedMethod;
            microphoneLabel.text = voiceInputBusy ? "Cancel voice question" : "Speak a question";
        }
    }

    private IEnumerator AskRoutine(string question)
    {
        busy = true;
        answerLabel.text = "Looking at the room...";
        infoLabel.text = "";
        UpdateInputControls();
        bool sendRear = includeRear;

        try
        {
            if (answerMethod == AnswerMethod.Geometry)
            {
                ShowObjectList(false);
                SetObjectList("");
                yield return null;
                var geometryResult = geometry.Ask(question);
                ShowAnswer(geometryResult.Answer, geometryResult.Details);
                SetObjectList(geometryResult.ObjectList);
                yield break;
            }

            yield return new WaitForEndOfFrame();

            var images = new List<(string label, string base64Jpeg)>();
            bool hideCanvas = canvas.renderMode == RenderMode.WorldSpace;
            if (hideCanvas) canvas.enabled = false;
            try
            {
                images.Add(("front view (the direction the user is facing)", capture.Capture(capture.frontCamera)));
                if (sendRear && capture.rearCamera != null)
                    images.Add(("rear view (directly behind the user)", capture.Capture(capture.rearCamera)));
            }
            finally
            {
                if (hideCanvas) canvas.enabled = true;
            }

            SpatialLlmClient.LlmResult result = null;
            yield return client.Ask(question, images, value => result = value);

            if (result != null && result.ok)
            {
                string reply = result.answer + (result.uncertain ? "\n(The model says it is not certain.)" : "");
                string details = (result.latencyMs / 1000.0).ToString("F1") + " s, " + result.promptTokens + " prompt tokens";
                ShowAnswer(reply, details);
            }
            else
            {
                string error = result?.error ?? "no result";
                if (error.Length > 200) error = error.Substring(0, 200) + "...";
                answerLabel.text = "Error: " + error;
            }
        }
        finally
        {
            busy = false;
            UpdateInputControls();
        }
    }

    private void ShowAnswer(string reply, string details)
    {
        answerLabel.text = reply;
        infoLabel.text = details;
        if (speakReplies && !string.IsNullOrWhiteSpace(reply)) SpeakText(reply);
    }

    private void OnDisable()
    {
        CancelVoiceQuestion();
        if (canvas != null) canvas.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        if (canvas == null) return;
        canvas.gameObject.SetActive(true);
        UpdateInputControls();
    }

    private void OnDestroy()
    {
        if (canvas != null) Destroy(canvas.gameObject);
    }

    private static Image AddImage(string name, Transform parent, Color color)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.color = color;
        return image;
    }

    private static Text AddText(string name, Transform parent, Font font, int fontSize, TextAnchor alignment)
    {
        var text = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        text.transform.SetParent(parent, false);
        text.font = font;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = Color.white;
        text.raycastTarget = false;
        return text;
    }

    private static Button AddButton(string name, Transform parent, Font font, Color color, out Text label)
    {
        var image = AddImage(name, parent, color);
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        label = AddText(name + " label", image.transform, font, 15, TextAnchor.MiddleCenter);
        StretchInside(label.rectTransform, 4);
        return button;
    }

    private static void SetRect(RectTransform rect, float left, float top, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(left, -top);
        rect.sizeDelta = new Vector2(width, height);
    }

    private static void StretchInside(RectTransform rect, float inset)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.right * inset;
        rect.offsetMax = Vector2.left * inset;
    }
}
