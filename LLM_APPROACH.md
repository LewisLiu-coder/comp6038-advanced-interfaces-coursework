# LLM approach (Approach 1): status and how to run it

Author: Luke Byca. Last updated: 16 Nov 2026.
Project: COMP6038 Advanced Interfaces, option 2 "Talk to the Room".

This file records what has been built for the multimodal LLM approach, how to run it, what is still to do, and what the rest of the group needs to decide. Numbers below are preliminary. Final results will be added after the full run.

## 1. What it does

1. Two virtual cameras (front and rear) are mounted on a `User` object inside a Unity scene.
2. `SceneCapture` renders each camera to an image (JPEG).
3. `SpatialLlmClient` sends the question and the image(s) to the Google Gemini API (`generateContent`) with a system prompt asking for a JSON answer: `{answer, objects, uncertain}`.
4. `ExperimentRunner` reads the questions from `questions.json`, runs them, and appends one row per run to `Results/llm_results.csv` (answer, uncertainty flag, latency, token counts, success/error).

Left and right are always from the user's point of view, facing the direction of the front camera. Questions marked `needs_rear` also send the rear image.

## 2. Files

| File | Purpose |
|---|---|
| `Assets/Scripts/SpatialLlmClient.cs` | Gemini and DeepSeek requests, retries, parsing |
| `Assets/Scripts/SceneCapture.cs` | Renders cameras to JPEG (render request for URP, with fallback) |
| `Assets/Scripts/ExperimentRunner.cs` | Runs the questions, writes the CSV |
| `Assets/StreamingAssets/questions.json` | The question set (see section 4) |
| `Assets/Scenes/Room1.unity` | Primitive-object room (cube, sphere, cylinder) |
| `Assets/Scenes/Room2.unity` | Furniture room (see section 4) |
| `Results/llm_results.csv` | Results log (one row per request) |
| `Results/images/` | The exact images sent to the model (`Room1_front.jpg`, etc.) |

## 3. How to run it

1. Pull the latest `main`. Open `TalkToTheRoom` in Unity 6000.6.2f1.
2. Create a file called `api_key.txt` next to the `Assets` folder containing your own Gemini API key (or set the `GEMINI_API_KEY` environment variable). **Never commit a key.** `api_key.txt` is in `.gitignore`. Check GitHub Desktop's Changes list before every commit.
3. Open a scene (`Room1` or `Room2`). Click the `Experiment` object and check:
   - Spatial Llm Client: **Model** is set. Timeout Seconds 180, Max Retries 1.
   - Experiment Runner: Repeats Per Question, Delay Between Requests (6 s), **Only Question Ids** (comma-separated, no spaces, empty = all questions for that scene).
   - **Run On Start** is ticked only while you actually want a run. Untick it again before committing.
4. Press Play. Results append to `Results/llm_results.csv`. Only questions whose `scene` matches the open scene are run.

Settings (such as Only Question Ids) are stored per scene, so each scene's `Experiment` object has its own copy.

### DeepSeek on a local development machine

The Unity Editor uses `deepseek-flash` when you set `DEEPSEEK_API_KEY` for the editor process or save your DeepSeek key on one line in `~/.config/talk-to-the-room/deepseek_api_key`. The path is relative to your home directory and outside the Git repository. Unity checks the provider on entry to Play mode. With neither credential source set, the existing Gemini configuration is used.

For a one-question check, open `Room1`, press Play and use **Ask the room (DeepSeek)**. In DeepSeek mode, the experiment does not start when you enter Play mode. To run the question set, select the **Experiment** object, set **Only Question Ids** and **Repeats Per Question**, and use **Run experiment now (Play mode only)** in the **Experiment Runner** component menu. Start with one question and one repeat to check the request.

DeepSeek experiment output is stored locally in the ignored `Results/DeepSeek/` directory. It includes the CSV and the exact images. Keep the model name with any results shared for comparison. The DeepSeek credential lookup is enabled in the Unity Editor only.

