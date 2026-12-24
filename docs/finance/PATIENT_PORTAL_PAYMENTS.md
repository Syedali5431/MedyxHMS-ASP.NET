# Online payments

Patients pay open bills in the portal (**Bills > Pay**), staff start a payment from a bill (**Pay online**). The person always pays on the page of the payment provider. Medyx HMS never sees or stores card details.

## How a payment is confirmed

1. A `PaymentOrder` is made with its own reference, the amount and the currency. An open attempt younger than 30 minutes is continued instead of starting a second one.
2. The browser goes to the provider.
3. The browser's return, the provider's server message and a check every minute all do the same thing: **the server asks the provider** what happened. What the browser says is never used.
4. Only a paid answer with the same reference, currency and amount is booked, and only once. Anything else that was paid (other amount, other currency, bill already paid or cancelled) gets the status *Needs review* and the office is told. The office decides: put it on the bill, or note that it was refunded.

| Status | Meaning |
|---|---|
| Started | Waiting for the provider |
| Paid | Confirmed and on the bill |
| Failed / Expired | Not paid |
| Needs review | Money was received, but it does not fit the bill |

## Providers

| Group | Providers | Use |
|---|---|---|
| Server asks the provider | PayPal, Stripe, Razorpay, Paystack, Midtrans, Pesapal, Flutterwave, Billplz, SSLCommerz | Portal and counter |
| Signed return only | PayU, CCAvenue, iPay Africa, JazzCash | Counter only |
| Recorded by hand | Paytm, Instamojo, Walkingm, Easypaisa | The office checks at the provider |

Set up under **Billing > Payment gateways**: keys, currency, webhook secrets (Stripe, Razorpay, Flutterwave). Secrets are encrypted in the database and never shown again.

Address for server messages: `https://<your address>/Billing/GatewayCallback?gateway=<provider>`. It needs a public https address. Without it payments still work: the check every minute finds them. Messages with a wrong signature are answered with 400 and messages above 256 KB with 413.

## Office page

**Billing > Online Payments** (Administrator, Accountant): all attempts, payments to review, *Ask the provider*, recording a refund, and comparing with the provider's statement (CSV) to find payments that are missing on either side. Every action is in the audit log.

**Refunds are made at the provider.** Medyx HMS records them on the bill and never moves money.

## Before going live

- Open a merchant account and test in the provider's own sandbox. This has **not** been done: see [the test report](../testing/PAYMENT_TEST_REPORT.md).
- Make one small real payment and one refund and compare them with the statement.
- `Payments:Simulator` is for tests. It works only in Development and only with an address on the same computer.
