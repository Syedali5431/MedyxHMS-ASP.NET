# Mobile app: how it is built

| Part | Where | Task |
|---|---|---|
| App | `mobile/MedyxHMS.Mobile` | .NET MAUI, one code for Android and iOS |
| Client | `mobile/MedyxHMS.Mobile.Core` | Requests, tokens, texts; no user interface, tested alone |
| Interface | `Controllers/Mobile` | `/api/mobile/v1`, see [MOBILE_API_GUIDE.md](MOBILE_API_GUIDE.md) |
| Sign-in | `Services/Mobile/MobileAccess.cs` | Tokens, devices, sign-out |
| Table | `MobileSessions` | One row per signed-in device |

.NET MAUI was chosen because the program and its team already use C#, and no second language is needed. The interface uses the same services as the website, so the rules exist once.

## What it does

| Patients | Staff |
|---|---|
| Next appointment, booking, cancelling | Appointments of the day |
| Record, prescriptions, released results | Finding a patient; allergies and last vital signs |
| Bills and payments (looking only) | Nursing tasks, finishing them |
| Notices, own devices | Assignments, shifts, messages, notices, choice of hospital |

Not in the app, on purpose: ordering, prescribing, giving medicines, signing results, emergency access to a confidential chart, paying. These stay on the website.

## Sign-in and tokens

1. Same rules as the website: password, lock after wrong tries, two-step code, approval, licence. Administrators need two-step sign-in.
2. The app gets an **access token** (15 minutes, encrypted by the server) and a **refresh key** (30 days). The database holds only a fingerprint of the key.
3. Each refresh gives a new key. An old key used again ends the session, because it may have been copied.
4. The session is looked up at every request. Signing out, switching off an account and a new password work at once.
5. At most 10 devices per person.

## Protection on the phone

- Keys are in the Android Keystore or the iOS Keychain and are left out of phone backups.
- No patient data is written to the phone. Without a connection the app shows nothing.
- Screenshots and the preview in the app list are blocked on Android.
- After 15 minutes in the background, and after each restart of the app, the password is asked for again.
- Only https. Plain http is accepted for the test computer only, in the test build.

## Limits

- **No offline work, no push messages.** Notices appear when the app is opened. Push needs an account at Google and Apple.
- **iOS was not built or tested**; that needs a Mac and an Apple developer account.
- Tested on an emulated Android phone, not on a real one.
- Not in a shop. The hospital must sign the app with its own key.
- English only.
