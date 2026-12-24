# Medicine reference: validation

24 December 2026. **State: the program part works. There is no medical content, and nothing is clinically validated.**

## Is a reference installed?

No. The program is delivered without medicine data, interactions or doses, and none were made up. The tests use invented medicines ("Testamycin"). As long as no reference is in use, the prescriber reads "Reference data missing"; the program never says "no interactions".

## What the program guarantees

| Requirement | How | Tested |
|---|---|---|
| Licence is known | Source, edition, licence and country are entered with each import | Yes |
| Two people | Whoever imports cannot approve | Yes |
| No effect before approval | An edition is used only after approval and "put in use" | Yes |
| Way back | The edition before it can be used again | Yes |
| Missing links are visible | Number of the hospital's medicines without a link | Yes |
| Broken files | Refused as a whole | Yes |
| History | Each step with person and time | Yes |

Details of the tests: [CLINICAL_SAFETY_TEST_REPORT.md](../testing/CLINICAL_SAFETY_TEST_REPORT.md).

## What is missing

| Item | Who |
|---|---|
| Licence of a reference for use in a clinical system (in Australia for example MIMS or AMH; the hospital must ask for terms and prices) | Hospital |
| Conversion of the supplier's file into the [import format](MEDICATION_SAFETY_DESIGN.md) | Developer, when the file description is there |
| Comparison of at least 20 common medicines with the supplier's own product | Pharmacist |
| Approval | Second qualified person; see [checklist](CLINICAL_APPROVAL_CHECKLIST.md) |

## What is not checked at all

Dose by kidney function, weight, age or pregnancy, maximum daily dose, and interactions with food. The program does not claim to check them.
