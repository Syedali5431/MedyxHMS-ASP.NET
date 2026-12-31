# Interfaces and integrations

> Written by `tests/browser/qa-reports.js` from the results of the tests on 2026-12-27. Only test copies with invented patients were used.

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

## fhir.js: 24 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| a nurse cannot open the connections page | PASSED |
| an administrator gives access and sees the secret once | PASSED |
| the secret is stored as a fingerprint only | PASSED |
| an administrator cannot give access to a hospital they do not work in | PASSED |
| access without any kind of data is refused | PASSED |
| right credentials give a token for 15 minutes | PASSED |
| credentials in the Authorization header work too | PASSED |
| wrong credentials and other grants are refused | PASSED |
| no token, a wrong token or the website sign-in do not open the interface | PASSED |
| the capability statement is public and lists what exists | PASSED |
| the patient is read, with a fingerprint that saves a second transfer | PASSED |
| every offered type answers a search | PASSED |
| the journey of the patient is there | PASSED |
| the links lead through all pages | PASSED |
| a client reads only the types it was given | PASSED |
| a client of another hospital does not find the patient | PASSED |
| a confidential chart is closed | PASSED |
| unknown types, ids and parameters are refused as OperationOutcome | PASSED |
| nothing can be changed | PASSED |
| twenty requests at once give the same answer | PASSED |
| reads, searches and refusals are in the audit log | PASSED |
| a client is slowed down after too many requests | PASSED |
| switching a client off ends its open tokens at once | PASSED |
| no script or server errors | PASSED |

## australian-data.js: 20 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| the button on the patient page leads reception to the form | PASSED |
| wrong numbers are explained beside the field and nothing is saved | PASSED |
| right details are saved, also when typed with spaces | PASSED |
| the form shows the saved values again | PASSED |
| the patient page shows the answers, own words as text and only the end of the numbers | PASSED |
| the audit log names the fields, not the values | PASSED |
| the same IHI is refused for a second patient | PASSED |
| nurses and pharmacists cannot open the form | PASSED |
| reception cannot open the numbers of doctors and hospitals | PASSED |
| a form without its security token is refused | PASSED |
| an unknown patient is not found | PASSED |
| a confidential chart closes the form, for saving too | PASSED |
| an administrator saves the number of a doctor | PASSED |
| a wrong kind of number is refused | PASSED |
| an administrator saves the numbers of a hospital | PASSED |
| a program with the right reads the details | PASSED |
| it finds the patient by the IHI | PASSED |
| a program without the right gets nothing of it | PASSED |
| the form fits a phone | PASSED |
| no script or server errors | PASSED |

## diagnostics.js: 22 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| nurses cannot open the analysers, laboratory staff cannot set them up | PASSED |
| an administrator adds a network analyser | PASSED |
| a pathologist links the code; a different unit is refused | PASSED |
| the program listens within a minute | PASSED |
| a good message is acknowledged and entered, not completed | PASSED |
| the same message again is acknowledged and not entered twice | PASSED |
| the number of another patient stops the result | PASSED |
| an unknown code and a wrong unit are refused | PASSED |
| an unreadable message is answered with an error | PASSED |
| a connection cut half-way stores nothing; the repeat works | PASSED |
| two messages in one connection are both answered | PASSED |
| a sample that has not arrived waits; "Try again" enters it later | PASSED |
| refused messages are listed and dismissed with a reason | PASSED |
| a file sent by hand works too | PASSED |
| switched off, the port closes | PASSED |
| the PACS is connected; the password is stored encrypted and not shown | PASSED |
| images of another patient are not linked | PASSED |
| the study is found, series and preview are shown | PASSED |
| a preview needs a sign-in and a valid number | PASSED |
| a silent PACS gives a clear message, not an error page | PASSED |
| a new address forgets the saved password | PASSED |
| no script or server errors | PASSED |

