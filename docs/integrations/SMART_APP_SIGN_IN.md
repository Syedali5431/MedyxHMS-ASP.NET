# Sign-in of people from other apps (SMART App Launch)

A doctor or nurse can let another app read the record of **one patient** for **one hour at most**. The app never learns the password. It follows [SMART App Launch 2](https://hl7.org/fhir/smart-app-launch/) as far as the table below says.

## How it works

1. An administrator registers the app under **Connections > FHIR**: hospital, end date, kinds of data, return addresses.
2. The app is opened from the chart (**Connected apps**) or sends the person to the sign-in address.
3. The person signs in to MedyxHMS as always, with two-step sign-in or single sign-on where these are in use.
4. The person sees the name and place of the app and the data it asks for, chooses the patient (from the chart: fixed) and clicks **Allow** or **Refuse**.
5. The app gets a code, exchanges it for a token and reads through `/fhir`.

## What is supported

| Part | State |
|---|---|
| Opening from the chart and from the app (`launch-ehr`, `launch-standalone`) | Yes |
| Apps with a secret (Basic or form) and apps in a browser without one | Yes |
| PKCE with S256 | Yes, and demanded from every app |
| Scopes `patient/<type>.rs`, `.r`, `.s`, `.read`, `patient/*` | Yes |
| Scopes for writing, `user/`, parts of a type (`?category=`) | Not given. The answer names what was given |
| `openid`, `fhirUser` (who is signed in) | No |
| Refresh tokens (`offline_access`, `online_access`) | No, on purpose: after an hour the person allows it again |
| Sign-in of a **patient** for the own record | No. The hospital has to decide first which apps patients may use |
| Signed keys instead of a secret (`private_key_jwt`) | No |

`/fhir/.well-known/smart-configuration` lists the addresses and abilities and needs no sign-in.

## Safety

| Danger | Answer |
|---|---|
| A false app or address | Only registered apps. The return address must be equal letter by letter; otherwise nobody is sent anywhere |
| A stolen code | It lives one minute, works once and only with the secret word of the app (PKCE). A mistake burns it. A second use ends the token too |
| Too much data | One patient, one hospital, and only kinds of data that the app has the right for **and** asked for. Read only |
| Confidential charts | Never given out, also not to a person who may open them. A chart that becomes confidential closes at once |
| The reason for the access is gone | App, account, role, password and hospital are looked up on every request. **End access** and **Switch off** work at once |
| Other web sites | A browser may call from the places of registered apps only |
| Who did it | The audit log has the person, app and patient: `FHIR_APP_ALLOWED`, `FHIR_APP_TOKEN`, `FHIR_READ`, `FHIR_SEARCH`, `FHIR_APP_ENDED` |

Codes and secrets are stored as SHA-256 values. Tables: `FhirApps`, `FhirAppSessions`.

## For developers

```
GET  https://<server>/ConnectedApps/Authorize?response_type=code&client_id=<id>&redirect_uri=<registered>&scope=launch/patient patient/Observation.rs
       &state=<random>&aud=https://<server>/fhir&code_challenge=<S256>&code_challenge_method=S256      (and launch=<value> when opened from the chart)
POST https://<server>/fhir/token   grant_type=authorization_code, code, redirect_uri, code_verifier, client_id, client_secret (if there is one)
```

The answer has `access_token`, `expires_in`, `scope` and `patient`. Opened from the chart, the start address gets `iss` and `launch`.

## Tests

`SmartAccessTests` and `tests/browser/smart-app.js` with a simulated app in Chrome and Firefox. **Not tested:** a real app of another company, and the official Inferno tests of SMART.

Before a real app is connected, the hospital needs a privacy assessment and an agreement with its supplier.
