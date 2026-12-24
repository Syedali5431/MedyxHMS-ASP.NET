# Mobile interface, version 1

Base address: `https://<your address>/api/mobile/v1`. JSON in and out, off until an administrator switches it on (**Setup / Settings > Connections > Mobile app**). While it is off, every address answers 404.

This interface belongs to the MedyxHMS app. Other programs use [FHIR](../integrations/FHIR_API_GUIDE.md).

## Sign-in

```
POST /sign-in      { "user": "...", "password": "...", "code": null, "device": "Phone of Ana", "platform": "Android" }
200                { "accessToken": "...", "expiresIn": 900, "refreshToken": "..." }
POST /refresh      { "refreshToken": "..." }        new tokens; the old key is worthless afterwards
POST /sign-out                                      ends this device
```

Send `Authorization: Bearer <accessToken>` with every other request. When two-step sign-in is on, the first answer is 401 with an error saying so; send the same request with `code`.

An old refresh key used again ends the whole session. Two refreshes at the same moment give one new key.

## Errors

```
{ "error": "invalid", "message": "Text for the person" }
```

| Status | Meaning |
|---|---|
| 400 | Something entered is not valid |
| 401 | Not signed in, token expired or session ended |
| 403 | Not allowed: role, right, licence, inactive account, confidential chart |
| 404 | Not found, or the interface is off |
| 429 | Too many tries |

A wrong password and an unknown person get the same answer.

## Everybody

| Request | Purpose |
|---|---|
| `GET /me` | Name, roles, hospitals, unread notices |
| `POST /hospital` `{hospitalId}` | Choose the hospital to work in |
| `GET /devices`, `POST /devices/{id}/sign-out` | Own devices |
| `GET /notifications`, `POST /notifications/{id}/read`, `POST /notifications/read-all` | Notices, newest 50 |

## Patients: `/patient`

| Request | Purpose |
|---|---|
| `GET /home`, `GET /profile` | Next appointment and figures; own details |
| `GET /appointments` | Own appointments, newest 100 |
| `GET /booking` | Doctors and hospitals to choose from |
| `POST /appointments` `{doctorId, hospitalId, when, reason}` | Book |
| `POST /appointments/{id}/cancel` `{reason}` | Cancel |
| `GET /records`, `/prescriptions`, `/bills`, `/payments` | Newest 100 each |
| `GET /results` | Laboratory and imaging. A result that is not released is listed without its value |

## Staff: `/staff`

| Request | Purpose | Who |
|---|---|---|
| `GET /home` | Today at a glance | All staff |
| `GET /appointments?day=2026-12-24` | Appointments of a day | With the right for appointments |
| `GET /patients?q=` | Search, up to 20 | With the right for patients |
| `GET /patients/{id}` | Allergies, problems, last vital signs | Roles that may read charts |
| `GET /tasks`, `GET /assignments` | Own ward patients | Ward roles |
| `POST /tasks/{id}/finish` `{done, outcome}` | Finish a nursing task | Clinicians |
| `GET /shifts` | Own shifts, next 60 | All staff |
| `GET /messages`, `GET /messages/{id}`, `GET /colleagues?q=`, `POST /messages` `{recipientId, subject, body, replyTo}` | Messages | All staff |

The rights of the website apply to each request. The person and the hospital come from the token, never from the request.

## Limits

100 requests a minute per person and page; sign-in is slowed down per address. Answers may not be stored (`no-store`). Without https only the server's own computer is served.
