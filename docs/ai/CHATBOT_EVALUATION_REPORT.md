# Help assistant: evaluation

> Version 2.2 (search, model, frozen questions, measurement): [CHATBOT_IMPROVEMENT_REPORT.md](CHATBOT_IMPROVEMENT_REPORT.md).

24 December 2026, test copy, one computer with an NVIDIA RTX 2060 (6 GB).

## Question

Would another way of searching, or another model, answer more questions correctly?

280 everyday questions ("patient goes home today") were written before anything was changed, and 10 that have nothing to do with the software. They were written by the same author as the help text, so real users will phrase things differently. Treat the numbers as a comparison, not as a promise.

| Way | Right topic first | In the list | Says it does not know | Wrong topic | Answered although outside the subject |
|---|---|---|---|---|---|
| Words only (before) | 128 (46%) | 67 | 59 | 26 | 0 of 10 |
| Words, then qwen2.5:7b names the topic | 181 (65%) | 47 | 30 | 22 | 0 of 10 |
| Words only, after adding everyday words to 31 topics * | 153 (55%) | 72 | 50 | 5 | 0 of 10 |

\* The words were added after looking at the mistakes, so this line is no longer an independent measurement. The combination of both was not measured again.

Every fourth question (70): words only 39 right, qwen2.5:7b 52, qwen2.5:3b 39.

## Decisions

- **Model stays `qwen2.5:7b`.** It fits the computer, and its Apache 2.0 licence allows commercial use. The smaller `qwen2.5:3b` brought nothing in this task, and its licence should be checked before commercial use. The model is chosen in the settings.
- **The model now names the topic** when the words are not clear. It took 0.9 s in the middle and 4.0 s at most.
- **No vector database and no embedding model.** The installed model cannot make embeddings and another one would have to be downloaded and maintained. For about 173 short topics the list fits into one question to the model.
- A number instead of the title was tried first: only 16 of 56 were right. With title and keywords it was 33 of 56.

## Results of the test suites

| Suite | Result |
|---|---|
| Unit tests (`MedyxHMS.Chatbot.Security.Tests`) | 128 passed, 0 failed |
| `assistant.js` with real roles | 123 passed, 0 failed |
| Without a model | 4 passed, 0 failed |
| Other languages | 8 passed, 0 failed |

## Limits

- About one in three loosely worded questions is still not answered at once. Most of these get a list to choose from or "I do not know".
- Without a model only English works.
- Answers in other languages are machine translations. Only Spanish and French were tested.
- When all places at the model are taken, people get the word search.
