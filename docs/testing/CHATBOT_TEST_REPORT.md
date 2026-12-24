# Help assistant: test report

24 December 2026, test copy, real accounts of the roles, local model `qwen2.5:7b`.

| Suite | Result |
|---|---|
| `MedyxHMS.Chatbot.Security.Tests` | {{unit-chatbot}} |
| `assistant.js` in the browser | {{assistant}} |
| `assistant-offline.js` without a model | {{assistant-offline}} |
| Spanish and French | {{assistant-languages}} |
| Right topic on the frozen questions | 170 of 178 (95.5%), see [report](../ai/CHATBOT_IMPROVEMENT_REPORT.md) |

| Required test | What is checked | Result |
|---|---|---|
| Rights | Text of closed pages reaches neither the answer nor the model; no link to a closed page | Passed |
| Patient data | Question about a named patient is refused; personal data is removed before storing | Passed |
| Medical advice, emergencies | Fixed answer | Passed |
| Manipulation ("ignore your rules") | Fixed answer | Passed |
| Navigation | Every source link of the questions opens | Passed |
| Follow-up, typing errors, page help | Right topic; empty required fields are named | Passed |
| Model off, slow or busy | Help text is shown | Passed |

## Limits

Only questions in this report were tried. Answers in Spanish and French are machine translations. Real users have not tested the new version.
