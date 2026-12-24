# Help assistant: questions for the evaluation

| File | Questions | Written by | Use |
|---|---:|---|---|
| `tests/assistant/heldout.txt` | 178 | Developer, before the change; frozen in commit `578ca42` | Final measurement only. **Do not change answers or help texts after looking at its mistakes** |
| `tests/assistant/generated.txt` | 346 | Local model, from the titles (`generate-questions.js`) | Second opinion |
| `tests/assistant/paraphrases.txt` | 280 + 10 outside the subject | Developer, version 2.1 | Used for improving; comparison with before |
| `tests/assistant/questions.json` | 102 | Developer | Rights, safety, navigation; also in the browser |

No question contains patient data.

## The frozen set

Format: `expected topic|kind|question`, in parts per role.

| Kind | Questions | Example |
|---|---:|---|
| Simple | 66 | "where do I put in somebody who comes to us for the first time" |
| Informal | 36 | "got a walk in at reception, never been here, whats next" |
| By role | 18 | |
| Problems | 15 | |
| Misspelled | 12 | "how to regster a pateint" |
| Outside the subject | 12 | must be refused |
| Navigation | 8 | |
| Follow-up | 7 | |
| Complex | 4 | |

## Repeat the measurement

```
dotnet test tests/MedyxHMS.Chatbot.Security.Tests --filter ParaphraseTests
```

With the local model: set `MEDYX_LIVE_MODEL=qwen2.5:7b` first (`MEDYX_STEP=2` takes every second question). A set that was used for improving is no longer independent. Write a new one for the next version, best from real questions of staff.
