(function () {
    'use strict';

    const videoApiUrl = "/Umbraco/backoffice/PhVideo/VideoApi/";

    angular.module('umbraco.resources').factory('phVideoResources', function ($http, umbRequestHelper) {
        return {
            getVideoFromUrl: function (url) {
                return umbRequestHelper.resourcePromise(
                    $http.get(videoApiUrl + "GetVideoFromUrl?url=" + url)
                );
            },
            checkUrlExists: function (url) {
                return umbRequestHelper.resourcePromise(
                    $http.get(videoApiUrl + "UrlExists?url=" + url)
                );
            }
        };
    });
})();