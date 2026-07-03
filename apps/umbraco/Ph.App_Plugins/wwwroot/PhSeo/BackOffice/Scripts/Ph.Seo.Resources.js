(function () {
    'use strict';

    var baseApiUrl = "/Umbraco/backoffice/phseo/";

    angular.module('umbraco.resources').factory('phSeoResources', function ($q, $http, umbRequestHelper) {
        return {
            getContentPages: function (docType) {
                return umbRequestHelper.resourcePromise(
                    $http.get(baseApiUrl + "BulkContentApi/GetContentPages",
                        {
                            params: { docType: docType }
                        })
                );
            },
            getDocTypes: function () {
                return umbRequestHelper.resourcePromise(
                    $http.get(baseApiUrl + "BulkContentApi/GetDocTypes")
                );
            },
            updateContentPages: function (data) {
                return umbRequestHelper.resourcePromise(
                    $http.post(baseApiUrl + "BulkContentApi/UpdateContentPages", JSON.stringify(data))
                );
            },
            getAnalyticsConfig: function () {
                return umbRequestHelper.resourcePromise(
                    $http.get("/Umbraco/backoffice/phanalytics/AnalyticsApi/GetConfig")
                );
            },
        };
    });
})();