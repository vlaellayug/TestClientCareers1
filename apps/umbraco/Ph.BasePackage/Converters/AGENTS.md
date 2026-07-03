# AGENTS.md

## Purpose

This folder contains Property Value converters for custom Umbraco property editors.

## Info

A Property Value Converter converts a property editor's database-stored value to another type. The converted value can be accessed from MVC Razor or any other Published Content API.

For example the standard Umbraco Core "Content Picker" stores a nodeId as String type. However if you implement a converter it could return an IPublishedContent object.

Published property values have four "Values":

`Source` - The raw data stored in the database, this is generally a String

`Intermediate` - An object of a type that is appropriate to the property, for example a nodeId should be an Int or a collection of nodeIds would be an integer array, Int[]

`Object` - The object to be used when accessing the property using a Published Content API, for example UmbracoHelper's GetPropertyValue<T> method

`XPath` - The object to be used when the property is accessed by XPath; This should generally be a String or an XPathNodeIterator

## Docs

https://docs.umbraco.com/umbraco-cms/13.latest/extending/property-editors/property-value-converters