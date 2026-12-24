# Architecture of the help assistant

> Short view. Full design: [CHATBOT_ARCHITECTURE.md](../ai/CHATBOT_ARCHITECTURE.md). Measured quality: [CHATBOT_EVALUATION_REPORT.md](../ai/CHATBOT_EVALUATION_REPORT.md).

The assistant explains the **program**. It has no access to patient records and makes no medical decision.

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