## mobile-api.js: 35 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| switched off nothing answers | PASSED |
| an administrator switches it on | PASSED |
| a nurse cannot open these settings | PASSED |
| a wrong password and an unknown person get the same answer | PASSED |
| a patient signs in; the answer may not be stored | PASSED |
| only fingerprints of the keys are in the database | PASSED |
| without a token, with a wrong one or with a browser cookie nothing opens | PASSED |
| two-step sign-in is asked for and checked | PASSED |
| the patient sees the own profile and lists | PASSED |
| bills and appointments are exactly those of the database | PASSED |
| a patient cannot open the pages of staff | PASSED |
| a result without a signature is shown as not released, without its value | PASSED |
| the patient portal follows the same rule on the page, in the file and in the copy of the data | PASSED |
| a hospital that does not sign results can release finished ones by a setting | PASSED |
| a booking is checked and saved | PASSED |
| an appointment of somebody else cannot be cancelled, the own one can, once | PASSED |
| a notice of somebody else cannot be marked as read | PASSED |
| staff open their pages; a nurse has no list of an accountant | PASSED |
| a task of an assigned patient appears and is finished with a trace | PASSED |
| a confidential chart stays closed | PASSED |
| a message reaches the colleague; nobody else can read it, no patient can get one | PASSED |
| the search for a colleague finds staff and never a patient | PASSED |
| a hospital without access cannot be chosen | PASSED |
| an administrator without two-step sign-in gets nothing | PASSED |
| a refresh gives new keys; the old one used again ends the session | PASSED |
| two refreshes at the same time give one new key | PASSED |
| an expired device must sign in again | PASSED |
| signing out works at once | PASSED |
| nobody can sign out the device of somebody else | PASSED |
| a person signs out a lost phone on the website | PASSED |
| an administrator signs out a device | PASSED |
| a switched-off account and a new password end every device | PASSED |
| without https only this computer is served | PASSED |
| many sign-ins from one address are slowed down | PASSED |
| no script errors on the way | PASSED |

## smart-app.js: 30 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| an app without a return address or with an unsafe one is refused | PASSED |
| an app on a server gets a secret, an app in a browser none | PASSED |
| the list shows that people sign in | PASSED |
| the description names the addresses and is open to every site | PASSED |
| a person who is not signed in signs in first and then sees the question of the app | PASSED |
| the nurse finds the patient, sees what is asked for and allows it | PASSED |
| the token reads this patient | PASSED |
| no other patient can be read or found | PASSED |
| kinds of data the app has no right for are closed | PASSED |
| nothing can be written | PASSED |
| the token does not open the website or the mobile interface | PASSED |
| a chart that becomes confidential closes at once | PASSED |
| a doctor opens the app from the chart: the patient is fixed | PASSED |
| the person sees the access and ends it | PASSED |
| nobody ends the access of somebody else | PASSED |
| an app in a browser works without a secret, called from its own page | PASSED |
| other sites are not let in by the browser | PASSED |
| an unknown app or return address gets nobody sent anywhere | PASSED |
| mistakes go back to the app with the name of the standard | PASSED |
| the person can refuse | PASSED |
| a code works once, and the second use ends the token | PASSED |
| of ten simultaneous uses of a code at most one gets a token | PASSED |
| wrong secret word, secret or address: no token | PASSED |
| an app for people never gets a token without a person | PASSED |
| a forged form of another site is refused | PASSED |
| people of the office cannot allow an app | PASSED |
| the audit log names the person, the app and the patient | PASSED |
| the code is stored as a fingerprint only | PASSED |
| switching the app off ends every token at once | PASSED |
| no script or server errors | PASSED |

## au-core.js: 24 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| the test data has every vital sign of AU Core | PASSED |
| the test data has every kind of resource | PASSED |
| the validator looked at every file | PASSED |
| Appointment (R4): 19 checked | PASSED |
| DiagnosticReport (R4): 21 checked | PASSED |
| DocumentReference (R4): 5 checked | PASSED |
| MedicationAdministration (R4): 7 checked | PASSED |
| Observation (R4): 43 checked | PASSED |
| ServiceRequest (R4): 8 checked | PASSED |
| au-core-allergyintolerance: 8 checked | PASSED |
| au-core-bloodpressure: 22 checked | PASSED |
| au-core-bodyheight: 6 checked | PASSED |
| au-core-bodytemp: 22 checked | PASSED |
| au-core-bodyweight: 6 checked | PASSED |
| au-core-condition: 9 checked | PASSED |
| au-core-diagnosticresult-path: 19 checked | PASSED |
| au-core-encounter: 27 checked | PASSED |
| au-core-heartrate: 22 checked | PASSED |
| au-core-medicationrequest: 5 checked | PASSED |
| au-core-organization: 1 checked | PASSED |
| au-core-patient: 9 checked | PASSED |
| au-core-practitioner: 15 checked | PASSED |
| au-core-procedure: 10 checked | PASSED |
| au-core-resprate: 21 checked | PASSED |

