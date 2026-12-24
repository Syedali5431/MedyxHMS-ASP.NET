# Integration architecture

Every link is off until the hospital sets it up. Tests used simulated partners; **no real device, account or partner was available**.

| Link | Direction | Way | Code | Design |
|---|---|---|---|---|
| Other programs | out, reading only | FHIR R4, client credentials | `FhirService` | [FHIR](../integrations/FHIR_ARCHITECTURE.md) |
| Laboratory analysers | in | HL7 v2 and ASTM over the network, files | `LabDeviceListener`, `LabDeviceService` | [Analysers](../integrations/LAB_ANALYSER_INTEGRATION.md) |
| Image archive | out, reading | DICOMweb, link to the viewer | `PacsService` | [PACS](../integrations/DICOM_PACS_INTEGRATION.md) |
| Payment providers | both | Page of the provider, answer checked by the server | `OnlinePaymentService`, `PaymentGatewayService` | [Payments](../finance/PATIENT_PORTAL_PAYMENTS.md) |
| Insurers | both | Files (CSV, XML) sent and read by staff | `ClaimExchangeService` | [Claims](../finance/INSURANCE_INTEGRATION.md) |
| Video | browser to browser | WebRTC; the program passes on the connection data | `TelemedicineService` | [Telemedicine](../telemedicine/TELEMEDICINE_GUIDE.md) |
| Identity provider | both | OpenID Connect | `SsoService` | [Single sign-on](../security/SSO_ARCHITECTURE.md) |
| Mail, SMS | out | SMTP, Twilio, Africa's Talking | `Services/Implementations` | [Runbook](../reference/DEPLOYMENT-RUNBOOK.md) |

## Common rules

1. Nothing from outside changes the chart by itself. An analyser result waits for a pathologist; an insurer's answer is booked by a person.
2. The same message or payment twice counts once.
3. What does not fit is kept in a list for people. It is not dropped.
4. Secrets are encrypted in the database or given as environment variables.
5. A link that fails does not stop the work: results, payments and claims can be entered by hand.
