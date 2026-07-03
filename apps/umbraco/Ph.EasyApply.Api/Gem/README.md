# Gem CRM API Integration

## Overview

When we have a multi-step application form it is possible to also send the candidate details to a CRM system - in this case Gem (whom we have a partnership with).

When enabled the process is as follows:

1. The candidate uploads their CV.
1. We switch to the Candidate Personal details form step.
1. They consent by ticking the relevant checkbox.
1. When they click "Next" we send the candidate details to Gem.
1. In the next "Social Links" step we send the candidate's social links to Gem when they click "Next", if populated.

This happens even if the candidate doesn't complete the application form. The candidate details are sent to Gem as soon as they consent and click "Next". This creates the candidate in Gem [via the API](https://api.gem.com/v0/reference#tag/Candidates/paths/~1v0~1candidates/post).

## Gem Configuration

You will need a Gem API key and a Gem API secret. You can get these from your Gem account.

These are then added to `appSettings` along with the API endpoint and details of a user who owns the creation of the candidates in Gem.

### Example Configuration

This sets the configuration so that all new candidates are created by the Gem user with the ID `abcdefghijklmn1234`:

```json
 "PhCreative": {
    "Gem": {
      "ApiBaseUri": "https://api.gem.com/v0/",
      "ApiKey": "xxxxxxxxxxxxxxxxxxxxxxxxx",
      "ApiSecret": "xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
      "ApiUserId": "abcdefghijklmn1234",
      "ApiUserEmail": null
    }
  }
  ```
**Note:** The user Id *must* match a user in Gem. 

Alternatively, if you don't know the User Id you can use their email. This sets the configuration so that all new candidates are created by the Gem user with the email `name@domain.com`:

```json
 "PhCreative": {
    "Gem": {
      "ApiBaseUri": "https://api.gem.com/v0/",
      "ApiKey": "xxxxxxxxxxxxxxxxxxxxxxxxx",
      "ApiSecret": "xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
      "ApiUserId": null,
      "ApiUserEmail": "name@domain.com"
    }
  }
  ```
  **Note:** The email address *must* match a user in Gem. 

  You can retrieve all users from Gem using the API endpoint: https://api.gem.com/v0/users

  ## Enabling

Gem integration is NOT enabled by default. To enable it you need to set `CrmCandidateCreation` to `true` in `Features` in `appSettings.json` *and* also have set the Gem credentials (as above):

```json
    "Features": {
      "CrmCandidateCreation": true
    }
```
## Gem API

The GEM API is a RESTful API and is still in beta. The API is documented here: https://api.gem.com/v0/reference

Note that some of the documentation is incorrect. You need to supply both an API key and an API secret to authenticate:

* `X-API-Key` - this is the header name for the API key. This is the same as the `ApiKey` in the configuration above.

* `X-Application-Secret` - this is the header name for the API secret. This is the same as the `ApiSecret` in the configuration above.

If a field should not be submitted, then don't include it. Even if they say they except null values, it doesn't alwats work. For example, if you don't have a phone number, don't include it in the request. If you do include it as `null`, it may throw an error.

## Candidate Creation

As noted, when creating a candidate, you need to supply the Gem user id of the user who is creating the candidate. This is done by setting the `ApiUserId` or `ApiUserEmail` in the configuration above.

Example JSON body:

```json
{
    "created_by": "abcdefghijklm1234",
    "custom_fields": [],
    "autofill": false,
    "first_name": "John",
    "last_name": "Doe",
    "emails": [
        {
            "email_address": "john.doe@example.com",
            "is_primary": true
        }
    ],
    "phone_number": "07712345678",
    "company": "Doe \u0026 Sons Ltd"
}
```

### De-duplication

The API appears to de-duplicate candidates based on the email address (and maybe other parameters?).

## Code

It is implemented from the `ICandidateCrmService` interface. This defines a method to send the candidate data to the CRM and get the configuration. This could then be adapted to send to other CRMs in the future.
