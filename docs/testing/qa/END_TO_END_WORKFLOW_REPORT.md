| Workflow | Suites |
|---|---|
| Patient: registration, appointment, consultation, bill, payment | `workflows.js`, `portal.js` |
| In-patient: emergency, admission, bed, orders, medicine round, handover, discharge | `clinical.js`, `operations.js`, `actions.js` |
| Laboratory: order, sample, label, result, sign-off, release to the patient | `operations.js`, `diagnostics.js` |
| Imaging: order, plan, images, report, authorisation, correction | `operations.js`, `actions.js` |
| Pharmacy: prescription, dispensing, stock, bill, payment | `workflows.js`, `concurrency.js` |
| Surgery: theatre, team, checklist, report | `operations.js`, `workflows.js` |
| Staff: application, approval, shifts, leave, training, salary | `trial.js`, `staff.js` |
| Insurance: claim, batch, answer, payment | `claims.js`, `operations.js` |

Every step is checked in the database or on the page of the next person, not by the click alone.
