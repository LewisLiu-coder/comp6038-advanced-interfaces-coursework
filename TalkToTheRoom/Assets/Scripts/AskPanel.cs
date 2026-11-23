// AI-GENERATED STARTING POINT (Claude, Anthropic) - keep this label for the COMP6038 AI-use disclosure.
// Reviewed and modified by: [Luke Byca], [23/11/26]
// The DeepSeek provider label, native-keyboard input, and microphone controls were AI-assisted with OpenAI Codex.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class AskPanel : MonoBehaviour
{
    [Header("References on the Experiment object")]
    public SpatialLlmClient client;
    public SceneCapture capture;

    private const float PanelWidth = 440f;
    private const float PanelHeight = 248f;
    private const int RecordingLimitSeconds = 20;

    private Canvas canvas;
    private InputField questionField;
    private Button askButton;
    private Text askLabel;
    private Text rearLabel;
    private Text answerLabel;
    private Text infoLabel;
    private Button microphoneButton;
    private Text microphoneLabel;
    private AudioClip recording;
    private int recordedFrames;
    private double recordingDeadline;
    private Coroutine transcription;
    private bool transcribing;
    private bool busy;
    private bool includeRear;

    private bool VoiceInputBusy => recording != null || transcribing;

    private void Start()
    {
        if (EventSystem.current == null)
        {
            var events = new GameObject("Room1 Question Events", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.transform.SetParent(transform, false);
        }

        var ui = new GameObject("Ask the room UI", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        canvas = ui.GetComponent<Canvas>();

#if UNITY_VISIONOS && !UNITY_EDITOR
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = capture.frontCamera;
        ui.transform.SetParent(capture.frontCamera.transform, false);
        ui.transform.localPosition = new Vector3(-0.28f, 0.18f, 1f);
        ui.transform.localScale = Vector3.one * 0.001f;
        var canvasRect = (RectTransform)ui.transform;
        canvasRect.sizeDelta = new Vector2(PanelWidth, PanelHeight);
#else
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = ui.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
#endif

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var panel = AddImage("Question panel", ui.transform, new Color32(22, 28, 38, 244));
        SetRect(panel.rectTransform, 12, 12, PanelWidth, PanelHeight);

        var title = AddText("Title", panel.transform, font, 20, TextAnchor.MiddleLeft);
        SetRect(title.rectTransform, 14, 7, PanelWidth - 28, 30);
        title.fontStyle = FontStyle.Bold;
        title.text = client != null && client.UsesDeepSeek ? "Ask the room (DeepSeek)" : "Ask the room";

        var fieldImage = AddImage("Question input", panel.transform, new Color32(45, 56, 70, 255));
        SetRect(fieldImage.rectTransform, 14, 43, PanelWidth - 28, 37);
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

        bool showMicrophone = Application.platform == RuntimePlatform.OSXEditor && client != null && client.UsesDeepSeek;
        var rearButton = AddButton("Rear view", panel.transform, font, new Color32(56, 68, 87, 255), out rearLabel);
        SetRect((RectTransform)rearButton.transform, 14, 87, showMicrophone ? 144 : 232, 33);
        rearButton.onClick.AddListener(ToggleRearView);
        rearButton.interactable = capture != null && capture.rearCamera != null;
        rearLabel.text = "Rear view: Off";

        if (showMicrophone)
        {
            microphoneButton = AddButton("Microphone", panel.transform, font, new Color32(56, 68, 87, 255), out microphoneLabel);
            SetRect((RectTransform)microphoneButton.transform, 166, 87, 134, 33);
            microphoneButton.onClick.AddListener(ToggleRecording);
            placeholder.text = "Type a question or use the microphone";
        }

        askButton = AddButton("Ask", panel.transform, font, new Color32(39, 101, 166, 255), out askLabel);
        SetRect((RectTransform)askButton.transform, PanelWidth - 132, 87, 118, 33);
        askButton.onClick.AddListener(() => SubmitQuestion(questionField.text));

        questionField.onValueChanged.AddListener(_ => UpdateInputControls());
        if (!TouchScreenKeyboard.isSupported)
            questionField.onSubmit.AddListener(SubmitQuestion);

        answerLabel = AddText("Answer", panel.transform, font, 17, TextAnchor.UpperLeft);
        SetRect(answerLabel.rectTransform, 14, 130, PanelWidth - 28, 84);
        answerLabel.resizeTextForBestFit = true;
        answerLabel.resizeTextMinSize = 13;
        answerLabel.resizeTextMaxSize = 17;
        answerLabel.supportRichText = false;
        answerLabel.text = "Enter a question, then select Ask.";

        infoLabel = AddText("Response details", panel.transform, font, 13, TextAnchor.MiddleLeft);
        SetRect(infoLabel.rectTransform, 14, 221, PanelWidth - 28, 19);
        infoLabel.color = new Color32(185, 199, 212, 255);
        UpdateInputControls();
    }

    private void ToggleRearView()
    {
        includeRear = !includeRear;
        rearLabel.text = includeRear ? "Rear view: On" : "Rear view: Off";
    }

    private void ToggleRecording()
    {
        if (busy || transcribing) return;
        if (recording != null)
        {
            StopRecording();
            return;
        }

        if (Microphone.devices.Length == 0)
        {
            infoLabel.text = "No microphone is available. Check macOS Microphone permissions.";
            return;
        }
        recording = Microphone.Start(null, false, RecordingLimitSeconds, SpeechWav.SampleRate);
        if (recording == null)
        {
            infoLabel.text = "Could not start recording. Allow microphone access for Unity and try again.";
            return;
        }

        recordedFrames = 0;
        recordingDeadline = Time.realtimeSinceStartupAsDouble + RecordingLimitSeconds;
        questionField.DeactivateInputField();
        infoLabel.text = "Recording. Select Stop when you have finished speaking.";
        UpdateInputControls();
    }

    private void Update()
    {
        if (recording == null) return;
        recordedFrames = Mathf.Max(recordedFrames, Microphone.GetPosition(null));
        if (Time.realtimeSinceStartupAsDouble >= recordingDeadline)
            StopRecording();
    }

    private void StopRecording()
    {
        AudioClip clip = recording;
        recording = null;
        int frames = Mathf.Min(clip.samples, Mathf.Max(recordedFrames, Microphone.GetPosition(null)));
        Microphone.End(null);

        byte[] wav;
        try
        {
            wav = SpeechWav.Encode(clip, frames);
        }
        finally
        {
            Destroy(clip);
        }

        if (wav == null)
        {
            infoLabel.text = "No usable audio. Check microphone access and try again.";
            UpdateInputControls();
            return;
        }
        transcription = StartCoroutine(FillQuestionFromRecording(wav));
    }

    private IEnumerator FillQuestionFromRecording(byte[] wav)
    {
        transcribing = true;
        infoLabel.text = "Transcribing...";
        UpdateInputControls();

        try
        {
            yield return client.Transcribe(wav, (transcript, error) =>
            {
                if (error != null)
                {
                    infoLabel.text = error;
                    return;
                }

                questionField.text = transcript;
                infoLabel.text = "Review the transcript, then select Ask.";
            });
        }
        finally
        {
            transcribing = false;
            transcription = null;
            UpdateInputControls();
        }
    }

    private void SubmitQuestion(string question)
    {
        if (busy || VoiceInputBusy || string.IsNullOrWhiteSpace(question) || client == null ||
            capture == null || capture.frontCamera == null)
            return;

        questionField.DeactivateInputField();
        StartCoroutine(AskRoutine(question.Trim()));
    }

    private void UpdateInputControls()
    {
        questionField.interactable = !VoiceInputBusy;
        askButton.interactable = !busy && !VoiceInputBusy && !string.IsNullOrWhiteSpace(questionField.text) &&
            client != null && capture != null && capture.frontCamera != null;
        askLabel.text = busy ? "Asking..." : "Ask";
        if (microphoneButton != null)
        {
            microphoneButton.interactable = !busy && !transcribing;
            microphoneLabel.text = recording != null ? "Stop" : transcribing ? "Transcribing..." : "Microphone";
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
                answerLabel.text = result.answer + (result.uncertain ? "\n(The model says it is not certain.)" : "");
                infoLabel.text = (result.latencyMs / 1000.0).ToString("F1") + " s, " + result.promptTokens + " prompt tokens";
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

    private void OnDisable()
    {
        if (recording != null)
        {
            Microphone.End(null);
            Destroy(recording);
            recording = null;
        }
        if (transcription != null)
        {
            StopCoroutine(transcription);
            transcription = null;
            transcribing = false;
        }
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
