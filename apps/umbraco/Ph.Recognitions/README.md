# Ph.Recognitions

This is an *optional* project for including Recognitions functionality within the careers site.

## Overview

The system has the option to include a Recognitions feature. This exposes a public POST endpoint to create recognition entries and a GET endpoint that requires an API Key to fetch all visible recognitions.
A dashboard is configured within Umbraco to update the message, visibility and approval of recognition items.

## Configuration

In `appSettings.json` you'll need to ensure that within the `Features` section that `Recognitions` is `true` and the project is configured.

```json
 "PhCreative": {
    "Features": {
      "Recognitions": true
    }
```

The `CorsAllowedDomains` is used if the API will be consumed from client side code. 
The `ApiKey` is strictly used for backend request only. It's added in a request header called `X-Api-Key`.

```json
 "PhCreative": {
    "Recognitions": {
      "CorsAllowedDomains": [ "http://test.localhost" ],
      "ApiKey": "9bb25d9b-dd40-4a18-bda3-2dfee2f3fdbd"     
    }
```

### Umbraco Configuration

In Umbraco you will need to ensure the `Recognitions` section is enabled for `Administrator` or `Editor` user group.