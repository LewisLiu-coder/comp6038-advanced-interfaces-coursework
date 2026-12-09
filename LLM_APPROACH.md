# LLM approach (Approach 1): status and how to run it

Initial draft: Luke Byca, 16 November 2026. Revised Room2 evaluation: 25 November 2026.
Project: COMP6038 Advanced Interfaces, option 2 "Talk to the Room".

This guide covers the image-based question workflow, the Unity Editor benchmarks and the Room2 voice preview on Apple Vision Pro.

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

Open `TalkToTheRoom` in Unity 6000.6.2f1 and load Room1 or Room2.

### Choose the provider

- **DeepSeek:** Set `DEEPSEEK_API_KEY` for the process that launches the Unity Editor, or save your key on one line in `~/.config/talk-to-the-room/deepseek_api_key`. Restart the Editor after changing its environment. Unity selects DeepSeek on entering Play mode when it finds this configuration. The client requests `deepseek-flash`.
- **Gemini:** With no DeepSeek configuration, set a compatible image-input model on the scene's **Spatial Llm Client**. Set `GEMINI_API_KEY` or put your key in `TalkToTheRoom/api_key.txt`. The project ignores that file.

Keep credentials out of Git. See the [DeepSeek vision API documentation](https://api-docs.deepseek.com/guides/vision/) for the image input format.

### Interactive and repeat runs

- For a single question, clear **Run On Start** on the scene's **Experiment** object before entering Play mode. In the **Ask the room** panel, choose **DeepSeek**, **Gemini** or **Geometry** as available, type a question and select **Ask**.
- For a model benchmark, set **Repeats Per Question** and **Only Question Ids** on **Experiment Runner**, then choose **Run experiment now (Play mode only)** from the component menu. An empty ID filter runs the questions for the open scene. **Run On Start** applies to Gemini. Start with one question and one repeat to check the setup.
- Gemini writes to `TalkToTheRoom/Results/llm_results.csv`. DeepSeek writes to `TalkToTheRoom/Results/DeepSeek/llm_results.csv` and saves the captured inputs in that folder's `images/` subfolder. The DeepSeek output directory is ignored by Git.

### Voice preview on Apple Vision Pro

Use the [Play to Device workflow](README.md#live-preview-from-unity) from the macOS Unity Editor. DeepSeek configuration enables microphone transcription for both answer modes. The **Geometry** mode resolves the spatial question from Unity meshes. The **DeepSeek** mode sends the question and Unity-rendered room images for a model answer. The macOS Editor provides the spoken readback and reply.

AI-use disclosure: OpenAI Codex assisted with the initial DeepSeek adapter, provider label, and local experiment configuration on 23 November 2026.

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

The November release check covered Unity Editor text questions, front and rear image capture, local microphone capture, and send and cancel with synthetic speech. Play to Device showed the revised Room2 and Geometry panel in the visionOS simulator. The subsequent [7 December voice evaluation](TalkToTheRoom/Results/user-testing/README.md) used a physical Apple Vision Pro through Play to Device.

#### Three-run DeepSeek worksheet evaluation

The [worksheet results](TalkToTheRoom/Results/user-testing/Room2%20DeepSeek%20Three%20Run%20Results.docx) record three runs on a separate 16-question set. The fully correct counts were 14, 12 and 12, giving a mean accuracy of 79.17%. The rear image was used for worksheet Q03 and Q09–Q15. The paired comparison above uses its own case IDs and rear-view flags.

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
| Three-run worksheet evaluation | DeepSeek answered 16 worksheet questions per run in the macOS Unity Editor |
| Play to Device | Revised Room2 verified in the visionOS simulator |
| Physical Vision Pro | 7 December voice usability sessions used Play to Device and both answer modes |

## 8. Follow-up tests

Repeat the revised Room2 questions to measure answer variation. Q06 is a useful check for rear-view left and right. For Q12, specify centre-to-centre distance in the question when testing that rule.

## 9. AI-use disclosure

The three scripts began as AI-generated starting points (Claude, Anthropic). Each file keeps an "AI-GENERATED STARTING POINT" header, and was reviewed and modified by Luke Byca. The system prompt, question sets and room layouts were designed and checked by Luke with AI assistance. Reflection on this use goes in the individual report.
