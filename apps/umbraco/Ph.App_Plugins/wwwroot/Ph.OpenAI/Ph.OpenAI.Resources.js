(function () {
    'use strict';

    angular.module('umbraco.resources').factory('phOpenAIResource', function ($http, umbRequestHelper, contentResource) {

        const baseUrl = "/Umbraco/backoffice/phopenai/OpenAIApi/";

        return {
            generateBlogSuggestions: function (request) {
                return umbRequestHelper.resourcePromise(
                    $http({
                        method: 'POST',
                        url: baseUrl + "GenerateBlogSuggestions",
                        data: JSON.stringify(request),
                        headers: { 'Content-Type': 'application/json' }
                    })
                );
            },
            createBlogSuggestion: function (request) {
                return umbRequestHelper.resourcePromise(
                    $http({
                        method: 'POST',
                        url: baseUrl + "CreateBlogSuggestion",
                        data: JSON.stringify(request),
                        headers: { 'Content-Type': 'application/json' }
                    })
                );
            },
            advise: function (request) {
                return umbRequestHelper.resourcePromise(
                    $http({
                        method: 'POST',
                        url: baseUrl + "Advise",
                        data: JSON.stringify(request),
                        headers: { 'Content-Type': 'application/json' }
                    })
                );
            },
            scoredAdvise: function (request) {
                return umbRequestHelper.resourcePromise(
                    $http({
                        method: 'POST',
                        url: baseUrl + "ScoredAdvise",
                        data: JSON.stringify(request),
                        headers: { 'Content-Type': 'application/json' }
                    })
                );
            },
            generateMetaDescription: function (request) {
                return umbRequestHelper.resourcePromise(
                    $http({
                        method: 'POST',
                        url: baseUrl + "GenerateMetaDescription",
                        data: JSON.stringify(request),
                        headers: { 'Content-Type': 'application/json' }
                    })
                );
            },
            getMonthlyTokenSums: function () {
                return umbRequestHelper.resourcePromise(
                    $http.get(baseUrl + "GetMonthlyTokenSums"));
            },
            getParentData: function (state) {
                if (state.id > 0 && state.parentId > 0) {
                    return contentResource.getById(state.parentId)
                        .then(function (data) {
                            return data;  // Resolve with the fetched data
                        });
                }

                // If no valid state or parentId, return a rejected promise
                return Promise.reject("Invalid state or parentId");
            },
            getPageData: function (state, parentData) {

                let data = {
                    culture: state.variants?.filter(x => x.active)[0]?.language?.culture ?? '',
                    pageTitle: state.variants?.filter(x => x.active)[0]?.name ?? '',
                    alias: state.contentTypeAlias
                }

                try {
                    data.parentAlias = parentData.contentTypeAlias;
                    data.parentTitle = parentData.variants?.filter(x => x?.language?.culture === data.culture)[0]?.name ?? '';
                }
                catch { };

                return data;
            }
        };
    });
})();