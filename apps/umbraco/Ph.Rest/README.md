# Ph.Rest

This is a simple REST client for making strongly-typed HTTP requests with JSON payloads.

## Initialisation

You will normally inherit from the `RestClientBase` and then pass in or inject the required parameters in the constructor:

For example, for Pinpoint API we do this:

```csharp
public class PinpointRestClient : RestClientBase
{
    public PinpointRestClient(ILogger logger, PinpointRestConfig config, PinpointTokenService tokenService) 
        : base(logger, config, tokenService)
    {
    }
}
```

We pass in (inject) the Umbraco logger, the configuration (see below) and a token service (see Authentication):

## Configuration

You will need to create a class that implements the `IRestConfig` interface. This expects two parameters to be set:

`string ServiceName { get; }`

The "friendly" name of the service being requested, used for logging

`Uri ApiBaseUri { get; }`

The base URL of the API being called. This is appended to all relative requests.

## Retry Policy

We have implemented the [Polly Library](https://github.com/App-vNext/Polly) to allow HTTP Clients to "retry" a request when certain conditions arise e.g. a failed HTTP Status code is returned.

The `HttpPolicies` class contains some of the standard policies we utilise, but you can create your own. Policies are registered when a REST client implementatation is registered (as a typed HTTP client) in a composer. For example here is how we register the Greenhouse client:

```csharp
builder.Services.AddHttpClient<JobBoardRestClient>()
    .SetHandlerLifetime(TimeSpan.FromMinutes(5))
    .AddPolicyHandler(HttpPolicies.DefaultRetryPolicy())
    .ConfigurePrimaryHttpMessageHandler(messageHandler => HttpPolicies.AddClientHandlerWithCompression());
```

For more info read the [Polly Docs](https://github.com/App-vNext/Polly/wiki/Retry) or this article from [Microsoft](https://docs.microsoft.com/en-us/dotnet/architecture/microservices/implement-resilient-applications/implement-http-call-retries-exponential-backoff-polly).

## Example

The following example makes a GET request to the API endpoint `/locations/` and passes in the query string parameters defined in the
dictionary:

```csharp
var qs = new Dictionary<string, StringValues>()
{
    { "total", "count" },
    { "pageSize", "50" }
};

await this.restClient.Get<Locations>("locations", qs);
```

It returns a `ResponseWrapper<T>` object that contains the model you requested and metadata around the request.

Note this uses `StringValues` for the values - see https://andrewlock.net/a-brief-look-at-stringvalues/ for more info.

### Handling API Errors

As well as passing a type to deserialise a valid response, you can also optionally pass in a model for any error response that may be returned by the endpoint.

For example, this request expects a valid response to return a type of `CustomFieldsResponse` and an error response to return a type of `ErrorModel`:

```csharp
var response = await restClient.Get<CustomFieldsResponse, ErrorModel>($"/integrations/123456/custom-fields");
```

You can then check the error like this:

```csharp
if (response.HasErrorModel)
{
    var error = response.ErrorModel;
}
```

### Unknown Types

If you don't know the type of your response then you can always just send an `object` or `JsonElement` as the type and this will then contain the JSON. For example:

```csharp
var response = await testRestClient.Post<object>("200", "hello");
```

In this example, the `response.Model` is a `JsonElement` that contains whatever JSON the service returns.

### Getting Raw JSON

Sometimes you want the raw JSON string as well as the deserialised model. In these cases you can use the overload:

```csharp
var response = await testRestClient.Post<object>("200", "hello", includeJson: true);
```

You can then access that JSON string like this:

```csharp
string json = response.Json;
```

### Posting Raw JSON

You have various options:

One is to create a `JsonElement` and send that as the model eg.

```csharp
string rawJson = "{\"report\": {\"Id\": \"aaakkj98898983\"}}";
var model = JsonNode.Parse(rawJson)!;
var response = await restClient.Post<object>("/anything", model);
```

Another is to use the basic Send method where you can set the HTTP method and pass raw JSON as a string:

```csharp
string rawJson = "{\"report\": {\"Id\": \"aaakkj98898983\"}}";
var response = await restClient.SendJson<object>(HttpMethod.Put, "/anything", rawJson);
```

### Changing JSON Serialisation

You can optionally set a property on the rest client to control how JSON is serialised. An example is shown below of changing the serialisation to be indented:

```csharp
JsonSerializerOptions options = new()
{
    WriteIndented = true
};

restClient.JsonSerializerOptions = options;
```

Set this *before* making your request. (If you are reusing options then make them static rather than creating a new instance each time).

If you want to do this for all requests from a derived rest client then you can set this in the constructor. Here's a full example of setting the serializer so it ignores null properties:

```csharp
public class GemRestClient : RestClientBase
{
    private static readonly JsonSerializerOptions GemSerialisationOptions = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull // Ignore null values
    };

    public GemRestClient(HttpClient httpClient, ILogger<RestClientBase> logger, IOptions<GemConfig> configOptions, GemApiKeyTokenService tokenService)
        : base(httpClient, logger, configOptions, tokenService)
    {
        this.JsonSerializerOptions = GemSerialisationOptions;
    }
}
```

See https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/configure-options for what the options are.

## Authentication

For services that require authentication then you add implement the `ITokenService` to create a service that adds the authorisation to the headers.

The token service implements two methods:

The first retrives an access token / API key with the option to use an HTTP client:

```csharp
public Task<IAccessToken> GetAuthToken(HttpClient client)
{
}
```

The second method give you access to the HTTP headers collection and allows you to add your "token" to the header:

```csharp
public void AddTokenToHeader(HttpRequestHeaders headers, IAccessToken token)
{
}
```

For services that don't require authentication you can add the `EmptyTokenService` when constructing the client.

## Adding Additional Headers

You can always access the underlying `HttpClient` via the `Client` property on the `IRestClient`. 

For example, to add an additional authorisation header you could do this:

```csharp
restClient.Client.DefaultRequestHeaders.Authorization = 
    new System.Net.Http.Headers.AuthenticationHeaderValue("bearer", "xxxxxxxxxxxx");
```
