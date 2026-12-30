# Deployment Instructions

This document contains instructions for setting up automated NuGet publishing for the Grula Pricing Intelligence Platform SDK.

## Prerequisites

1. **NuGet Account**: You need a NuGet.org account
2. **Trusted Publishing policy**: NuGet.org must trust this repository's workflow (no API key is stored)
3. **GitHub Repository**: The code should be pushed to the GitHub repository

## Setup Instructions

### 1. Create the Trusted Publishing Policy

The workflow signs in to NuGet.org with its GitHub OIDC token and gets an API key that is valid for 1 hour.

1. Sign in to [NuGet.org](https://www.nuget.org/) as `dawid.dworak.grula`
2. Click your username and choose "Trusted Publishing"
3. Add a policy with these values:
   - **Package Owner**: `dawid.dworak.grula`
   - **Repository Owner**: `The-Grula`
   - **Repository**: `pricing-intelligence-platform-sdk-dotnet`
   - **Workflow File**: `nuget.yml` (file name only)
   - **Environment**: leave empty

### 2. Keep the Workflow and the Policy in Step

- The `user` input of the `NuGet/login` step in `.github/workflows/nuget.yml` is the NuGet.org profile name (not the email address) of the person who created the policy
- Update the policy if the repository or the workflow file is renamed

### 3. Publishing Process

#### Automatic Publishing (Recommended)

1. **Create a Git Tag**: 
   ```bash
   git tag v1.0.0
   git push origin v1.0.0
   ```

2. **GitHub Actions will automatically**:
   - Build the project
   - Create NuGet packages
   - Publish to NuGet.org

#### Manual Publishing

You can also trigger the workflow manually:

1. Go to GitHub repository → Actions
2. Select "Build & Publish" workflow
3. Click "Run workflow"
4. Choose the branch and click "Run workflow"

### 4. Version Management

- **Release versions**: Use tags like `v1.0.0`, `v1.1.0`, `v2.0.0`
- **Preview versions**: Manual workflow runs create `0.1.0-preview` packages
- **Version format**: Follow semantic versioning (SemVer)

### 5. Updating the API File

The client is generated from `src/Grula.PricingIntelligencePlatform.Sdk/OpenAPIs/swagger.json`, a copy of `https://api.grula.net/openapi/v1.json`. After downloading a new copy:

- Change the address under `servers` to `https`
- Change the type of `priceChangeLimitPercent` (in two places) from `["number", "string"]` to `"number"`, and remove its `pattern`. Otherwise the generated code doesn't compile
- Do the same for every other number that has a `default`, such as `quantity` in `CreatePriceTestRequest`
- Give the 200 responses of `/api/v1/price-tests/export` and `/api/v1/rebates/agreements/{id}/periods/{periodFrom}/purchases` the content `text/csv` with a schema of type `string` and format `binary`. The API leaves it out, and the methods would not return the file
- Remove the header parameter `X-Price-Copy` from `POST /api/v1/prices`. It would become the first argument of `GetPricesByPriceDriversAsync` and break every call
- Build, and compare the generated types with the last version. A renamed or removed type breaks the code of whoever uses it

### 6. Verification

After publishing:

1. Check the GitHub Actions workflow completed successfully
2. Verify the package appears on [NuGet.org](https://www.nuget.org/packages/Grula.PricingIntelligencePlatform.Sdk/)
3. Test installation: `dotnet add package Grula.PricingIntelligencePlatform.Sdk`

## Troubleshooting

### Common Issues

1. **Build Failures**:
   - Check that the OpenAPI endpoint is accessible
   - Verify all dependencies are correctly referenced

2. **Publishing Failures**:
   - If "Log in to NuGet" fails, check that the Trusted Publishing policy is active and matches the repository and workflow file name
   - Check that the job still has the `id-token: write` permission
   - If the push returns 403, check that the policy owner owns the package
   - Ensure package version doesn't already exist

3. **Version Conflicts**:
   - Each version can only be published once
   - Use different version numbers for different releases

### Workflow Status

Monitor the workflow status at:
`https://github.com/The-Grula/pricing-intelligence-platform-sdk-dotnet/actions`

## Local Development

### Building Locally

```bash
dotnet restore src/PricingIntelligencePlatform.sln
dotnet build src/PricingIntelligencePlatform.sln --configuration Release
```

### Creating Local Package

```bash
dotnet pack src/PricingIntelligencePlatform.Sdk/PricingIntelligencePlatform.Sdk.csproj --configuration Release --output ./nupkg
```

### Testing Local Package

```bash
dotnet new nugetconfig
dotnet nuget add source ./nupkg --name local
dotnet add package Grula.PricingIntelligencePlatform.Sdk --source local
```

## Package Information

- **Package ID**: `Grula.PricingIntelligencePlatform.Sdk`
- **Target Framework**: .NET 8.0
- **License**: MIT
- **Repository**: https://github.com/The-Grula/pricing-intelligence-platform-sdk-dotnet
- **API Documentation**: https://api.grula.net

## Support

For deployment issues:
1. Check GitHub Actions logs
2. Review NuGet.org package status
3. Create an issue in the GitHub repository
