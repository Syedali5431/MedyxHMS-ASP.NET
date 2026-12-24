# Single sign-on: how it is built

Staff can sign in with the account of their organisation. MedyxHMS uses **OpenID Connect** (authorization code flow with PKCE). It is off until a SuperAdmin sets it up. Set-up: [SSO_CONFIGURATION_GUIDE.md](SSO_CONFIGURATION_GUIDE.md). Tests: [SSO_TEST_REPORT.md](../testing/SSO_TEST_REPORT.md).

## Why OpenID Connect

| Way | Decision | Reason |
|---|---|---|
| OpenID Connect | Built | Maintained by Microsoft as part of ASP.NET Core; understood by Entra ID, AD FS 2016 and later, Keycloak, Okta and others |
| Active Directory (LDAP or Windows sign-in) | Not built directly | MedyxHMS would handle domain passwords itself, and it only works inside the network. AD FS or Entra ID connects an Active Directory through OpenID Connect |
| SAML 2.0 | Not built | ASP.NET Core has no SAML support; it needs another library and XML signatures. A provider that speaks only SAML can be placed behind Keycloak or AD FS |

## Steps of a sign-in

1. The person clicks the button on the sign-in page. MedyxHMS first checks that the provider answers; if not, it says so and the password still works.
2. The browser goes to the provider and comes back with a code. The **server** exchanges the code for a signed token.
3. The program checks signature, issuer, audience, nonce and time. Tokens without a signature are refused.
4. The account is found by **issuer and subject** (stored as a fingerprint in `AspNetUserLogins`). E-mail and name are shown but never used to find an account, because they can be changed.
5. The usual rules follow: approved, active, not locked, two-step sign-in, licence, hospital access.

## Connecting an account

| Situation | What happens |
|---|---|
| Person has a MedyxHMS account | Enters its password once to connect it, or connects it under **My Profile** while signed in |
| Person has no account | May ask for one, if allowed. An administrator approves it |
| Same organisation account for two people | Refused |
| Provider address changes | The old client secret is deleted |

## Rights

- Roles are given in MedyxHMS only. A group of the provider **proposes** a role for a new account; an administrator decides.
- A group can never propose Admin or SuperAdmin. Such a line is refused when saving, and again when used.
- A changed role at the provider changes nothing here. Somebody who leaves must be switched off in MedyxHMS too.

## Protection

| Danger | Measure |
|---|---|
| Stolen code | PKCE, client secret, code used once by the library |
| Forged or repeated answer | State, nonce and correlation cookie |
| Redirect to a foreign site | Only addresses inside the program |
| Taking over an account with the same e-mail | E-mail is never used as proof |
| Secret readable in the database | Encrypted; never shown again |
| Signing out only here | Offers to end the session at the provider too |

Connecting, disconnecting and signing in are in the audit log.

## Limits

- One provider per installation.
- Staff website only; the mobile app and patients use their MedyxHMS password.
- Accounts are not created, changed or closed automatically (no SCIM).
- Not tested with a real provider.
