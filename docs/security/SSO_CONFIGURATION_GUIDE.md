# Setting up single sign-on

For a SuperAdmin and the person who manages the identity provider. MedyxHMS must be reached over https.

## 1. At the identity provider

Register a **web application** (confidential client) with the authorization code flow.

| Field | Value |
|---|---|
| Redirect address | `https://<your address>/signin-sso` |
| Address after signing out | `https://<your address>/signout-sso` |
| Scopes | `openid`, `profile`, `email` |
| Groups | Add the groups of the person to the ID token, if they should propose a role |

Note the issuer address, the client ID and the client secret.

| Provider | Issuer address |
|---|---|
| Microsoft Entra ID | `https://login.microsoftonline.com/<tenant id>/v2.0` (one tenant, not `common`) |
| AD FS | `https://<server>/adfs` |
| Keycloak | `https://<server>/realms/<realm>` |
| Okta | `https://<domain>.okta.com` or the address of its authorization server |

These addresses follow the usual form of each product and were not tried against a real one. Entra ID sends the ID of a group, not its name.

## 2. In MedyxHMS

1. Open **Setup / Settings > Connections > Single sign-on**.
2. Enter the name for the button, the issuer address, the client ID and the client secret.
3. Optional: enter one line per group, `group = role`. Possible roles: Doctor, Nurse, Pharmacist, Accountant, Receptionist, LabTechnician, Radiologist, Staff.
4. Save, then click **Test the connection**.
5. Tick **Single sign-on is on** and save again. The change works at once, without a restart.

## 3. Try it before telling everybody

- [ ] A person with an account connects it with the password and then signs in with the button alone
- [ ] A person without an account asks for one, and an administrator approves it
- [ ] An account switched off in MedyxHMS cannot sign in
- [ ] Two-step sign-in is still asked for
- [ ] Signing out ends the session at the provider if wanted

Keep at least one SuperAdmin with a password and two-step sign-in, so that you can get in when the provider is down.

## Problems

| Message | What to check |
|---|---|
| The sign-in cannot be reached at the moment | Issuer address, firewall, DNS. Use the password meanwhile |
| The sign-in did not work | Redirect address, client secret, time of the server. The reason is in the program log |
| The account is connected with another MedyxHMS account | An administrator disconnects it on the settings page |

When the client secret expires, enter the new one on the same page.
