(function () {
    'use strict';
    angular.module('umbraco.resources').factory('phActivityResources', function ($http, umbRequestHelper) {

        const baseApiUrl = "/Umbraco/backoffice/phactivity/ActivityApi/";

        return {
            getActivity: function (userId, maxItems) {
                return umbRequestHelper.resourcePromise(
                    $http.get(baseApiUrl + "GetLogActivity?userId=" + userId + "&maxItems=" + maxItems));
            }
        };
    });
})();