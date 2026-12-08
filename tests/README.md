# Cypress setup guide

## Prerequisites

- Node.js 22 and npm.
- The application running locally or in a test environment, with suitable DfE Sign-in test credentials.

## Setup

From the `tests` directory, install the project's dependencies:

```sh
npm ci
```

Set `CYPRESS_BASE_URL` to the URL of the application under test, and set `CYPRESS_DFE_ADMIN_EMAIL_ADDRESS` and `CYPRESS_DFE_ADMIN_PASSWORD` to the test account credentials. Do not commit credentials.

## Running tests

From the `tests` directory, start the interactive Cypress runner:

```sh
npx cypress open
```

Select **E2E Testing** and run the tests using Electron. To run the admin tests headlessly:

```sh
npm cypress run
```

## Cypress testing standards

1. Do not commit environment variables or credentials to the repository.
2. Make test file names clearly express the areas being tested.
3. Name each test clearly so that anyone viewing or running it can understand what is being tested.
4. Prefer built-in Cypress features over unnecessary helper functions. When a helper is needed, name it clearly to explain its purpose.
