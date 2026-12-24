# Help assistant: improvement in version 2.2

24 December 2026. Model: `qwen2.5:7b` on one computer. Questions: [CHATBOT_EVALUATION_DATASET.md](CHATBOT_EVALUATION_DATASET.md). Tests: [CHATBOT_TEST_REPORT.md](../testing/CHATBOT_TEST_REPORT.md).

## Result

| Target | Reached? |
|---|---|
| At least 95% right topic on questions kept aside | **95.5%** with the local model (170 of 178). **71.9%** without the model |
| No information a person may not see | Yes, in all tests |
| All links lead to a page | Yes |

**The target holds for this set of questions, not for every real user.** On a harder set, written by a model, 83% were right. Real questions of staff have not been measured.

| Questions | Way | Right at once | Right one in a list | Says it does not know | Wrong |
|---|---|---:|---:|---:|---:|
| Kept aside, 178 | words only | 128 (71.9%) | 33 | 12 | 5 |
| Kept aside, 178 | with model | **170 (95.5%)** | 4 | 2 | 2 |
| Written by a model, 346 | words only | 246 (71%) | 69 | 16 | 15 |
| Written by a model, every second (173) | with model | 144 (83%) | 25 | 2 | 2 |
| Old set of version 2.1, 280 | words only | 199 (71%); before 153 (55%) | | | |

The 12 questions outside the subject were all refused.

## What was wrong and what changed

| Weakness | Change |
|---|---|
| The model had to choose from all titles at once | It gets twelve candidates; the right one was among them for 97 of 100 test questions |
| People do not use the words of the titles | `Help/examples.txt`: everyday examples for the topics |
| Follow-up questions repeated the answer before | The new question counts twice |
| Repair of typing errors changed short, correct words | Short words are left alone |
| A doubtful match was shown as an answer | A list to choose from |
| A phrase listed by the topic itself ("fell out of bed") could be overruled by the model | Such a phrase decides (added after the measurement; measured again: with the model unchanged, by words 128 instead of 129) |
| Topics were missing | 12 new ones, among them app, single sign-on, backups, languages |

The model still only **chooses** a topic. The answer is the text written by people. Nothing leaves the hospital.

## How far these numbers can be trusted

- The 178 questions were frozen before the change (commit `578ca42`). But the same author wrote them and the new examples, so they are easier than real ones.
- The 346 questions come from the same model that chooses the topic. Some fit two topics.
- Four topics about languages were added after the measurement.
- The number holds only with the model running. Plan for a graphics card or accept the lower number.

## Next step

After some weeks of use, read the unanswered questions under **Chatbot > Analytics**, add topics or examples, and measure with these real questions.
