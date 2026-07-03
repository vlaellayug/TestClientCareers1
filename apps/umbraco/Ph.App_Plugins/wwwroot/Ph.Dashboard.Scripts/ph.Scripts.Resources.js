(function () {
    'use strict';
    angular.module('umbraco.resources').factory('phScriptsResources', function ($http, umbRequestHelper) {

        const baseApiUrl = "/umbraco/backoffice/phScripts/EmbeddedScriptsApi/";

        return {
            getScripts: function () {
                return umbRequestHelper.resourcePromise(
                    $http.get(baseApiUrl + "GetScripts"));
            }
        };
    });
})();
