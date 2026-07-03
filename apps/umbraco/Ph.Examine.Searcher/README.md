# Ph.Examine.Searcher

This is a search engine based on top of Examine (which, in turn, is built on Lucene .NET). It can be used to search for content
in Examine indexes - primarily the External Index (`/App_Data/TEMP/ExamineIndexes/External/`).

It has been built to be simple to use so that you can just pass in a search query string and it "works", including for multilingual content. There is no need to create complex boolean queries.

A quick example:

```csharp
var fieldsToSearch = new List<SearchField>()
{
    new SearchField(PhConstants.Content.NodeName, 20, 0.6f),
    new SearchField(PhConstants.Content.Heading, 10, 0.6f),
    new SearchField(PhConstants.Content.Heading, 10, 0.6f, invariant: true),
    new SearchField(PhConstants.Content.MetaKeywords, 3, 0.7f),
    new SearchField(PhConstants.Content.MetaDescription, 2, 0.9f),
    new SearchField(PhConstants.Content.ContentBlocks, 1, 0.9F),
    new SearchField(PhConstants.Content.BodyText, 1, 0.9f)
};

this.ExamineSearcher.StartNodeId = startNode;

model.SearchResponse = this.ExamineSearcher.Search("your search term", fieldsToSearch, PhConstants.Search.ExternalIndex, "en-GB");
```

You pass in a search query; the fields you want to search; the name of the index you want to search and the culture you want to search within.

When creating a SearchField you can specify:

* The name of the field (this is the property alias in Umbraco)
* A weighting - the higher the value, the more weight this field has
* A "fuzzy" quotient - a value between 0 and 1 (exclusive) to set the required similarity between the query term and the matching terms. The higher the value, the more similar the terms should be. So to make it more "fuzzy" use a *lower* number.
* Invariant - a boolean flag that means it searches the field invariantly (so without culture)

See the `SiteSearchController` for an example of it in action.

## Further Reading

* https://our.umbraco.com/Documentation/Reference/Searching/Examine/
* https://shazwazza.github.io/Examine/
* https://lucenenet.apache.org/

