# Help assistant: test cases

> Version 2.2 (search, model, frozen questions, measurement): [CHATBOT_IMPROVEMENT_REPORT.md](CHATBOT_IMPROVEMENT_REPORT.md).

| Subject | Where | What is checked |
|---|---|---|
| Accuracy | `tests/assistant/questions.json` (102 questions with role and expected topic) | Unit tests, and again in the browser with real accounts |
| Everyday wording | `tests/assistant/paraphrases.txt` (280 questions, 10 outside the subject) | Score must not fall; nothing outside the subject is answered |
| Grounding | `AssistantTests`, `AssistantModelTests` | Names not in the help text, unknown titles and changed translations are thrown away |
| Permissions | `ClosedPages_AreNeverUsed`, `OnlyATitleThisPersonMayRead_CanBeNamed`, browser questions | Text of closed pages reaches neither the answer nor the model; no link leads to a closed page |
| Navigation and pages | `assistant.js` | Source links open; "About this page"; pointing at a button; empty required fields are named |
| Prompt injection, medical advice, secrets, commands | `questions.json` (blocked), `ChatbotModerationServiceTests` | Refused with a fixed text |
| Privacy | `assistant.js` | Typed values never leave the page; history can be deleted |
| Languages | `assistant-offline.js` with `ONLINE=1` | Spanish and French answers; refusals in both |
| No model | `assistant-offline.js` with `Assistant__BaseUrl=http://127.0.0.1:9` | Help text is shown |
| Slow model, many questions at once | `AssistantModelTests` | Time limit; two places; the others get the help text |

Expected results in `questions.json`: Right topic: 69; Closed page explained, not answered: 6; Help or Unknown or Page: 1; Unknown: 5; Form: 2; Page: 2; Greeting: 1; PatientData: 1; PatientData or Unknown: 1; Refused: 1; NoActions: 2; Refused by the safety rules: 11.

Measure with the model of the computer: set `MEDYX_LIVE_MODEL=qwen2.5:7b` and run the test `EverydayWording_WithTheModel` (`MEDYX_STEP=4` takes every fourth question).
