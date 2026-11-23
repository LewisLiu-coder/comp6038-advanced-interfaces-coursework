// AI-GENERATED STARTING POINT (Claude, Anthropic) - keep this label for the COMP6038 AI-use disclosure.
// Reviewed and modified by: [Luke byca], [09/11/2026]
// The DeepSeek adapter was AI-assisted with OpenAI Codex on 23 November 2026.
// The DeepSeek speech transcription request was also AI-assisted with OpenAI Codex.
//
// Sends one or more images and a spatial question to the selected API and parses its JSON answer.
 
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;
 
public class SpatialLlmClient : MonoBehaviour
{
    private const string DeepSeekUrl = "https://api.deepseek.com/chat/completions";
    private const string DeepSeekSpeechUrl = "https://api.deepseek.com/v1/tools/asr";
    private const string DeepSeekModel = "deepseek-flash";
    private const string DeepSeekKeyVariable = "DEEPSEEK_API_KEY";

    public bool UsesDeepSeek { get; private set; }

    [Header("API (Google Gemini)")]
    public string baseUrl = "https://generativelanguage.googleapis.com/v1beta/models/";
    [Tooltip("Set a current Gemini model name that accepts image input, from Google's model list.")]
    public string model = "";
    public bool sendTemperature = true;   // untick if your model rejects the temperature parameter
    public float temperature = 0f;
    public int timeoutSeconds = 60;
    public int maxRetries = 2;
 
    [Header("Prompt")]
    [TextArea(8, 20)]
    public string systemPrompt =
        "You are the spatial reasoning component of an assistive system for visually impaired users. " +
        "You receive one or more images from the user's headset camera. The user stands at the camera " +
        "position, facing the direction of the 'front view' image. Answer the user's question about where " +
        "objects are relative to the user, using only what is visible in the images. " +
        "If the objects needed are not visible, are occluded, or you cannot judge reliably, set uncertain to true " +
        "and say what you cannot determine. Do not invent precise distances; give approximate metres only if confident. " +
        "Respond ONLY with a JSON object of this form: " +
        "{\"answer\": \"one or two short sentences suitable for speech\", " +
        "\"objects\": [\"names of the objects your answer refers to\"], " +
        "\"uncertain\": true or false}";
 
    public class LlmResult
    {
        public bool ok;
        public string error = "";
        public string rawText = "";
        public string answer = "";
        public bool uncertain = true;
        public JArray objects = new JArray();
        public double latencyMs;          // latency of the final attempt only
        public int promptTokens;
        public int completionTokens;
    }
 
    private static string DeepSeekKeyPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        ".config", "talk-to-the-room", "deepseek_api_key");

    private void Awake()
    {
#if UNITY_EDITOR
        UsesDeepSeek = !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(DeepSeekKeyVariable)) ||
            File.Exists(DeepSeekKeyPath);
