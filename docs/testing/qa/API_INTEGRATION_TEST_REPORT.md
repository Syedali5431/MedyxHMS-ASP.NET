| Interface | How it was tested | What only the partner can confirm |
|---|---|---|
| FHIR R4 | Over HTTP: access keys, rights, hospitals, search, wrong requests | An exchange with a real system; a sample was checked against AU Core with the HL7 validator (`docs/testing/FIREFOX_AU_CORE_REPORT.md`), conformance as a whole is not claimed |
| Apps with SMART App Launch | `smart-app.js`: approval, codes, wrong secrets and addresses, one patient for one hour | The app itself, the official Inferno tests |
| Mobile app | Over HTTP as patient, nurse and doctor; tokens, devices, slow-down of many sign-ins | Real telephones, push messages of Apple and Google |
| HL7, ASTM | A simulated analyser over the network | The analyser of the hospital |
| DICOMweb | A simulated image archive with invented pictures | The archive of the hospital |
| Payments | A simulated provider: success, refusal, delay, double message, wrong signature, refund. No real cards | An account at the provider |
| Insurance claims | Files made, answers read, wrong answers refused | The format and test system of the insurer |
| Sign-in with an organisation account | A simulated provider: wrong issuer, old and foreign tokens, unknown people | The provider of the hospital |
| Video | Two browsers with an artificial camera | Real networks and firewalls |
| Beds for other programs, `/api/beds` | `actions.js` | |

Simulated partners show that the program behaves as specified. They do not prove that a certain partner accepts it: **REQUIRES EXTERNAL VALIDATION**.
