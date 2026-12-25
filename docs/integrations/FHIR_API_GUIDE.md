# FHIR interface: guide for developers

Address: `https://<your server>/fhir`. Format: JSON.

## 1. Get access

An administrator opens **Admin > Setup / Settings > Connections**, enters the name and purpose of your program, ticks the data it needs and gives you the client id and secret on a safe way.

## 2. Get a token

```
curl -X POST https://<your server>/fhir/token -d grant_type=client_credentials -d client_id=<id> -d client_secret=<secret>
```

The answer has `access_token`, valid for 15 minutes. Client id and secret may also be sent as HTTP Basic sign-in.

Apps that a doctor or nurse opens get their token another way: [SMART_APP_SIGN_IN.md](SMART_APP_SIGN_IN.md).

## 3. Read and search

```
curl -H "Authorization: Bearer <token>" "https://<your server>/fhir/Patient?family=Smith&birthdate=1980-05-01"
curl -H "Authorization: Bearer <token>" "https://<your server>/fhir/Observation?patient=12&category=laboratory&date=ge2026-01-01"
curl -H "Authorization: Bearer <token>" "https://<your server>/fhir/Observation/lab-31"
```

`GET /fhir/metadata` needs no token and lists every resource with its search parameters.

- Clinical resources need `patient` (or `_id`).
- National numbers are searched with their address: `identifier=http://ns.electronichealth.net.au/id/hi/ihi/1.0|<number>` (URL-encoded). This needs the right **Also Australian details**; without it the answer is 403.
- Vital signs carry LOINC codes. Programs with the right **Also SNOMED CT codes for vital signs** get the SNOMED CT code of AU Core as a second one. Look for the code you know; do not rely on the position.
- `date` takes `eq`, `ge`, `gt`, `le`, `lt`, and may appear twice for a period.
- `_count` is 20 unless given, 100 at most. Follow the `next` link for more.
- A read returns an `ETag`. Send it as `If-None-Match` to get `304` when nothing changed.

## Errors

Every error is an `OperationOutcome`, except those of `/token`, which follow OAuth 2.0.

| Status | Meaning |
|---|---|
| 400 | Unknown parameter, wrong value, or `patient` missing |
| 401 | No valid token: get a new one |
| 403 | This client, or this permission of a person, does not cover that type |
| 404 | Does not exist, or is not visible to this client |
| 405 | The interface is read-only |
| 406 | Only JSON |
| 429 | Too many requests: wait for the time in `Retry-After` |
