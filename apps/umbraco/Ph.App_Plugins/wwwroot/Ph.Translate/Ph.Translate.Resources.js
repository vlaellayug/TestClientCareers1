(function () {
    'use strict';

    const translateApiUrl = "/Umbraco/backoffice/PhTranslate/TranslationApi/";

    angular.module('umbraco.resources').factory('phTranslateResources', function ($http, umbRequestHelper) {
        return {
            translateAllDictionary: function (fromCulture, overwrite) {
                return umbRequestHelper.resourcePromise(
                    $http({
                        method: 'POST',
                        url: translateApiUrl + "TranslateAll?fromCulture=" + fromCulture + "&overwrite=" + overwrite
                    })
                );
            },
            checkConfiguration: function () {
                return umbRequestHelper.resourcePromise(
                    $http.get(translateApiUrl + "CheckConfiguration")
                );
            },
            getLanguages: function () {
                return umbRequestHelper.resourcePromise(
                    $http.get(translateApiUrl + "GetLanguages")
                );
            },
            previewImport: function (request) {
                return postCsv("PreviewImport", request);
            },
            runImport: function (request) {
                return postCsv("RunImport", request);
            }
        };

        // Posts the CSV as a Base64 JSON payload. This matches the upload pattern used elsewhere
        // in the back office and avoids the multipart/form-data issues with Umbraco's $http config.
        function postCsv(action, request) {
            return umbRequestHelper.resourcePromise(
                $http({
                    method: 'POST',
                    url: translateApiUrl + action,
                    data: JSON.stringify(request),
                    headers: { 'Content-Type': 'application/json' }
                })
            );
        }
    });
})();