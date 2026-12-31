# Architecture of the help assistant and of the drafts of notes

> Short view. Full design: [CHATBOT_ARCHITECTURE.md](../ai/CHATBOT_ARCHITECTURE.md). Measured quality: [CHATBOT_EVALUATION_REPORT.md](../ai/CHATBOT_EVALUATION_REPORT.md).

The language model is used in two separate places. The **assistant** explains the program. It has no access to patient records and makes no medical decision. The **drafts of notes** are described [below](#drafts-of-notes).

```mermaid
flowchart TD
  Q[Question] --> S{Emergency, medical advice or manipulation?}
  S -->|yes| R[Fixed answer]
  S -->|no| W[Word search in the topics this person may read]
  W -->|clear| T[Checked help text]
  W -->|not clear| M[Local model names one title] --> K{Is it a title from the list?}
  K -->|yes| T
  K -->|no| N[Says so, offers the help desk]
```

| Point | Decision |
|---|---|
| Model | `qwen2.5:7b` through Ollama on the hospital's own server. Optional |
| Sent to outside services | Nothing |
| What the model may do | Name a topic, reword or translate a checked text. The text is thrown away when names or numbers changed |
| Knowledge | `Help/topics` (written by people) and `Help/pages.json` (recorded from the running program) |
| Personal data | Removed before a question is stored or sent to the model |
| Model missing, slow or busy | The help texts are shown as written |

**Other automatic decisions in the program:** clinical alerts come from rules and references that people entered, tested and approved ([CLINICAL_RULE_VALIDATION.md](../clinical/CLINICAL_RULE_VALIDATION.md)). No language model takes part.

## Drafts of notes

Switched off until the hospital approves it ([checklist](../clinical/CLINICAL_APPROVAL_CHECKLIST.md), item 24). For doctors only.

```mermaid
flowchart TD
  A[Doctor asks for a draft] --> B[Entries of the record, numbered, without names]
  B --> C[Model on the hospital's own computer writes lines and names the entries]
  C --> D{Rules compare every sentence with its entries}
  D -->|does not agree| E[Left out, with the reason]
  D -->|word not in the entry| F[Shown with a remark]
  D -->|agrees| G[Shown beside the entry]
  F --> H[Doctor marks lines]
  G --> H
  H --> I[Text box: doctor changes and saves]
```

| Point | Decision |
|---|---|
| Where the model runs | Only on this computer or in the hospital's own network. Any other address is refused |
| Sent to the model | Age, sex, allergies, problems, orders, results, observations, notes. No name, number, address, telephone or name of staff that the program knows |
| What the model may do | Write lines. It changes no record, places no order and sees no other patient |
| Text in the record that looks like an instruction | Has no effect beyond a line, and that line is compared like any other |
| What the rules find | Foreign numbers, months and medicines, the opposite of an entry, acts and changes an entry does not state, plans told as done |
| What the rules cannot find | A line that is true but unimportant, a wrong emphasis, two true facts joined in a misleading way, and errors already in the record. The doctor reads for these |
| What was left out | Entries that no line names are listed; allergies, operations and results outside the range come first |
| Kept | Who asked, how many lines were offered, left out and taken, whether the text was changed. The working text is removed after 30 days |

**Model and licence.** `qwen2.5:7b` is under Apache 2.0, which allows commercial use. The smaller `qwen2.5:3b` is under the Qwen Research License, which does not, so it must not be used here. Check the licence before another model is set. A graphics card with 6 GB is enough; without one a draft takes minutes.
