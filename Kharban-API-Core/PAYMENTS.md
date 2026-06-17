# Kharban Payments (Tap Payments integration)

This document describes the online payment flow added to **Kharban-WebAPI**.
Tap Payments (https://www.tap.company/sa/en/api) is the gateway named in the
SRS and supports mada, Visa/Mastercard, Apple Pay and KNET — the methods
required for the Saudi market.

## Money flow (per SRS)

1. Customer confirms a booking and must pay the **platform fee** online
   (no cash) before the request is dispatched to providers.
2. After a job, the **work-receipt amount** can be paid online; the job is
   completed automatically once payment is captured.
3. All funds settle to the **admin IBAN**; the admin pays providers weekly
   (handled outside this API — see Manage Payments in the admin panel).
4. If every nearby provider rejects the request within the configured
   window, the platform fee is **refunded** to the customer.

## Endpoints (all under `/api/v1`)

| Route | Auth | Purpose |
|-------|------|---------|
| `createPlatformFeeCharge` | Bearer | Start a Tap charge for the booking platform fee. Returns `chargeId` + `redirectUrl`. |
| `createBookingPayment`    | Bearer | Start a Tap charge for the work-receipt amount. |
| `getPaymentStatus`        | Bearer | Poll the stored status of a charge by `chargeId`. |
| `refundPlatformFee`       | Bearer | Refund a charge (e.g. all providers rejected). |
| `tapWebhook`              | Anonymous (signature-verified) | Tap server-to-server notification. |
| `tapRedirect`             | Anonymous | Browser return URL; deep-links back to the app. |

The app opens `redirectUrl` in a WebView. On completion Tap calls
`tapWebhook` (authoritative, HMAC-verified) and redirects the browser to
`tapRedirect`, which deep-links to `kharban://payment-result`. The app then
calls `getPaymentStatus` to confirm before proceeding.

## Configuration

`appsettings.json` → `TapPayments`:

```json
"TapPayments": {
  "ApiBaseUrl": "https://api.tap.company/v2/",
  "SecretKey": "",
  "PublicKey": "",
  "Currency": "SAR",
  "RedirectBaseUrl": "https://kharban.net:2096/",
  "DefaultPlatformFee": "10"
}
```

**Secrets are never committed.** Provide them at runtime:

```bash
export TAP_SECRET_KEY="sk_live_xxx"   # or sk_test_xxx in sandbox
export TAP_PUBLIC_KEY="pk_live_xxx"
```

`RedirectBaseUrl` must be the public HTTPS base URL of the API so Tap can
reach `tapWebhook` / `tapRedirect`. Register the webhook URL
(`<RedirectBaseUrl>/api/v1/tapWebhook`) in the Tap dashboard.

## Database

Run `Database/Scripts/payment_transaction.sql` once to create the
`payment_transaction` table.

## Notes / follow-ups

- The webhook handler updates `payment_transaction`. Wiring a captured
  platform-fee/booking payment into the existing booking tables
  (`BookingRepository`) is intentionally left as a clearly-scoped next step,
  since it depends on the live booking schema.
- Tap's `hashstring` signature is verified with HMAC-SHA256 keyed by the
  secret API key (see `TapPaymentService.VerifyWebhookSignature`).
