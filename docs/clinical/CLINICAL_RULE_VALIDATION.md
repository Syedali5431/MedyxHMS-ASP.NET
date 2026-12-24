# Validation of clinical rules and reference data

Who does what before a rule or an edition of a medicine reference may influence care. **At the time of writing nothing has been validated clinically: the program contains no rule and no reference.** The tests in this repository use invented medicines and show that the program works, not that any content is right.

## Roles

| Role in the program | May |
|---|---|
| Doctor | Write, test and approve rules written by others; reject; roll back; switch on and off; approve and use reference editions |
| Administrator | Write and test rules, switch rules off, import a reference. Cannot approve and cannot switch on |
| Pharmacist | Import a reference; approve one imported by somebody else; link medicines; verify allergies; read rules |
| Nurse | Read rules and answer alerts |

The program checks the role, not the qualification. The hospital must name the people who are allowed to approve.

## Rule: steps

1. **Write.** Name the clinical source with its edition.
2. **Test.** At least one scenario that must alert and one that must stay silent; at a limit also the limit value itself. For medicines include brand names as they are written in the hospital's list.
3. **Review** by a second doctor: Is the source right and current? Does it apply to these patients (age, pregnancy, renal function are **not** looked at by the program)? Is the severity right? *Critical* stops the order until a reason is given; too many critical alerts lead to alert fatigue.
4. **Approve** for the authority that decided, with minute or date, effective date and review date.
5. **Watch** the alerts and the reasons for overriding under Clinical Alerts > Answered in the first weeks.
6. **Review** at the date shown. Write a new version even when nothing changes, so that the new review date is recorded.

## Reference edition: steps

1. Check the licence: use in a clinical system, number of sites, country.
2. Import. Compare the number of medicines and statements with the supplier's.
3. A second person looks up at least 20 medicines the hospital uses often and compares ingredients, interactions and contraindications with the supplier's own product.
4. Approve, with what was checked.
5. A pharmacist links the medicines. Look at the count on the Medicine Reference page: what is not linked is not checked.
6. Put in use. If there is a problem, put the edition before it back in use.

## Record of approval

The program stores for each decision: who, when, authority, note, tests with input and result, dates. Print the rule's page for the committee's file.

| Content | Source | Reviewer (name, registration) | Authority and date | Result |
|---|---|---|---|---|
| Triage categories (starting values) | | | | open |
| Medicine reference | | | | open |
| Hospital rules | | | | open |
| Content of specialist forms | | | | open |
