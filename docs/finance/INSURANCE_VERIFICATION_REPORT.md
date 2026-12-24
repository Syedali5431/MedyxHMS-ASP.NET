# Insurance claims: verification

24 December 2026, test copy with invented claims. **No insurer was connected and no insurer's file description was available.** How it works: [INSURANCE_INTEGRATION.md](INSURANCE_INTEGRATION.md).

| Suite | Result |
|---|---|
| `claims.js` | 10 passed, 0 failed |
| `operations.js` (claims by hand) | 47 passed, 0 failed |
| `ClaimExchangeTests` | part of the unit tests, 397 passed, 0 failed |

| Required check | Result |
|---|---|
| Incomplete claim | Cannot be sent; the reason is shown |
| Policy not valid on the day, bill of another patient, claim made twice | Refused |
| File made, sent, acknowledged, refused | Passed |
| Answer read twice | Second time refused |
| Line that does not fit | Listed, changes nothing |
| Rejected claim | Goes again only with the correction |
| Settlement | On the bill once |
| Other roles | No access |

No address or format of an insurer was guessed. The layout is set up per insurer from the insurer's own description.

## Acceptance with one insurer

1. Agreement, file description, contact, test access.
2. Set up the layout; the insurer checks a file with ten invented claims.
3. One claim each: paid, part-paid, rejected, corrected.
4. Compare one month with the insurer's statement.

State: **blocked**, needs the agreement of the hospital. National formats (X12, FHIR Claim, eClaims, Medicare Online) are not included.
