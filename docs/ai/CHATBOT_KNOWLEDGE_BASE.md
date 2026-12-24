# Help assistant: knowledge base

185 topics written by people (`Help/topics`) and the facts of 305 pages (`Help/pages.json`: title, fields, buttons, columns). It holds no patient data, no passwords and no live settings.

| File | Subject | Topics |
|---|---|---|
| `01-getting-started.md` | Getting started | 10 |
| `02-patients.md` | Patients | 6 |
| `03-appointments-opd.md` | Appointments and outpatients | 9 |
| `04-inpatients.md` | Inpatients, beds and discharge | 8 |
| `05-emergency.md` | Emergency department | 5 |
| `06-nursing.md` | Nursing | 8 |
| `07-chart-orders.md` | Patient chart, orders, results and alerts | 11 |
| `08-pharmacy.md` | Pharmacy | 5 |
| `09-laboratory.md` | Laboratory (Pathology) | 8 |
| `10-radiology-theatre.md` | Radiology and operation theatre | 6 |
| `11-blood-ambulance.md` | Blood bank and ambulance | 3 |
| `12-billing-insurance.md` | Billing, insurance and finance | 12 |
| `13-inventory-procurement.md` | Inventory and purchasing | 9 |
| `14-staff-hr.md` | Staff, roster, leave and payroll | 11 |
| `15-administration.md` | Administration and settings | 12 |
| `16-quality.md` | Quality and safety | 5 |
| `17-specialist.md` | Specialist services | 2 |
| `18-reports-messages.md` | Reports, messages and files | 8 |
| `19-patient-portal.md` | Patient portal | 11 |
| `20-troubleshooting.md` | Troubleshooting | 8 |
| `21-buttons.md` | Common buttons | 8 |
| `22-rules-connections.md` | Alert rules, medicine reference and connections | 8 |

## How a topic is written

```
## How do I verify an allergy?
> url: /ClinicalChart | keywords: verify allergy, confirm allergy
1. Open the patient ...
```

- `url`: the page. Its access rules decide who may read the topic. `/` means everybody.
- `open`: the page a link opens when `url` needs a record.
- `for: Patient`: patient portal only.
- `button`: explains buttons with these names everywhere.
- The first four keywords are also given to the model. Put the most telling ones first.
- Names of menus and buttons in **bold**, exactly as on the page.

Changes count within a minute, without a restart.

## Keeping it correct

1. After changing a page, change its topic.
2. Record the pages again: `node tests/browser/build-help-index.js` on a test copy. Compare with the version before: pages that need a certain record (for example theatre forms) are only found when the test data has one.
3. Run the unit tests. They check that every topic is found by its own title, that no topic appears twice, and that the search did not get worse.
4. Look at **Chatbot > Analytics** for questions without an answer and add topics or keywords.
