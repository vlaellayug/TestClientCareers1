# Ph.Cognition

This library provides cognition-related services used by the solution for translation and media alt-text generation.

Current responsibilities are:

* Azure AI Translator integration for translating Umbraco content and generated alt text
* Media classification orchestration for uploaded images, including caption generation, translation, and persistence

The project no longer calls Azure AI Vision directly for image captioning. Image caption generation is now delegated to `Ph.OpenAI`, which uses the OpenAI .NET SDK.

External services used by this project are:

* Translator: https://learn.microsoft.com/en-us/azure/ai-services/translator/
* OpenAI image input models via `Ph.OpenAI`: https://platform.openai.com/docs/guides/images-vision
