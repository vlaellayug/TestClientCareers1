(function () {
    'use strict';

    angular.module('umbraco.resources').factory('phSeoAppResource', function ($q, $http, umbRequestHelper) {

        return {
            postSeoData: function (request) {

                return umbRequestHelper.resourcePromise(
                    $http({
                        method: 'POST',
                        url: "/Umbraco/backoffice/phseo/SeoApi/PostSeoData",
                        data: JSON.stringify(request),
                        headers: { 'Content-Type': 'application/json' }
                    })
                );
            },
            getKeywords: function (request) {
                return umbRequestHelper.resourcePromise(
                    $http({
                        method: 'POST',
                        url: "/Umbraco/backoffice/Vacancies/ContentGraderApi/GradeContent",
                        data: JSON.stringify(request)
                    })
                );
            }
        };
    });
})();