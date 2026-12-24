# Single sign-on: test report

24 December 2026, test copy with invented people. The provider was a **simulated one** on the same computer. **No real provider (Entra ID, AD FS, Keycloak, Okta) was available.**

| Suite | Result |
|---|---|
| `SsoTests` (rules) | 20 passed, 0 failed |
| `tests/browser/sso.js` (whole sign-in in the browser) | 40 passed, 0 failed |

## What was tried

| Area | Cases |
|---|---|
| Set-up | Off by default; address without https refused; administrator role for a group refused; secret encrypted and never shown; other roles have no access; new address forgets the secret |
| Connecting | Same e-mail alone opens nothing; wrong password; right password; one organisation account for one person; disconnecting by the person and by an administrator |
| Sign-in | Button alone after connecting; return address outside the program ignored; two-step sign-in stays; hospital access stays; switched-off account refused |
| Rights | Administrator group at the provider changes nothing; group proposes a role; no sign-in before approval; changed role works from the next sign-in |
| Attacks | Token without signature, wrong key, wrong audience, wrong nonce, expired token, repeated answer, missing form token |
| Failure | Provider down: clear message, password works |

## Faults found and fixed

| Fault | Repair |
|---|---|
| In the code flow the library accepts a token without a signature | Refused (`OnTokenValidated`) |
| An error page (500) when the provider could not be reached | Asked first; clear message |

## Open

- Test with the hospital's own provider (list in the [guide](../security/SSO_CONFIGURATION_GUIDE.md))
- Independent security test
