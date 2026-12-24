# Help assistant (AI chatbot): technical design

> Version 2.2 (search, model, frozen questions, measurement): [CHATBOT_IMPROVEMENT_REPORT.md](CHATBOT_IMPROVEMENT_REPORT.md).

> Replaces the OpenAI design of June 2026. The assistant runs on the hospital's own server. No question leaves it.

## What it does

It answers "how do I ..." and "where is ..." questions about MedyxHMS, explains the page the person is on, and says why a page is closed or a form does not save. It does **not** read or change patient records and gives no medical advice.

## Parts

| Part | File | Task |
|---|---|---|
| Entry | `Controllers/ChatbotController.cs` | Questions, feedback, consent, escalation, own history |
| Conversation | `Services/Implementations/ChatbotService.cs` | Switches, hourly limit, safety, answer, storing and audit |
| Safety | `Services/Implementations/ChatbotModerationService.cs` | Emergencies, medical advice, prompt injection, unsafe output |
| Redaction | `Services/Implementations/ChatbotPiiRedactionService.cs` | Removes personal data before a question is stored or sent to the model |
| Knowledge | `Services/Assistant/HelpIndex.cs` | Finds the matching help text and page. Word matching with synonyms, no vector database |
| Decision | `Services/Assistant/AssistantBrain.cs` | Checks access first, then answers from help texts and page facts |
| Model | `Services/Assistant/AssistantModel.cs` | Optional: a local model through Ollama finds the topic when the words alone do not, combines several topics, and translates |
| Administration | `Controllers/ChatbotAdminController.cs` | Settings, analytics, escalations |

## Knowledge

- `Help/topics/*.md`: task instructions written by people. Each topic has a page address and search words.
- `Help/pages.json`: title, fields, buttons and columns of every page. It is recorded from the running application with `node tests/browser/build-help-index.js`. Run it after changing pages.

A question is answered only from these sources. When nothing fits, the assistant says so and offers the help desk.

## Order of work for one question

1. Is the assistant switched on for this role, is consent given, is the hourly limit free?
2. Emergency, medical advice or manipulation? Fixed answer, no model.
3. Which page or topic fits? May this person open it? The same rules as for the page itself apply (`INavAccessService`, module switches, licence). If not, the answer names the roles that may, and nothing else.
4. Do the words of the question clearly point to one topic? Then it is shown at once, without a model.
5. If not, the model gets the titles of the topics **this person may read** and names one. Only an exact title counts; anything else is ignored. The model writes no answer here: the checked help text is shown word for word.
6. Answer from the help text. The model may only reword it. If names of buttons, pages or numbers change, or the answer is unsafe, the original text is used.
7. Store question and answer without personal data; show the source.

Translated questions and answers go through the same safety rules.

## Configuration

`appsettings.json`, section `Assistant`:

| Key | Default | Meaning |
|---|---|---|
| `Enabled` | `true` | Use the local model. With `false` the help text is shown as written |
| `BaseUrl` | `http://127.0.0.1:11434` | Address of Ollama. Keep it on this server or inside the hospital network |
| `Model` | `qwen2.5:7b` | Any installed chat model |
| `TimeoutSeconds` | `60` | After that the help text is shown as written (finding a topic: 20 seconds) |
| `ParallelRequests` | `2` | Questions the model answers at the same time |
| `QueueSeconds` | `10` | How long a question waits for a place. Then the help text is shown |
| `ContextTokens` | `6144` | Must hold the list of topics (about 3,700) |

The `OpenAI` section is kept for compatibility and is switched off. Behaviour (roles, limits, languages, consent, retention) is set on **Chatbot > Settings**.

Without a model the assistant still works in English. Other languages need the model.

## Training

The model is not trained on hospital data. To teach the assistant something, add or correct a help topic. That works at once, can be checked by a person, and can be undone.

## Tests

`tests/MedyxHMS.Chatbot.Security.Tests`, `tests/browser/assistant.js` (with questions from `tests/assistant/questions.json`), and `assistant-offline.js` (model off; with `ONLINE=1` also Spanish and French). More: [knowledge base](CHATBOT_KNOWLEDGE_BASE.md), [test cases](CHATBOT_TEST_CASES.md), [evaluation](CHATBOT_EVALUATION_REPORT.md).
