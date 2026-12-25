Every form was sent as a person would with plausible values. Two more kinds of tests belong to it:

- **Wrong values** (`inputs.js`): every form that adds something, sent empty, with 6,000 characters, with letters and impossible dates in number and date fields, and with negative or very late values. No form may answer with an error of the server.
- **The same form twice, at the same moment, or after somebody else changed the record** (`concurrency.js`, `actions.js`).