## payments.js: 21 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| without a provider the portal says so and takes nothing | PASSED |
| a patient pays; the bill is paid once and a receipt is there | PASSED |
| the same confirmation again, from browser and server at once, books nothing more | PASSED |
| a cancelled payment changes nothing and can be continued | PASSED |
| a declined payment is shown as not completed | PASSED |
| the browser never comes back; the server message books it | PASSED |
| neither comes; the regular check finds the payment | PASSED |
| the provider is down when the patient returns; nothing is lost | PASSED |
| two starts at once lead to one attempt or a clear answer, never to two payments | PASSED |
| forged messages and returns book nothing | PASSED |
| a huge message to the public address is cut off, a query with SQL in it is refused | PASSED |
| another patient's bill and payment do not exist for this patient | PASSED |
| another amount or currency is not booked; the office decides | PASSED |
| paid at the counter meanwhile: no overpayment on the bill | PASSED |
| a refund is recorded on the bill, never twice and never too much | PASSED |
| the statement of the provider is compared | PASSED |
| nurses and patients cannot open the office pages | PASSED |
| staff start a payment at the counter and come back to the bill | PASSED |
| a provider with a posted form works in the browser and the name of the patient is safe | PASSED |
| no card field anywhere, keys are not shown | PASSED |
| no script or server errors | PASSED |

## claims.js: 10 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| an administrator sets up the layout; a wrong one is refused | PASSED |
| incomplete claims cannot be sent and the reason is shown | PASSED |
| a file is made, downloaded and marked as sent | PASSED |
| the answer moves the claims; lines that do not fit are listed | PASSED |
| the same answer is not read twice | PASSED |
| a rejected claim goes again only with the correction | PASSED |
| a settlement goes on the bill once | PASSED |
| a new claim cannot start as approved | PASSED |
| nurses cannot open the files | PASSED |
| no script or server errors | PASSED |

## telemedicine.js: 27 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| laboratory staff cannot open video consultations | PASSED |
| the reception plans a visit; the patient is told | PASSED |
| a second visit at the same time, the past and a link without https are refused | PASSED |
| the patient sees the visit, but not the notes for staff | PASSED |
| without agreement there is no way into the room | PASSED |
| the patient agrees and enters the waiting room | PASSED |
| camera and microphone are allowed in the room only | PASSED |
| nothing passes before the doctor lets the patient in | PASSED |
| the doctor sees the patient waiting and lets them in; picture and sound arrive on both sides | PASSED |
| microphone and camera can be switched off and on | PASSED |
| the room fits a phone | PASSED |
| the patient reloads the page; the call comes back by itself | PASSED |
| a lost network is shown and the call comes back | PASSED |
| administrator, nurse and reception cannot enter the room or listen | PASSED |
| another patient's visit does not exist for this patient | PASSED |
| without a sign-in or without the form token nothing opens | PASSED |
| the doctor finishes; the patient sees the end and the released summary only | PASSED |
| a summary taken back is no longer shown | PASSED |
| an ended visit cannot be opened again | PASSED |
| every step is in the audit log, no content of the call | PASSED |
| too early the room is closed | PASSED |
| after its time the room is closed | PASSED |
| an unknown status is refused; a missed visit is closed | PASSED |
| an outside link is shown only after the agreement and in time | PASSED |
| the reception cancels with a reason; the link is gone | PASSED |
| TURN: the secret is stored encrypted, browsers get a password for a few hours only | PASSED |
| no script or server errors | PASSED |

