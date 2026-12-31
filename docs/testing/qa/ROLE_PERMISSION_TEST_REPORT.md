`roles.js` asks for every address of the program as eleven roles and as a visitor and compares the answer with the roles written in the code. Staff has no test account of its own among these; `trial.js` creates a person with that role and works as them.

| Session | Where it is tested |
|---|---|
| Login, wrong password, lock after repeated attempts, logout | `security.js`, `attack.js` |
| End after a time without activity, open page included | `sessions.js` |
| Several devices at the same time | `sign-in-together.js` |
| Own password, password set by an administrator, forced change | `actions.js`, `sessions.js` |
| Account switched off, rejected, switched on again | `actions.js` |
| Change of role while the person is signed in | `sessions.js` |
| Second step, recovery codes, switching it off | `security.js`, `sessions.js`, `actions.js` |
| Records of another hospital | `foreign-records.js`, `security.js`, `fhir.js`, `mobile-api.js` |
