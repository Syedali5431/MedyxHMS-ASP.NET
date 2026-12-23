# Test report: payments and insurance files

Date: 24 December 2026. Test copy with synthetic records, local simulator instead of a payment provider.

| Suite | Result |
|---|---|
| `tests/browser/payments.js` | 21 passed, 0 failed |
| `tests/browser/claims.js` | 10 passed, 0 failed |
| Unit tests (whole project, incl. `PaymentGatewayTests`, `ClaimExchangeTests`) | 290 passed, 0 failed |

| Required case | Covered by |
|---|---|
| Success, receipt, history | portal payment, counter payment |
| Failure, cancel | declined payment; cancelled payment continued as the same attempt |
| Duplicate callback | five messages and five returns at once: one booking |
| Invalid signature | wrong, missing, changed and old signatures; forged return; oversized message |
| Interruption | browser never returns; no message at all; provider down |
| Unauthorised | another patient's bill and payment; nurse and patient on the office page |
| Reconciliation | statement comparison; wrong amount; wrong currency; paid at the counter meanwhile; refund recorded once |
| Claims | layout, checks, file, acknowledgement, answer, duplicate answer, rejection, resubmission, settlement on the bill once |

## Defects found and fixed

| Defect | Fix |
|---|---|
| Payment scripts of providers were blocked by the security policy, and no button led to the payment page | Payment on the provider's page, with links from the bill |
| Patient names were written into payment forms without encoding | Values are encoded by the page |
| The currency was not compared, and a Billplz payment could be applied to any bill in the address | Reference, currency and amount must match the stored attempt |
| Order numbers could repeat (Midtrans, Pesapal, Flutterwave) | Own reference for each attempt |
| A payment for a missing bill was booked without a bill | Refused and rolled back |
| A new claim could be posted as already settled, or with another patient's bill | New claims start as Pending; bill and amount are checked |
| Size limits of public addresses did not apply to JSON messages | The content check runs after routing, which applies the limit |

## Not tested

- **No real provider or provider sandbox was used.** The hospital's merchant accounts are needed. Provider answers in the tests follow the public descriptions.
- Only Stripe (simulated) and PayU (simulated form) were run through the browser. The others have unit tests of their answers and signatures; CCAvenue, iPay Africa and JazzCash were not checked beyond that.
- No insurer's real format or test access was available.
