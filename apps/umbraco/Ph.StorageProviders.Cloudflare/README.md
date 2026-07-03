# StorageProviders.Cloudflare

This is an *optional* extension project that adds support for using **Cloudflare R2** as a media storage provider in Umbraco CMS.

It also includes a custom image URL generator that rewrites Umbraco image URLs to use Cloudflare’s [Image Optimization via URL](https://developers.cloudflare.com/images/transform-images/transform-via-url/) API.

---

## ✅ Overview

This package includes:

- A **Cloudflare Storage Provider** for storing and retrieving media from Cloudflare R2.
- A custom **image URL generator** that transforms Umbraco media URLs into `/cdn-cgi/image/...` URLs for optimized delivery via Cloudflare.
- A custom **media URL provider** that plugs into Umbraco’s media pipeline to automatically rewrite URLs to include your CDN domain.

---

## ⚙️ Configuration

### `appsettings.json`

You’ll need to configure the Cloudflare storage connection in your `appsettings.json`:

```json
"PhCreative":{
    "StorageProviders": {
      "Cloudflare": {
        "Media": {
          "BucketName": "your-bucket-name",
          "Region": "",
          "ServiceURL": "https://<your-account-id>.r2.cloudflarestorage.com",
          "AccessKey": "your-access-key",
          "SecretKey": "your-secret-key",
          "CdnUrl": "https://your-cdn-url.com"
        }
      }
    }
}
```

### 📦 Code Configuration

In your `Program.cs` add `.AddS3MediaFileSystemWithImageSharpCache()`:

```csharp
 builder.CreateUmbracoBuilder()
    .AddBackOffice()
    .AddWebsite()
    .AddDeliveryApi()
    .AddComposers()
    .AddS3MediaFileSystemWithImageSharpCache() <-
```

---
