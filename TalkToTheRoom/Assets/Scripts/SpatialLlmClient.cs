// AI-GENERATED STARTING POINT (Claude, Anthropic) - keep this label for the COMP6038 AI-use disclosure.
// Reviewed and modified by: [Luke byca], [09/11/2026]
//
// Gemini version of SpatialLlmClient. Same class name and same Ask(...) method as the OpenAI version,
// so SceneCapture and ExperimentRunner work unchanged.
//
// Sends one or more images plus a spatial question to the Google Gemini API (generateContent REST method)
// and parses a structured JSON answer. Check Google's current docs for model names and parameters.
 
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
 
    // Reads the key from an environment variable, or from api_key.txt in the project root (gitignored).
    string GetApiKey()
    {
        string key = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        if (!string.IsNullOrEmpty(key)) return key.Trim();
 
        string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "api_key.txt"));
        if (File.Exists(path)) return File.ReadAllText(path).Trim();
        return null;
    }
 
    public IEnumerator Ask(string question, List<(string label, string base64Jpeg)> images, Action<LlmResult> done)
    {
        var result = new LlmResult();
 
        string key = GetApiKey();
        if (string.IsNullOrEmpty(key))
        {
            result.error = "No API key found. Set GEMINI_API_KEY or create api_key.txt in the project root.";
            done(result);
            yield break;
        }
        if (string.IsNullOrEmpty(model))
        {
            result.error = "Model name is empty. Set it on the SpatialLlmClient component.";
            done(result);
            yield break;
        }
 
        // Build the request body.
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
 
        var body = new JObject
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
 
        string url = baseUrl + model + ":generateContent";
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
                TryParse(responseText, result);
                break;
            }
 
            result.error = "HTTP " + status + ": " + err + " " + responseText;
            // 429 = rate limit, 5xx = server busy/overloaded (503 is common), 0 = no connection
            bool retryable = status == 429 || status >= 500 || status == 0;
            if (!retryable || attempt == maxRetries) break;
 
            yield return new WaitForSeconds(Mathf.Pow(2, attempt + 1));
        }
 
        done(result);
    }
 
    static bool TryParse(string responseText, LlmResult r)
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
 