AI-use disclosure: OpenAI Codex assisted with the initial DeepSeek adapter, provider label, and local experiment configuration on 23 November 2026. See the [DeepSeek vision API documentation](https://api-docs.deepseek.com/guides/vision/).

#### Verification on 23 November 2026

The macOS Unity Editor sent the Room2 front image and the question “What is to the right of the table?” through `SpatialLlmClient`. DeepSeek returned a structured answer identifying the red armchair.

For the [scored 27-question run](TalkToTheRoom/Results/deepseek_results_2026-11-23.csv), the same API request format was used directly with the saved screenshots and scene prompts from commit `56af530`. Each question was asked once with `deepseek-flash`, temperature 0, and thinking disabled. Questions marked `needs_rear` included both views. All 27 requests returned parseable responses. The answers were checked against the reference answers by meaning. Only fully correct answers counted toward accuracy. Additional errors outside the question, such as the direction in `R1-Q10`, are noted in the CSV.

| Room | Fully correct | Partial | Incorrect |
|---|---:|---:|---:|
| Room1 | 15 | 0 | 2 |
| Room2 | 8 | 1 | 1 |
| Total | 23 (85.2%) | 1 | 3 |

#### Revised Room2 evaluation on 25 November 2026

Each method answered the same 16 questions once on the revised layout in the macOS Unity Editor. Geometry used scene meshes. DeepSeek used the front screenshot for every question and the rear screenshot when the case required it.

| Method | Correct | Partial | Incorrect |
| --- | ---: | ---: | ---: |
| Geometry | 8 | 1 | 7 |
| DeepSeek | 14 | 1 | 1 |

The [full test document](TalkToTheRoom/Results/room2-revised-2026-11-25/Room2_Layout_Test_Results.docx) records the reference answers, actual replies and grades. The [case data](TalkToTheRoom/Results/room2-revised-2026-11-25/results.json) includes DeepSeek request timings. The [front](TalkToTheRoom/Results/room2-revised-2026-11-25/Room2_front.jpg) and [rear](TalkToTheRoom/Results/room2-revised-2026-11-25/Room2_rear.jpg) images are the exact inputs used for the revised run.

The release check covered Unity Editor text questions, front and rear image capture, local microphone capture, and send and cancel with synthetic speech. Play to Device streamed the revised Room2 and its working Geometry panel to the visionOS simulator. Physical-headset interaction was outside this check.

## 4. Test set

- **Room1:** 17 questions (R1-Q01 to R1-Q17) covering relative position, proximity, behind-me (rear camera), doorway, counting, existence and unanswerable (objects that do not exist).
- **Room2:** 10 questions (R2-Q01 to R2-Q10), same categories, in a furnished room (sofa, armchair, coffee table, chair, plant, closet, nightstand).
- Every question has an `expected` answer written from the known scene layout (coordinates), not by eye.
- Room2 uses the free asset pack "Cute Furniture FREE - Low Poly 3D Models Pack" (ithappy, Unity Asset Store, URP compatible). It is cartoon style, so object detection may behave differently on it than on real photos. The pack folder (`Assets/ithappy`) is **not** committed until the group agrees; import it yourself via Package Manager > My Assets and choose Skip for the post-processing dependency, so `Packages/manifest.json` is not changed.

## 5. Prompt versions

- **v1:** the system prompt in `SpatialLlmClient.cs` (assistive spatial reasoning, JSON output, uncertain=true when objects are not visible or cannot be judged).
- **v2:** v1 plus this paragraph, added in the Inspector because serialised Inspector values override the script default:
  > Left and right must always be from the user's point of view while facing the direction of the front view image. In the front view image, objects on the left half are on the user's left. The rear view image is taken from the same position looking in the opposite direction, so it is mirrored: an object on the left side of the rear view image is on the user's RIGHT, and an object on the right side of the rear view image is on the user's LEFT.
- Why v2: in a pilot run (9 Nov) a "what is behind me?" answer reversed left and right. v2 is confirmed active in the 16 Nov run (prompt size 1350 tokens vs 1246 for v1).
- Old v1 results are kept in a separate file (`llm_results_2026-11-16_promptv1.csv`) and are not mixed with v2 results.

## 6. Preliminary observations (not final results)

- Image capture initially produced flat cyan images; fixed in `SceneCapture` (render request, sRGB render texture). Images now match the Game view.
- Gemini free tier allows **20 requests per day per model**, so the full set cannot be run in one day.
- Error 503 ("high demand") is temporary and is retried; 429 means the daily quota is used up.
- Response times varied a lot: about 2-5 s in the 9 Nov pilot, but 70-110 s in the 16 Nov v1 run.
- Answers to the same question varied between runs in v1 (one rear-view question gave opposite left/right answers on two runs). This is why repeats matter.
- The model correctly said it could not see a sofa when asked about one (the unanswerable category).

## 7. Status

| Item | Status |
|---|---|
| Room1, cameras, capture | Done |
| Gemini client, runner, question set | Done |
| Room2 (furniture) and its 10 questions | Built, not yet run against the API |
| Left/right prompt fix (v2) | In place, confirmed active |
| Full Room1 run on v2 (17 questions) | In progress (daily quota) |
| Room2 run (10 questions) | Not started |
| Repeats (3 per question) | Not started |
| Scoring (Correct?, error type, accuracy per category, median latency, uncertainty handling) | Not started |
| Run on Apple Vision Pro | **Not tested** (see section 8) |

## 8. Not done / needs a decision

1. **Vision Pro build.** Everything so far has only run in the Unity editor. For a headset build someone with a Mac and Xcode needs to: change API key handling (a key inside a build can be extracted, so use a throwaway key or a small proxy), write results to `Application.persistentDataPath`, keep Run On Start off, make the cameras follow the headset, and add speech in/out if a live demo is wanted.
2. **Approach 2 (object detection + geometry)** must run the same scenes and the same questions for a fair comparison. Please run YOLO on `Results/images/Room2_front.jpg` to check it detects the furniture.
3. **Quota plan for repeats:** use teammates' keys with the same model, spread runs over several days, or accept one run per question and say so in the report.
4. **Which furniture pack to use** (see section 4), and whether large packs go in Git LFS.

## 9. AI-use disclosure

The three scripts began as AI-generated starting points (Claude, Anthropic). Each file keeps an "AI-GENERATED STARTING POINT" header, and was reviewed and modified by Luke Byca. The system prompt, question sets and room layouts were designed and checked by Luke with AI assistance. Reflection on this use goes in the individual report.
