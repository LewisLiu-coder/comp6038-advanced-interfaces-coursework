// AI-GENERATED STARTING POINT (Claude, Anthropic) - keep this label for the COMP6038 AI-use disclosure.
// Reviewed and modified by: [Luke Byca], [23/11/26]
// The DeepSeek provider label was AI-assisted with OpenAI Codex.
//
// A small on-screen box (top-left of the Game view in Play mode) where you type your own question.
// It captures the front view (and optionally the rear view), sends them through the existing
// SpatialLlmClient, and shows the answer. Uses the same system prompt and model as the experiment.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AskPanel : MonoBehaviour
{
    [Header("Drag the Expiriment object into both of these")]
    public SpatialLlmClient client;
    public SceneCapture capture;

    string question = "";
    string answer = "Type a question and press Enter or click Ask.";
    string info = "";
    bool busy;
    bool includeRear;

    GUIStyle wrapStyle;
    GUIStyle infoStyle;
    GUIStyle fieldStyle;
    GUIStyle buttonStyle;

    void OnGUI()
    {
        if (wrapStyle == null)
        {
            wrapStyle = new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 18 };
            infoStyle = new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 13 };
            fieldStyle = new GUIStyle(GUI.skin.textField) { fontSize = 18 };
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 18 };
        }

        float width = Mathf.Min(560f, Screen.width - 20f);
        GUILayout.BeginArea(new Rect(10, 10, width, Screen.height - 20), GUI.skin.box);

        GUILayout.Label(client != null && client.UsesDeepSeek ? "Ask the room (DeepSeek)" : "Ask the room", wrapStyle);

        GUI.SetNextControlName("question");
        question = GUILayout.TextField(question, fieldStyle, GUILayout.Height(34));
        includeRear = GUILayout.Toggle(includeRear, " Also send the rear view (for \"behind me\" questions)");

        bool canAsk = !busy && question.Trim().Length > 0;
        Event e = Event.current;
        bool enterPressed = e.type == EventType.KeyDown && e.keyCode == KeyCode.Return &&
                            GUI.GetNameOfFocusedControl() == "question";

        GUI.enabled = canAsk;
        bool clicked = GUILayout.Button(busy ? "Thinking..." : "Ask", buttonStyle, GUILayout.Height(36));
        GUI.enabled = true;

        if (canAsk && (clicked || enterPressed))
        {
            if (enterPressed) e.Use();
            StartCoroutine(AskRoutine(question.Trim()));
        }

        GUILayout.Space(8);
        GUILayout.Label(answer, wrapStyle);
        if (!string.IsNullOrEmpty(info)) GUILayout.Label(info, infoStyle);

        GUILayout.EndArea();
    }

    IEnumerator AskRoutine(string q)
    {
        busy = true;
        answer = "Looking at the room...";
        info = "";

        yield return new WaitForEndOfFrame();   // make sure the scene has rendered

        var images = new List<(string label, string base64Jpeg)>
        {
            ("front view (the direction the user is facing)", capture.Capture(capture.frontCamera))
        };
        if (includeRear && capture.rearCamera != null)
            images.Add(("rear view (directly behind the user)", capture.Capture(capture.rearCamera)));

        SpatialLlmClient.LlmResult res = null;
        yield return client.Ask(q, images, r => res = r);

        if (res != null && res.ok)
        {
            answer = res.answer + (res.uncertain ? "\n(The model says it is not certain.)" : "");
            info = (res.latencyMs / 1000.0).ToString("F1") + " s, " + res.promptTokens + " prompt tokens";
        }
        else
        {
            string err = res == null ? "no result" : res.error;
            if (err.Length > 200) err = err.Substring(0, 200) + "...";
            answer = "Error: " + err;
            info = "";
        }

        busy = false;
    }
}
