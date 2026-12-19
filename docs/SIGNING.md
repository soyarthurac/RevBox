# Signing the Windows agent and installer

Windows SmartScreen warns about a downloaded program that is not Authenticode-signed by a publisher it knows. RevBox's
release workflow (`.github/workflows/release.yml`) can sign `RevBoxAgent.exe` and the installer with **Microsoft
Artifact Signing** (formerly Trusted Signing). It is off until it is set up; without it the release works as before,
unsigned.

## What it needs

- An Azure subscription with an **Artifact Signing** account (the Basic plan is a monthly fee, see
  <https://azure.microsoft.com/pricing/details/artifact-signing/>).
- An identity validation (Public Trust) in that account, and a **certificate profile**. Microsoft decides who can be
  validated (organizations and individuals in a list of countries); check the current list in the Azure portal before
  paying.
- An app registration (service principal) with the **Artifact Signing Certificate Profile Signer** role on the account,
  and a client secret.

## Turning it on

In the repository › **Settings** › **Secrets and variables** › **Actions**:

| Kind | Name | Value |
|---|---|---|
| Variable | `AZURE_SIGNING_ACCOUNT` | the Artifact Signing account name |
| Variable | `AZURE_SIGNING_ENDPOINT` | the account's endpoint, such as `https://eus.codesigning.azure.net/` |
| Variable | `AZURE_SIGNING_PROFILE` | the certificate profile name |
| Secret | `AZURE_TENANT_ID` | the directory (tenant) ID |
| Secret | `AZURE_CLIENT_ID` | the app registration's client ID |
| Secret | `AZURE_CLIENT_SECRET` | its client secret |

The next release signs `RevBoxAgent.exe` before the smoke test, the zip and the checksums, and the setup program after
its install test. SmartScreen's reputation for a new certificate still builds up over the first downloads.

## Other certificates

An OV or EV code-signing certificate from another authority (Certum, SSL.com, Sectigo…) works too, but today's
certificates live on a hardware token or a cloud HSM, so each one needs its own signing step; the Artifact Signing step
can be used as the model.
