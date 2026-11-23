// AI-GENERATED STARTING POINT (Claude, Anthropic) - keep this label for the COMP6038 AI-use disclosure.
// Reviewed and modified by: [Luke Byca], [09/11/26]
// DeepSeek output routing and manual startup were AI-assisted with OpenAI Codex.
//
// Runs every question for the currently open Unity scene through the LLM client,
// repeats each question several times, and appends the results to Results/llm_results.csv
// (in the project root, next to the Assets folder).
//
// Questions come from Assets/StreamingAssets/questions.json, e.g.
// [
//   { "id": "R1-Q1", "scene": "Room1", "type": "relative_position",
//     "question": "What is to the left of the table?", "expected": "the lamp", "needs_rear": false }
// ]

using System.Collections;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ExperimentRunner : MonoBehaviour
{
    public SpatialLlmClient client;
    public SceneCapture capture;
    public bool runOnStart = true;
    [Min(1)] public int repeatsPerQuestion = 3;
    public float delayBetweenRequests = 6f;
    public string onlyQuestionIds = "";   // e.g. R1-Q3,R1-Q5 ; leave empty to run all

    IEnumerator Start()
    {
        if (runOnStart && client != null && !client.UsesDeepSeek) yield return RunAll();
    }

    [ContextMenu("Run experiment now (Play mode only)")]
    void RunFromMenu()
    {
        if (Application.isPlaying) StartCoroutine(RunAll());
    }

    IEnumerator RunAll()
    {
        yield return new WaitForEndOfFrame();   // make sure the scene has rendered at least once

        string sceneName = SceneManager.GetActiveScene().name;
        string questionsPath = Path.Combine(Application.streamingAssetsPath, "questions.json");
        if (!File.Exists(questionsPath))
        {
            Debug.LogError("Missing " + questionsPath);
            yield break;
        }
        var questions = JArray.Parse(File.ReadAllText(questionsPath));

        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Results"));
        if (client.UsesDeepSeek) dir = Path.Combine(dir, "DeepSeek");
        Directory.CreateDirectory(Path.Combine(dir, "images"));
        string csv = Path.Combine(dir, "llm_results.csv");
        if (!File.Exists(csv))
        {
            File.WriteAllText(csv,
                "timestamp,scene,question_id,question_type,question,expected,run,answer,uncertain,objects," +
                "latency_ms,prompt_tokens,completion_tokens,ok,error\n");
        }

        // Capture once per scene so every question and every repeat sees the identical image.
        string frontB64 = capture.Capture(capture.frontCamera, Path.Combine(dir, "images", sceneName + "_front.jpg"));
        string rearB64 = capture.rearCamera != null
            ? capture.Capture(capture.rearCamera, Path.Combine(dir, "images", sceneName + "_rear.jpg"))
            : null;

        foreach (JObject q in questions)
        {
            if (q.Value<string>("scene") != sceneName) continue;
            if (!string.IsNullOrEmpty(onlyQuestionIds) &&
                System.Array.IndexOf(onlyQuestionIds.Replace(" ", "").Split(','), q.Value<string>("id")) < 0) continue;

            bool needsRear = q.Value<bool?>("needs_rear") ?? false;
            var images = new List<(string label, string base64Jpeg)>
            {
                ("front view (the direction the user is facing)", frontB64)
            };
            if (needsRear && rearB64 != null)
                images.Add(("rear view (directly behind the user)", rearB64));

            for (int run = 1; run <= repeatsPerQuestion; run++)
            {
                SpatialLlmClient.LlmResult res = null;
                yield return client.Ask(q.Value<string>("question"), images, r => res = r);

                string line = string.Join(",", new[]
                {
                    Csv(System.DateTime.UtcNow.ToString("o")),
                    Csv(sceneName),
                    Csv(q.Value<string>("id")),
                    Csv(q.Value<string>("type")),
                    Csv(q.Value<string>("question")),
                    Csv(q.Value<string>("expected")),
                    run.ToString(),
                    Csv(res.answer),
                    res.uncertain.ToString(),
                    Csv(res.objects.ToString(Newtonsoft.Json.Formatting.None)),
                    res.latencyMs.ToString("F0"),
                    res.promptTokens.ToString(),
                    res.completionTokens.ToString(),
                    res.ok.ToString(),
                    Csv(res.error)
                });
                File.AppendAllText(csv, line + "\n");

                Debug.Log(q.Value<string>("id") + " run " + run + ": " + (res.ok ? res.answer : "ERROR " + res.error));

                // Pause between requests so the free-tier rate limit isn't hit.
                yield return new WaitForSeconds(delayBetweenRequests);
            }
        }

        Debug.Log("Finished scene '" + sceneName + "'. Results written to " + csv);
    }

    static string Csv(string s)
    {
        if (s == null) return "\"\"";
        return "\"" + s.Replace("\"", "\"\"").Replace("\n", " ").Replace("\r", " ") + "\"";
    }
}
