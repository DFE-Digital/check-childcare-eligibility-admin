# Check Childcare Eligibility Admin

This repository contains the childcare eligibility admin portal.

## Prerequisites

- .NET 10 SDK to build and run the projects locally.
- .NET 10 runtime on the target Azure App Service.
- Node.js 22 and npm for Cypress.

## Local development setup

Configure the admin application's API and DfE Sign-in settings for your local environment. Use environment variables or local configuration for secrets; do not commit them. The application can also load secrets from Azure Key Vault when `CHILDCARE_ADMIN_KEY_VAULT_NAME` is configured. See the [DfE Sign-in integration guide](docs/DfeSignIn-Integration.md) for authentication configuration.

Run the application with:

```powershell
dotnet run --project .\CheckChildcareEligibility.Admin\CheckChildcareEligibility.Admin.csproj --launch-profile https
```

The HTTPS profile uses `https://localhost:7228`.

## How to run tests

### Unit tests

```powershell
dotnet test .\CheckChildcareEligibility.Admin.Tests\CheckChildcareEligibility.Admin.Tests.csproj
```

### Cypress testing

Cypress end-to-end tests require a running application. See the [Cypress setup guide](tests/README.md) for configuration and testing standards.

## Ways of working

### Releasing code

Submit pull requests to `main` with functioning code. Reviewers check that the automated tests pass and review the changes. Once approved, the author merges the pull request and deletes the branch.

### Secrets

Do not commit active secrets to this repository. If a secret is committed, notify the appropriate DfE contacts and follow DfE incident and remediation processes.
