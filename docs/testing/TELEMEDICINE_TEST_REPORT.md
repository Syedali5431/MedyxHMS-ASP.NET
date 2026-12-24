# Test report: video consultations

Run on 24 December 2026 against a copy of the database, with invented patients. `tests/browser/telemedicine.js`: **27 passed, 0 failed**. The call is a real one between two Chrome windows on one computer, with Chrome's artificial camera and microphone; the patient's window has the size of a phone.

| Area | Checked |
|---|---|
| Doctor | Waiting patient shown, let in, picture and sound arrive, finish, release and withdraw the summary |
| Patient | Agreement needed first, waiting room, picture and sound arrive, mute, camera off, phone size |
| Invalid links | Unknown numbers, http links, visits of another patient |
| Time | Too early, too late, ended, cancelled, missed |
| Unauthorised | Laboratory, nurse, reception and administrator cannot enter or listen; no sign-in; no form token |
| Network | Page reloaded, network lost for several seconds: the call comes back |
| Privacy | Staff notes hidden, audit log complete without content, camera allowed in the room only |
| TURN | Secret encrypted, passwords for browsers limited to four hours |

## Not tested

- A call over the internet and through a real TURN server: none is available here.
- Real cameras, iPhone (Safari) and Android devices.
- Quality on slow connections.

Test these with the hospital's own network before use.
