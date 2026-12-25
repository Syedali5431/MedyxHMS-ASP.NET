# Australian data fields

25 December 2026. Definitions: [AU Base 6.0.0](https://hl7.org.au/fhir/) and [AU Core 2.0.0](https://hl7.org.au/fhir/core/).

## What is recorded

| Field | Check | Sent in FHIR as |
|---|---|---|
| IHI of the patient | 16 digits, 800360, Luhn check digit; one patient only | identifier `.../id/hi/ihi/1.0`, type NI |
| Medicare number, month of expiry | 10 or 11 digits, check digit | identifier `.../id/medicare-number`, type MC, end of period |
| DVA number and card | State letter, war code, at most 9 characters | identifier `.../id/dva`, type of the card |
| Indigenous status | The five national answers | extension `indigenous-status` |
| Gender | Man, woman, non-binary, own term, declined | extension `individual-genderIdentity` |
| Pronouns | he, she, they, own words, declined | extension `individual-pronouns` |
| Sex recorded at birth | Male, female, another term, declined | extension `individual-recordedSexOrGender` |
| HPI-I of a doctor | 16 digits, 800361, check digit; one doctor only | identifier `.../id/hi/hpii/1.0`, type NPI |
| HPI-O and ABN of a hospital | 800362 and check digit; ABN check digits | identifiers, types NOI and XX |

The field **Gender** of the registration stays as it was and is sent as the administrative gender.

"Not recorded" is not sent. "Not stated" and "declined" are answers and are sent as such.

## Who sees it

- **Changing:** Receptionist, Admin, SuperAdmin. Numbers of doctors and hospitals: Admin, SuperAdmin.
- **Patient page:** Doctor, Nurse, Receptionist, Admin, SuperAdmin see the answers and the last four digits.
- **Confidential chart:** the form is closed like the rest of the chart.
- **Patient:** the details are part of the copy of the record in the portal.
- **Other programs:** only with the separate right **Also Australian details**. Access given before this version does not receive them.
- **Audit log:** names the changed fields, never the values.

A search by a national number has the number in the address (FHIR defines it so). MedyxHMS does not log addresses with their search values; check the log of a proxy in front of it.

## Limits

- **The form is checked, not the person.** The program has no connection to the Healthcare Identifiers Service or to Medicare. A correct check digit does not prove that a number was issued.
- The use of healthcare identifiers is regulated by the Healthcare Identifiers Act 2010. The hospital must check that it may collect and pass them on.
- The wording of the questions needs the approval of the hospital.
- The numbers are stored as readable text in the database, like the other patient data.

## Still missing for AU Core

1. The run of the HL7 validator with the AU Core package.
2. SNOMED CT-AU, AMT and LOINC codes: mapping and licences.
3. SMART App Launch.

Tables: `PatientNationalDetails`, `DoctorNationalNumbers`, `HospitalNationalNumbers`. No existing table is changed. Rules and codes: `Services/Clinical/AustralianData.cs`.
