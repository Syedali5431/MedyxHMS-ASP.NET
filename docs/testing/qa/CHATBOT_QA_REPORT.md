The assistant explains how to use the program. It does not know patients and gives no medical advice. Three layers were tested:

1. **Rules without a browser** (131 tests): questions of every module, every named page exists, roles, misspellings and everyday wording, follow-up questions, German and other languages, attempts to change its instructions. A wrong answer counts as a failure, "I do not know" does not.
2. **In the browser with the language model** (`assistant.js`).
3. **Without the language model** (`assistant-offline.js`): it then answers from the help texts and says so.
