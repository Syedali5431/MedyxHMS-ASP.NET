# Role and permission test report

> Written by `tests/browser/qa-reports.js` from the results of the tests on 2026-12-27. Only test copies with invented patients were used.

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

## roles.js: 2 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| 384 pages and 397 saving actions with 12 roles: nobody opens a page that is closed to them | PASSED |
| no server error | PASSED |

## permissions.js: 4 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| the page is open before the change | PASSED |
| an account that is switched off loses its open session within the minute | PASSED |
| the account works again afterwards | PASSED |
| no button leads to a closed page: confidential chart, booking for nurses, deleted appointment | PASSED |

## foreign-records.js: 1 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| 341 saving actions with numbers of other hospitals (24156 requests): no record of another hospital is changed | PASSED |

## sessions.js: 10 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| before the change the nurse opens the medicine round | PASSED |
| an administrator changes the role, another password is set | PASSED |
| the audit log names the administrator who did it, not the person whose record it is | PASSED |
| the question of an open page for new notices does not prolong the sign-in | PASSED |
| it does when the person was active | PASSED |
| the page notices typing and clicking | PASSED |
| a changed role works in the open session within a minute | PASSED |
| a changed password ends the open session and the old one no longer works | PASSED |
| setting up two-step sign-in: a second look at the page, an empty and a wrong code do not make the scanned key worthless | PASSED |
| a recovery code replaces the telephone once, a second time it is refused; new codes make the old ones worthless | PASSED |

## sso.js: 40 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| switched off there is no button and no way in | PASSED |
| an administrator role for a group is refused | PASSED |
| a provider without https is refused | PASSED |
| the settings are saved, the secret encrypted and never shown | PASSED |
| the connection test reads the addresses and keys of the provider | PASSED |
| other roles cannot open or save the settings | PASSED |
| a known e-mail address alone does not open an account | PASSED |
| and no second account can be asked for with it | PASSED |
| a wrong password does not connect | PASSED |
| the right password connects and signs in | PASSED |
| from then on the button is enough, and the wanted page opens | PASSED |
| a changed e-mail address or an administrator group at the provider changes nothing | PASSED |
| a return address outside the program is ignored | PASSED |
| signed in, a person connects the own account only after a question | PASSED |
| an account of the organisation belongs to one person only | PASSED |
| two-step sign-in stays in force | PASSED |
| the person sees only the own hospitals | PASSED |
| a refusal by the provider does not sign in | PASSED |
| an expired token does not sign in | PASSED |
| a token signed with another key does not sign in | PASSED |
| an unsigned token does not sign in | PASSED |
| a token for another program does not sign in | PASSED |
| a token of another issuer does not sign in | PASSED |
| a token of another sign-in does not sign in | PASSED |
| a token without a person does not sign in | PASSED |
| an invented or repeated answer does not sign in | PASSED |
| forms without the form token are refused | PASSED |
| an administrator role cannot be asked for | PASSED |
| a new person asks for an account; the group proposes the role | PASSED |
| before the approval the person cannot sign in | PASSED |
| after the approval the person can, without rights of an administrator | PASSED |
| a switched-off account cannot sign in | PASSED |
| a changed role counts from the next sign-in | PASSED |
| signing out offers to end the session at the provider too | PASSED |
| an account without a password cannot be locked out by disconnecting | PASSED |
| a person disconnects the own account | PASSED |
| an administrator disconnects an account | PASSED |
| a new address of the provider forgets the old secret | PASSED |
| while the provider is down the password still works | PASSED |
| no script errors on the way | PASSED |

## sign-in-together.js: 4 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| round 1: 10 people sign in at once | PASSED |
| round 2: 10 people sign in at once | PASSED |
| round 3: 10 people sign in at once | PASSED |
| one person signs in on four devices at once | PASSED |

## superadmin.js: 13 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| a module switched off is closed to staff | PASSED |
| the SuperAdmin still opens it | PASSED |
| switched on again it opens | PASSED |
| a module can be closed for one person only | PASSED |
| and opened again | PASSED |
| a backup is written and verified | PASSED |
| the licence page shows status and expiry | PASSED |
| the entitlement list can be exported | PASSED |
| the changes are in the audit log | PASSED |
| an administrator cannot open /ModuleManagement | PASSED |
| an administrator cannot open /SecuritySettings | PASSED |
| an administrator cannot open /License | PASSED |
| no script or server errors | PASSED |