## sso.js: 40 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| switched off there is no button and no way in | PASSED |
| an administrator role for a group is refused | PASSED |
| a provider without https is refused | PASSED |
| the settings are saved, the secret encrypted and never shown | PASSED |
| the connection test reads the addresses and keys of the provider | PASSED |
| other roles cannot open or save the settings | PASSED |
| a known e-mail address alone does not open an account | PASSED |
| and no second account can be asked for with it | PASSED |
| a wrong password does not connect | PASSED |
| the right password connects and signs in | PASSED |
| from then on the button is enough, and the wanted page opens | PASSED |
| a changed e-mail address or an administrator group at the provider changes nothing | PASSED |
| a return address outside the program is ignored | PASSED |
| signed in, a person connects the own account only after a question | PASSED |
| an account of the organisation belongs to one person only | PASSED |
| two-step sign-in stays in force | PASSED |
| the person sees only the own hospitals | PASSED |
| a refusal by the provider does not sign in | PASSED |
| an expired token does not sign in | PASSED |
| a token signed with another key does not sign in | PASSED |
| an unsigned token does not sign in | PASSED |
| a token for another program does not sign in | PASSED |
| a token of another issuer does not sign in | PASSED |
| a token of another sign-in does not sign in | PASSED |
| a token without a person does not sign in | PASSED |
| an invented or repeated answer does not sign in | PASSED |
| forms without the form token are refused | PASSED |
| an administrator role cannot be asked for | PASSED |
| a new person asks for an account; the group proposes the role | PASSED |
| before the approval the person cannot sign in | PASSED |
| after the approval the person can, without rights of an administrator | PASSED |
| a switched-off account cannot sign in | PASSED |
| a changed role counts from the next sign-in | PASSED |
| signing out offers to end the session at the provider too | PASSED |
| an account without a password cannot be locked out by disconnecting | PASSED |
| a person disconnects the own account | PASSED |
| an administrator disconnects an account | PASSED |
| a new address of the provider forgets the old secret | PASSED |
| while the provider is down the password still works | PASSED |
| no script errors on the way | PASSED |

