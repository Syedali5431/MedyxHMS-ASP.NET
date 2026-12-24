# State of the translations

24 December 2026. **All translations were made by a computer. Nobody who speaks the language has checked them, and no clinical word is approved.** Therefore only English is on after the installation.

| | Spanish | French | Arabic |
|---|---|---|---|
| Texts | 552 | 552 | 552 |
| Checked by a speaker | No | No | No |
| Clinical words approved by a doctor | No | No | No |
| Offered to people | No | No | No |

## How much of the pages is translated

Measured with `translation-coverage.js` on fixed texts:

| Area | Translated |
|---|---|
| Patient portal | 581 of 696 (83%); most of the rest are names and other data |
| Main staff pages | 2,974 of 4,113 (72%) |

Other staff pages, longer explanations, help texts, legal texts, mails, SMS and the mobile app are English. The assistant answers in other languages with the local model; see [AI](../ai/CHATBOT_EVALUATION_REPORT.md).

## Before a language is switched on

- [ ] A person who speaks the language and knows hospital work reads the list (**Languages > Words**)
- [ ] A doctor who speaks it approves the clinical part
- [ ] Two or three main tasks are tried in that language, Arabic also on a phone
- [ ] Legal texts (privacy, consent) are supplied by the hospital in that language

| Language | Reader | Doctor | Date | Result |
|---|---|---|---|---|
| Spanish | | | | open |
| French | | | | open |
| Arabic | | | | open |

## Tests

`LanguageTests` 20 passed; `languages.js` 16 passed. They show that the program works, not that the words are right.
