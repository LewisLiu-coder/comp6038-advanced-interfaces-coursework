# LLM approach (Approach 1): status and how to run it

Initial draft: Luke Byca, 16 November 2026. Revised Room2 evaluation: 25 November 2026.
Project: COMP6038 Advanced Interfaces, option 2 "Talk to the Room".

This guide describes the image-based question workflow, the original evaluation and the revised Room2 comparison.

## 1. What it does

1. Two virtual cameras (front and rear) are mounted on a `User` object inside a Unity scene.
2. `SceneCapture` renders each camera to an image (JPEG).
3. `SpatialLlmClient` sends the question and images to the configured provider, DeepSeek or Gemini, and requests a JSON answer with `answer`, `objects` and `uncertain`.
4. `ExperimentRunner` reads `questions.json` and writes the replies and request timings to the provider's CSV log.

Left and right are always from the user's point of view, facing the direction of the front camera. Questions marked `needs_rear` also send the rear image.

## 2. Files

| File | Purpose |
|---|---|
| `Assets/Scripts/SpatialLlmClient.cs` | Gemini and DeepSeek requests, retries, parsing |
| `Assets/Scripts/SceneCapture.cs` | Renders front and rear JPEGs and hides display-only decor during question captures |
| `Assets/Scripts/ExperimentRunner.cs` | Runs the questions, writes the CSV |
| `Assets/StreamingAssets/questions.json` | The question set (see section 4) |
| `Assets/Scenes/Room1.unity` | Primitive-object room (cube, sphere, cylinder) |
| `Assets/Scenes/Room2.unity` | [Revised furnished room](docs/room2/Room2-overview.jpg) |
| [`Results/`](TalkToTheRoom/Results/README.md) | Dated evaluation files and original-layout records |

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

#### Original-layout verification on 23 November 2026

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

The [scene overview](docs/room2/Room2-overview.jpg) shows the revised layout. The [full test document](TalkToTheRoom/Results/room2-revised-2026-11-25/Room2_Layout_Test_Results.docx) records the reference answers, actual replies and grades. The [case data](TalkToTheRoom/Results/room2-revised-2026-11-25/results.json) includes DeepSeek request timings. The [front](TalkToTheRoom/Results/room2-revised-2026-11-25/Room2_front.jpg) and [rear](TalkToTheRoom/Results/room2-revised-2026-11-25/Room2_rear.jpg) images are the exact inputs used for the revised run.

The release check covered Unity Editor text questions, front and rear image capture, local microphone capture, and send and cancel with synthetic speech. Play to Device streamed the revised Room2 and its working Geometry panel to the visionOS simulator. Physical-headset interaction was outside this check.

## 4. Test set

- **Room1:** 17 questions (R1-Q01 to R1-Q17) covering relative position, proximity, behind-me (rear camera), doorway, counting, existence and unanswerable (objects that do not exist).
- **Revised Room2:** 16 questions (R2-Q01 to R2-Q16). Six cases were added to the original 10, including checks on the rug and the clear doorway. The [current question bank](TalkToTheRoom/Assets/StreamingAssets/questions.json) contains both rooms.
- Each case has an `expected` answer based on the scene. The comparison uses horizontal centre-to-centre distance for proximity questions.
- The scene uses ithappy's *Cute Furniture FREE - Low Poly 3D Models Pack*, included under `Assets/ithappy`. The green rug is part of the evaluation. The pictures, lamp, clock and books are visible in the scene preview and omitted from the question inputs.

## 5. Prompt versions

- **v1:** the system prompt in `SpatialLlmClient.cs` (assistive spatial reasoning, JSON output, uncertain=true when objects are not visible or cannot be judged).
- **v2:** v1 plus this paragraph, added in the Inspector because serialised Inspector values override the script default:
  > Left and right must always be from the user's point of view while facing the direction of the front view image. In the front view image, objects on the left half are on the user's left. The rear view image is taken from the same position looking in the opposite direction, so it is mirrored: an object on the left side of the rear view image is on the user's RIGHT, and an object on the right side of the rear view image is on the user's LEFT.
- Why v2: in a pilot run (9 Nov) a "what is behind me?" answer reversed left and right. v2 is confirmed active in the 16 Nov run (prompt size 1350 tokens vs 1246 for v1).
- The [original v1 log](TalkToTheRoom/Results/llm_results_promptsv1.csv) records questions run with the first prompt.

## 6. Observations from the original Gemini runs

- Image capture initially produced flat cyan images; fixed in `SceneCapture` (render request, sRGB render texture). Images now match the Game view.
- The daily request limit interrupted the original Gemini tests.
- Error 503 ("high demand") is temporary and is retried; 429 means the daily quota is used up.
- Response times varied a lot: about 2-5 s in the 9 Nov pilot, but 70-110 s in the 16 Nov v1 run.
- Answers to the same question varied between runs in v1 (one rear-view question gave opposite left/right answers on two runs). This is why repeats matter.
- The model correctly said it could not see a sofa when asked about one (the unanswerable category).

## 7. Current status

| Item | Status |
|---|---|
| Original-layout DeepSeek evaluation | 27 answers scored across Room1 and the original Room2 |
| Revised Room2 comparison | 16 answers scored per method in the macOS Unity Editor |
| Play to Device | Revised Room2 and a Geometry answer verified in the visionOS simulator |
| Physical Vision Pro | Revised layout still needs a headset check |

## 8. Follow-up tests

Repeat the revised Room2 questions to measure answer variation. Q06 is a useful check for rear-view left and right. For Q12, specify centre-to-centre distance in the question when testing that rule.

## 9. AI-use disclosure

The three scripts began as AI-generated starting points (Claude, Anthropic). Each file keeps an "AI-GENERATED STARTING POINT" header, and was reviewed and modified by Luke Byca. The system prompt, question sets and room layouts were designed and checked by Luke with AI assistance. Reflection on this use goes in the individual report.
