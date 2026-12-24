# Payments: verification

24 December 2026, test copy, **simulated provider**. No real provider, no sandbox of a provider and no real card was used. How it works: [PATIENT_PORTAL_PAYMENTS.md](PATIENT_PORTAL_PAYMENTS.md). Earlier test details: [PAYMENT_TEST_REPORT.md](../testing/PAYMENT_TEST_REPORT.md).

| Suite | Result |
|---|---|
| `payments.js` | 21 passed, 0 failed |
| `workflows.js` (payments at the desk, two cashiers at once) | 24 passed, 0 failed |
| `figures.js` (payments against bills, reports against the database) | 18 passed, 0 failed |
| `MoneyRulesTests`, `PaymentGatewayTests` | part of the unit tests, 397 passed, 0 failed |

| Required check | Result |
|---|---|
| Paid, failed, cancelled, expired | Passed |
| Same confirmation several times, also at once | Booked once |
| Forged confirmation, wrong signature, wrong amount or currency | Not booked |
| Browser never returns, provider down | Payment found by the regular check |
| Refund | Recorded once, never more than was paid. The money is sent back at the provider |
| More than is owed | Refused |
| Card details in the program | None; no field for them |

## Faults found and fixed in 2.2

| Fault | Effect | Repair |
|---|---|---|
| The bill of a hospital stay ignored charges added by hand and showed a part-paid bill as unpaid | Wrong total, possible double request | Total is the sum of the lines; state follows the payments |
| The bill of admission 1 could be taken for that of admission 12 | Charges on the wrong bill | Exact match |
| Failed payments would have counted in the report of transactions | Too much income shown | Only successful payments count |
| A salary could be negative or marked as paid twice | Wrong payroll | Refused |

One bill in the old test data is paid above its total. It comes from a version before 2.1; the present program refuses this. Look for such bills in your own data with the report of outstanding amounts.

## Per provider

| Provider | State |
|---|---|
| Stripe, PayU | Whole way in the browser with the simulator |
| PayPal, Razorpay, Paystack, Midtrans, Pesapal, Flutterwave, Billplz, SSLCommerz | Unit tests of answers and signatures |
| CCAvenue, iPay Africa, JazzCash | Signature only |
| Paytm, Instamojo, Walkingm, Easypaisa | Recorded by hand |

## Before real money

Merchant account, all cases above in the provider's sandbox, one small real payment and refund, comparison with the statement. State: **blocked**, needs the account of the hospital.