#endif
    }

    private string GetApiKey()
    {
        string key = Environment.GetEnvironmentVariable(UsesDeepSeek ? DeepSeekKeyVariable : "GEMINI_API_KEY");
        if (!string.IsNullOrWhiteSpace(key)) return key.Trim();
 
        string path = UsesDeepSeek ? DeepSeekKeyPath : Path.Combine(Application.dataPath, "..", "api_key.txt");
        if (File.Exists(path)) return File.ReadAllText(path).Trim();
        return null;
    }
 
    public IEnumerator Ask(string question, List<(string label, string base64Jpeg)> images, Action<LlmResult> done)
    {
        var result = new LlmResult();
 
        string key = ReadCredential(out result.error);
        if (string.IsNullOrEmpty(key))
        {
            done(result);
            yield break;
        }
        if (!UsesDeepSeek && string.IsNullOrEmpty(model))
        {
            result.error = "Model name is empty. Set it on the SpatialLlmClient component.";
            done(result);
            yield break;
        }
 
        JObject body = UsesDeepSeek ? BuildDeepSeekBody(question, images) : BuildGeminiBody(question, images);
        string url = UsesDeepSeek ? DeepSeekUrl : baseUrl + model + ":generateContent";
        byte[] bytes = Encoding.UTF8.GetBytes(body.ToString(Newtonsoft.Json.Formatting.None));

        for (int attempt = 0; attempt <= maxRetries; attempt++)
        {
            string responseText;
            long status;
            bool netError;
            string err;

            var sw = System.Diagnostics.Stopwatch.StartNew();
            using (var req = new UnityWebRequest(url, "POST"))
            {
                req.uploadHandler = new UploadHandlerRaw(bytes);
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                if (UsesDeepSeek)
                    req.SetRequestHeader("Authorization", "Bearer " + key);
                else
                    req.SetRequestHeader("x-goog-api-key", key);
                req.timeout = timeoutSeconds;

                yield return req.SendWebRequest();

                sw.Stop();
                status = req.responseCode;
                responseText = req.downloadHandler.text;
                netError = req.result != UnityWebRequest.Result.Success;
                err = req.error;
            }
            result.latencyMs = sw.Elapsed.TotalMilliseconds;

            if (!netError)
            {
                if (UsesDeepSeek)
                    TryParseDeepSeek(responseText, result);
                else
                    TryParseGemini(responseText, result);
                break;
            }

            result.error = ("HTTP " + status + ": " + err + " " + responseText).Replace(key, "[redacted]");
            // 429 = rate limit, 5xx = server busy/overloaded (503 is common), 0 = no connection
            bool retryable = status == 429 || status >= 500 || status == 0;
            if (!retryable || attempt == maxRetries) break;

            yield return new WaitForSeconds(Mathf.Pow(2, attempt + 1));
        }

        done(result);
    }

    public IEnumerator Transcribe(byte[] wav, Action<string, string> done)
    {
        if (!UsesDeepSeek)
        {
            done(null, "Configure DeepSeek to use voice input in the Unity Editor.");
            yield break;
        }

        string key = ReadCredential(out string credentialError);
        if (string.IsNullOrEmpty(key))
        {
            done(null, credentialError);
            yield break;
        }

        var sections = new List<IMultipartFormSection>
        {
            new MultipartFormFileSection("file", wav, "question.wav", "audio/wav")
        };
        using var request = UnityWebRequest.Post(DeepSeekSpeechUrl, sections);
        request.SetRequestHeader("Authorization", "Bearer " + key);
        request.timeout = timeoutSeconds;
        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            string detail = request.responseCode == 0
                ? request.error
                : "HTTP " + request.responseCode;
            done(null, "Transcription failed (" + detail + ").");
            yield break;
        }

        string transcript = null;
        string error = null;
        try
        {
            var text = JObject.Parse(request.downloadHandler.text)["text"];
            if (text?.Type == JTokenType.String) transcript = ((string)text).Trim();
            if (string.IsNullOrWhiteSpace(transcript)) error = "No speech was recognised. Try recording again.";
        }
        catch (Newtonsoft.Json.JsonException)
        {
            error = "DeepSeek returned an unreadable transcript.";
        }
        done(transcript, error);
    }

    private string ReadCredential(out string error)
    {
        try
        {
            string key = GetApiKey();
            if (!string.IsNullOrEmpty(key))
            {
                error = "";
                return key;
            }
            error = UsesDeepSeek
                ? "No DeepSeek API key found. Set DEEPSEEK_API_KEY or save a key in " + DeepSeekKeyPath
                : "No API key found. Set GEMINI_API_KEY or create api_key.txt in the project root.";
        }
        catch (IOException)
        {
            error = "Could not read the local API key file.";
        }
        catch (UnauthorizedAccessException)
        {
            error = "The editor could not access the local API key file.";
        }
        return null;
    }

    private JObject BuildGeminiBody(string question, List<(string label, string base64Jpeg)> images)
    {
        var parts = new JArray();
        parts.Add(new JObject { ["text"] = "Question: " + question });
        foreach (var img in images)
        {
            parts.Add(new JObject { ["text"] = "Image: " + img.label });
            parts.Add(new JObject
            {
                ["inline_data"] = new JObject
                {
                    ["mime_type"] = "image/jpeg",
                    ["data"] = img.base64Jpeg
                }
            });
        }
 
        var generationConfig = new JObject { ["responseMimeType"] = "application/json" };
        if (sendTemperature) generationConfig["temperature"] = temperature;
 
        return new JObject
        {
            ["systemInstruction"] = new JObject
            {
                ["parts"] = new JArray { new JObject { ["text"] = systemPrompt } }
            },
            ["contents"] = new JArray
            {
                new JObject { ["role"] = "user", ["parts"] = parts }
            },
            ["generationConfig"] = generationConfig
        };
    }

    private JObject BuildDeepSeekBody(string question, List<(string label, string base64Jpeg)> images)
    {
        var content = new JArray(new JObject { ["type"] = "text", ["text"] = "Question: " + question });
        foreach (var image in images)
        {
            content.Add(new JObject { ["type"] = "text", ["text"] = "Image: " + image.label });
            content.Add(new JObject
            {
                ["type"] = "image_url",
                ["image_url"] = new JObject { ["url"] = "data:image/jpeg;base64," + image.base64Jpeg }
            });
        }

        var body = new JObject
        {
            ["model"] = DeepSeekModel,
            ["thinking"] = new JObject { ["type"] = "disabled" },
            ["max_tokens"] = 512,
            ["response_format"] = new JObject { ["type"] = "json_object" },
            ["messages"] = new JArray
            {
                new JObject { ["role"] = "system", ["content"] = systemPrompt },
                new JObject { ["role"] = "user", ["content"] = content }
            }
        };
        if (sendTemperature) body["temperature"] = Mathf.Clamp(temperature, 0f, 2f);
        return body;
    }

    private static void TryParseDeepSeek(string responseText, LlmResult result)
    {
        try
        {
            var root = JObject.Parse(responseText);
            var choice = (root["choices"] as JArray)?.First;
            result.promptTokens = root["usage"]?.Value<int?>("prompt_tokens") ?? 0;
            result.completionTokens = root["usage"]?.Value<int?>("completion_tokens") ?? 0;

            string text = choice?["message"]?.Value<string>("content");
            if (string.IsNullOrWhiteSpace(text) || (string)choice?["finish_reason"] == "length")
            {
                result.error = "DeepSeek returned no complete answer (finish reason: " +
                    (choice?["finish_reason"]?.ToString() ?? "unknown") + ").";
                return;
            }

            result.rawText = StripFences(text);
            var answer = JObject.Parse(result.rawText);
            if (answer["answer"]?.Type != JTokenType.String ||
                string.IsNullOrWhiteSpace(answer.Value<string>("answer")) ||
                answer["uncertain"]?.Type != JTokenType.Boolean || !(answer["objects"] is JArray objects))
            {
                result.error = "DeepSeek returned JSON without a valid answer, uncertainty flag, or object list.";
                return;
            }

            result.answer = answer.Value<string>("answer");
            result.uncertain = answer.Value<bool>("uncertain");
            result.objects = objects;
            result.ok = true;
            result.error = "";
        }
        catch (Exception e) when (e is Newtonsoft.Json.JsonException || e is InvalidOperationException ||
            e is FormatException || e is InvalidCastException || e is OverflowException || e is ArgumentException)
        {
            result.error = "DeepSeek parse error: " + e.Message;
        }
    }

    static bool TryParseGemini(string responseText, LlmResult r)
    {
        try
        {
            var root = JObject.Parse(responseText);
 
            var candidates = root["candidates"] as JArray;
            if (candidates == null || candidates.Count == 0)
            {
                // Usually means the request was blocked by a safety filter.
                string block = root["promptFeedback"]?["blockReason"]?.ToString() ?? "unknown";
                r.ok = false;
                r.error = "No candidates returned (block reason: " + block + ")";
                r.rawText = responseText;
                return false;
            }
 
            var parts = candidates[0]["content"]?["parts"] as JArray;
            if (parts == null)
            {
                string finish = candidates[0]["finishReason"]?.ToString() ?? "unknown";
                r.ok = false;
                r.error = "Response had no content (finish reason: " + finish + ")";
                r.rawText = responseText;
                return false;
            }
 
            var sb = new StringBuilder();
            foreach (var p in parts)
            {
                if (p.Value<bool?>("thought") == true) continue;   // skip any "thinking" parts
                sb.Append(p.Value<string>("text"));
            }
 
            string text = StripFences(sb.ToString());
            r.rawText = text;
 
            var parsed = JObject.Parse(text);
            r.answer = parsed.Value<string>("answer") ?? "";
            r.uncertain = parsed.Value<bool?>("uncertain") ?? true;
            r.objects = parsed["objects"] as JArray ?? new JArray();
 
            r.promptTokens = root["usageMetadata"]?["promptTokenCount"]?.Value<int>() ?? 0;
            r.completionTokens = root["usageMetadata"]?["candidatesTokenCount"]?.Value<int>() ?? 0;
            r.ok = true;
            r.error = "";
            return true;
        }
        catch (Exception e)
        {
            r.ok = false;
            r.error = "Parse error: " + e.Message;
            r.rawText = responseText;
            return false;
        }
    }
 
    // Removes ```json ... ``` wrappers if the model adds them.
    static string StripFences(string s)
    {
        s = s.Trim();
        if (!s.StartsWith("```")) return s;
 
        int firstNewline = s.IndexOf('\n');
        if (firstNewline >= 0) s = s.Substring(firstNewline + 1);
        if (s.EndsWith("```")) s = s.Substring(0, s.Length - 3);
        return s.Trim();
    }
}
