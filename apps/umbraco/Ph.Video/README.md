# Ph.Video

Library for parsing video URLs and getting the embed URL that can be used in an iFrame.

## Service

At the heart is the `IVideoParserService` that has one method: `GetVideoDetails(string url)`

This returns a `VideoResult` object that contains details of the video:

**Parser:** The name of the service that is being parsed eg. YouTube

**InputUrl:** The original URL fed into the service

**VideoId:** The ID or key of the video (when found)

**EmbedUrl:** The URL that can be used to embed the video in an iFrame

## Parsers

The service can have multiple parsers. When a URL is passed to the `GetVideoDetails` method then each registered parser in turn is called until one is found that can "handle" the URL. The order parsers are called is determined by the `[OrderBy(int)]` attribute on a derived parser class.

If a parser isn't found for the URL it returns `NULL`.

## Extending

The service is easily extensible. All you need to do is create a class that implements the `IVideoParser` interface. These are automatically discovered when the service is first accessed.

The `IVideoParser` interface looks like this:

```csharp
public interface IVideoParser
{
    public string Name { get; }

    bool IsParserFor(string url);

    VideoResult? GetVideoFrom(string url);
}
```

**Name:** This is the name of the service being parsed eg. YouTube or Vimeo

**IsParserFor:** This method determins whether this instance is a parser for the given URL. It returns true if it is; otherwise false.

**GetVideoFrom:** Once we've established the instance is a parser for a service then this method extracts the details from the URL such as the `VideoId` and `EmbedUrl`.

You can also add the (optional) `[OrderBy(int)]` attribute to your class that determins the order parsers are called (lowest numbered first).

## Controllers

The project contains a `VideoApiController` that is accessible to logged in Umbraco users. It is not public. It has one endpoint `GetVideoFromUrl` that attempts to do just that. This calls the registered `IVideoParserService`.

**Example**: `/Umbraco/backoffice/PhVideo/VideoApi/GetVideoFromUrl?url=https://www.youtube.com/watch?v=dQw4w9WgXcQ`

## Property Editor

The prime purpose of the controller is to be used in conjunction with a custom Umbraco property editor `Ph.VideoUrl` in `Ph.App_Plugins` project.

This property editor calls the controller when a URL is input and, if it has a registered parser for the URL it decodes it and provides a preview.

## Config

You can set the default for privacy mode in `appSettings.config` i.e.

```json
"Video": {
    "PrivacyMode": true
}
```
When this is `true` then it attempts to use any privacy mode the video provider supports. For example, for YouTube it will use the https://www.youtube-nocookie.com/embed/ endpoint (which is totally not compliant with GDPR!).

**Note:** Just setting this doesn't guarantee anything. It depends on the service and even then it doesn't mean it is compliant. 