## actions.js: 55 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| problem: added by a doctor, then set to resolved | PASSED |
| history entry: marked as entered in error, stays readable | PASSED |
| medicine order: stopped by a doctor with a reason | PASSED |
| order: rejected with a reason | PASSED |
| emergency: a patient gets a bed and leaves before the treatment, the bed is free; after a doctor has started that is refused | PASSED |
| nursing: care plan evaluated, fluid entry struck out and not counted | PASSED |
| bed: reserved, reservation ended, the bed is free again | PASSED |
| purchase order: cancelled with a reason | PASSED |
| purchase bill: lines, submitted, approved, goods received into stock, paid in two parts, not more than owed | PASSED |
| insurance of a patient: added and deleted | PASSED |
| document of a patient: shared with the portal and hidden again | PASSED |
| quality document: new, submitted, approved by another person, withdrawn | PASSED |
| internal audit: planned, started, finding, corrective action done and checked | PASSED |
| theatre: block of time added and removed | PASSED |
| specialist case: a charge reaches the bills of the patient | PASSED |
| booking from the website: declined by the hospital | PASSED |
| own profile: phone number changed | PASSED |
| own picture: uploaded, a file that is no picture refused, removed | PASSED |
| printer: added and deleted | PASSED |
| scheduled report: added and deleted | PASSED |
| patient: own appointment cancelled in the portal, the time is free again | PASSED |
| booking from the website: a state that does not exist is refused with an error, not shown as a success | PASSED |
| a second click on "Record payment" while the first is on its way does not send the form again (the form has a field called "method") | PASSED |
| beds: a patient gets one bed only, moves to another, not to intensive care without approval, and the bed is free after the release | PASSED |
| beds for other programs (/api/beds): assign, refuse a second bed, transfer, state, release; not for a doctor | PASSED |
| laboratory and imaging: the edit page keeps the state of the order, and only known states are taken | PASSED |
| imaging: a picture is added; an authorised report is locked, and a correction by the radiologist takes the authorisation back | PASSED |
| laboratory: printing a label is in the history of the sample | PASSED |
| insurance claim: moved to the next step from the list, a step backwards is refused | PASSED |
| printers: test page and report reach a network printer, a printer that is switched off is reported | PASSED |
| report template: saved, a field removed; the older reports are taken over only once | PASSED |
| access to a report: an unknown report is refused, a known one is taken from a role and given back | PASSED |
| staff: a person switched off cannot sign in; switched on again they need the new password | PASSED |
| account request: rejected, the person cannot sign in | PASSED |
| log: only entries older than the set time are deleted | PASSED |
| licence: cannot be renewed by hand, a foreign key is refused, the reminder answers, the licence stays valid | PASSED |
| video visit: fifteen minutes longer; a reported problem is noted | PASSED |
| request for help from the assistant: answered by an administrator | PASSED |
| mail settings: the connection check answers without an error | PASSED |
| mobile app: notices read one by one and all, a lost telephone signed out | PASSED |
| staff password set by an administrator: works once, then the person must choose an own one | PASSED |
| Password Mgmt: an administrator sets a password, two different entries are refused | PASSED |
| two-step sign-in of a member of staff: switched off with the password only | PASSED |
| patient: two-step sign-in off with the password only, own password changed, picture removed | PASSED |
| emergency: seen by a doctor, then discharged home; without instructions it is refused | PASSED |
| triage scale: a draft is rejected by a doctor with a reason, the scale in use stays | PASSED |
| safety rule: a changed version is rejected; an earlier approved version is put back in force | PASSED |
| laboratory: a sample is rejected with a reason; a sign-off is taken back with reason and password | PASSED |
| quality document: a new version is uploaded, a file of another kind refused | PASSED |
| notice: read one by one, a notice of another person is not touched | PASSED |
| privacy request of a patient: copy of the record, a refusal needs reasons, the answer reaches the patient | PASSED |
| beds: the menu of a bed sets it to cleaning and back, an unknown state is refused | PASSED |
| stay: the discharge button of the list opens the discharge form | PASSED |
| expired licence: the request to the SuperAdmin is recorded | PASSED |
| assistant: agreement, rating, request for help, own conversations deleted | PASSED |

## remaining.js: 8 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| list of beds for other programs: the beds of the own hospital, none for a visitor | PASSED |
| settings for apps of the old kind: closed when switched off, no secrets when switched on | PASSED |
| payment provider: a message without a valid signature changes nothing | PASSED |
| payment provider settings: saved, the secret is not shown and stays when the field is left empty | PASSED |
| mobile interface: own notices and the appointments of today, nothing without a key | PASSED |
| sign-in page of the portal: wrong password refused, patient in, staff sent away, sign-out ends the session | PASSED |
| forgotten portal password: the same words with and without an account, a wrong link changes nothing | PASSED |
| own report: columns added with the button are saved in the chosen order | PASSED |

## mobile-app.js: 23 passed, 0 failed

| Test case (expected result) | Actual result |
|---|---|
| the app starts with the sign-in page | PASSED |
| an insecure address is refused | PASSED |
| a wrong password is explained | PASSED |
| a patient signs in | PASSED |
| the page Test results opens with data | PASSED |
| the page Prescriptions opens with data | PASSED |
| the page Medical records opens with data | PASSED |
| the page Bills opens with data | PASSED |
| the page Payments opens with data | PASSED |
| the page My details opens with data | PASSED |
| the page My devices opens with data | PASSED |
| a patient asks for an appointment | PASSED |
| only the key and the address are on the phone, encrypted | PASSED |
| after a restart the password is needed | PASSED |
| without a connection the app says so | PASSED |
| a nurse signs in | PASSED |
| the nurse opens an assigned patient | PASSED |
| the nurse finishes a task | PASSED |
| the nurse finds a patient | PASSED |
| shifts open | PASSED |
| the nurse writes to the doctor | PASSED |
| a device signed out by the hospital returns to the sign-in page | PASSED |
| signing out ends the session at the hospital | PASSED |
