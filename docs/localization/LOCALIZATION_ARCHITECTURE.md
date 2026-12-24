# Languages of the interface

Staff pages, patient portal and website can be read in **Spanish, French and Arabic** besides English. Only English is on until the hospital offers more. State of the translations: [TRANSLATION_STATUS.md](TRANSLATION_STATUS.md).

## How it works

1. The pages stay written in English. The English text is the key.
2. `Resources/Languages/strings.txt` holds one line per text: `English|es|fr|ar`, in a general and a clinical part.
3. After a page is made, a filter replaces whole texts, labels, tooltips and placeholders (`Services/Localization/InterfaceTexts.cs`). Parts of sentences are never replaced.
4. A text without a translation stays English.

This way was chosen because about 300 pages exist. Changing each of them would have been risky, and a forgotten text could have broken a page.

| Rule | Reason |
|---|---|
| Names, notes, results and other data are marked and never translated | A wrong word in a record is dangerous |
| Forms send the same English values in every language | Nothing changes in the database |
| Dates, numbers and money keep the format of the hospital | 03/04 must not change its meaning |
| Arabic pages run from right to left | Own Bootstrap file and `right-to-left.css` |
| PDF and Excel: titles and headings translated in Spanish and French; English for Arabic | The fonts of the PDF files have no Arabic letters |

## Which language a person sees

Own choice (kept with the account), then the choice of this browser, then the default of the hospital.

## Clinical words

Words that matter for treatment ("Allergies", "Dose", "Critical") are in their own part. **They stay English until a doctor has read and approved them** for that language under **Patient Charts > Languages**. An administrator cannot approve them. When a clinical word is changed later, the approval no longer counts and the words are English again.

## Adding words or a language

- Word: add a line to `strings.txt`, all languages, same placeholders. `LanguageTests` checks this.
- Language: add a column, add it in `InterfaceTexts.cs`, and for a script from right to left the direction.
- `node tests/browser/translation-coverage.js` lists texts that are still English.

Tables: `UserLanguages`, `TranslationApprovals`.
