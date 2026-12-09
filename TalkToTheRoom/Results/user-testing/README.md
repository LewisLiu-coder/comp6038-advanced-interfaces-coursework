# Room2 voice usability test

This test examined how users started, sent and cancelled spoken questions and understood the replies on Apple Vision Pro. The [16-question benchmark](../README.md#revised-room2-on-25-november-2026) reports spatial answer accuracy.

## Session details

| Field | Record |
| --- | --- |
| Date | 7 December 2026 |
| Scene | [Room2](../../Assets/Scenes/Room2.unity) |
| Device | Apple Vision Pro |
| Session length | About five minutes per participant |
| Voice interaction | Spoken question, readback, Send or Cancel, spoken answer |
| Run mode | Unity Editor **Play to Device** streamed Room2 to **Play to Device Host** on Apple Vision Pro using RealityKit with PolySpatial. |
| Answer backends | Both **DeepSeek** (cloud spatial answers) and **Geometry** (local mesh-based spatial answers) were exercised. |
| Tracked source baseline | [`a5322cc`](https://github.com/LewisLiu-coder/comp6038-advanced-interfaces-coursework/commit/a5322cc4fbe057b6acf397a89cad5e9828361827) |
| Project versions | Unity 6000.6.2f1, PolySpatial and Apple visionOS XR Plugin 3.3.1 |
| Questionnaire responses | 5 |

The [live preview setup](../../../README.md#live-preview-from-unity) describes the headset workflow. The source baseline identifies the tracked Unity project in the development checkout. The December evaluation commits refer to the same tracked Unity project files, and the live preview used local Play to Device settings.

## Seated tasks

| Task | What it tested |
| --- | --- |
| Ask where the blue sofa is, listen to the recognised question, then send it. | Starting a spoken question, checking the readback and confirming the request. |
| Ask whether the doorway is clear while remaining seated. | Receiving and understanding the spoken answer. |
| Start another spoken question and cancel it at confirmation. | Cancelling the request and recognising the cancellation state. |
| Ask what colour the television is. | Recognising uncertainty when the television is absent. |

## Questionnaire results

The six rating items used a 1–5 scale with an N/A option. The final column counts ratings of 4 or 5 out of valid ratings. N/A and skipped answers are excluded from that denominator.

| Questionnaire statement | 1 | 2 | 3 | 4 | 5 | N/A | Skipped | Rated 4 or 5 / valid |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| It was easy to start a spoken question. | 0 | 0 | 0 | 2 | 3 | 0 | 0 | 5/5 |
| I could tell whether the system heard my question correctly. | 0 | 0 | 0 | 1 | 4 | 0 | 0 | 5/5 |
| I could tell when my question had been sent. | 0 | 1 | 1 | 3 | 0 | 0 | 0 | 3/5 |
| I could tell when my question had been cancelled. | 1 | 0 | 2 | 1 | 1 | 0 | 0 | 2/5 |
| The spoken answers were easy to understand | 0 | 0 | 0 | 1 | 4 | 0 | 0 | 5/5 |
| I could tell when the system was unsure. | 0 | 0 | 0 | 2 | 2 | 1 | 0 | 4/4 |

**Cancellation was the least clear step.** Two of five respondents rated it 4 or 5, compared with three of five for sending. All five rated starting a spoken question, checking recognition and understanding the spoken answer 4 or 5. Four respondents gave a valid rating for recognising uncertainty, and all four rated it 4 or 5.

## Feedback and follow-up

Four respondents answered the question about difficult steps. Three answered the question about what they would change.

| Theme | Feedback | Follow-up |
| --- | --- | --- |
| Voice confirmation | Difficulty issuing the spoken Send or Cancel commands after asking a question. | Test clearer listening cues and spoken feedback for sending and cancellation. |
| Starting voice input and gesture response | Difficulty selecting the voice-start button, slow gesture response and requests for more ways to start voice input. | Try an alternative way to start voice input and check gesture responsiveness. |
| On-screen output | A request to reduce visual clutter from the output box. | Test a smaller output panel while keeping the answer easy to find. |

## Limits of the evaluation

The five responses describe perceived usability in a short, seated test in one room. Task-level completion and retry counts are unavailable. A follow-up can log the active source revision and record task outcomes for each answer mode alongside the questionnaire.

This page presents aggregate ratings and feedback themes. Keep raw responses and participant-level records in restricted project storage.
