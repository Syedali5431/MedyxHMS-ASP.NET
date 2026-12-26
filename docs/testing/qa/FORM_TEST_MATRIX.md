Every form was sent as a person would with plausible values. Two more kinds of tests belong to it:

- **Wrong values** (`inputs.js`): every form that adds something, sent empty, with 6,000 characters, with letters and impossible dates in number and date fields, and with negative or very late values. No form may answer with an error of the server.
- **Odd values in every address** (`odd-values.js`): eleven kinds of wrong or extreme values in every field of 770 addresses, sent by hand and not through the page. No answer may be a server error. The first run found about 60 such addresses (V70, V74 to V76).
- **The same form twice, at the same moment, or after somebody else changed the record** (`concurrency.js`, `actions.js`).
