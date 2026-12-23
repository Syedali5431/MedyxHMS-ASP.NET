# Video consultations

## How it works

Doctor and patient talk in the browser. Nothing has to be installed and no outside company is involved. Sound and picture go **directly and encrypted** between the two devices (WebRTC, DTLS-SRTP). MedyxHMS only introduces the two browsers to each other and never receives the call, so it cannot record it. Outside platforms (Zoom, Teams, Google Meet or another https link) can still be used.

## Reception, nurses, doctors: planning

1. **Live Consultation > Schedule**: choose the patient, the doctor, the time and the duration.
2. Leave the platform on **Built in**.
3. The patient sees the visit in the portal under **Video Visits** and gets a notification there. The patient needs a portal account.

## Doctor: the consultation

1. Open the consultation and choose **Open the room**. The room opens 15 minutes before the time.
2. When the patient is in the waiting room, choose **Let the patient in**.
3. **Finish** ends the call. A summary for the patient is optional and is shown in the portal only if you tick the box. Write the medical note in the chart as usual.
4. A follow-up date is shown to the patient. The appointment itself still has to be booked.

Only the doctor of the consultation can open the room, not even an administrator.

## Patient

1. Open **Video Visits** in the portal, read the text and agree.
2. Shortly before the time choose **Enter the waiting room** and allow camera and microphone.
3. If the connection is lost, it is restored automatically. Otherwise choose **Connect again** or reload the page.
4. After the visit the summary is on the same page, if the doctor released it.

## Administrator

**Connections > Video consultations**

| Setting | Meaning |
|---|---|
| STUN server | Helps the browsers find a direct way over the internet |
| TURN server and shared secret | Passes on the encrypted call when a direct way is blocked. Works with coturn (`use-auth-secret`). Browsers receive a password that is valid for four hours |
| Room opens / closes | 15 minutes before the start and 30 minutes after the planned end |

- **The website must use https.** Browsers give no camera access otherwise (except on the server itself).
- Without STUN and TURN, calls work reliably only inside one network. For patients at home plan a TURN server.
- Rooms are kept in the memory of one server. If MedyxHMS runs on several servers, requests of one user must always reach the same server and both participants must share it.

## Privacy

| Topic | Solution |
|---|---|
| Consent | The patient agrees in the portal before the first entry; text and time are stored |
| Recording | None. A participant could still film the screen |
| Access | Own visits only, checked with every request; other numbers look as if they did not exist |
| Expiry | The room opens and closes by time, and closes when the visit ends or is cancelled |
| Audit log | Planning, consent, entering, letting in, interruptions, leaving, end, release. Never the content |
| Sharing | Staff notes and the medical note are not shown to the patient |

## Problems

| Message | What to do |
|---|---|
| Camera and microphone are blocked | Allow both next to the address in the browser, then **Connect again** |
| The connection could not be restored | Try another network. If it happens often, the hospital needs a TURN server |
| The room opens at … | Come back at that time |

## Limits

Two participants, no screen sharing, no chat, no interpreter. A video consultation is not for emergencies. Consent wording and local telehealth rules have to be checked by the hospital.
