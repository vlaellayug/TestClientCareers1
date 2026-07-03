(function () {
    'use strict';

    const translateApiUrl = "/Umbraco/backoffice/PhMedia/MediaApi/";

    angular.module('umbraco.resources').factory('phMediaResources', function ($http, umbRequestHelper) {
        return {
            addAltText: function () {
                return umbRequestHelper.resourcePromise(
                    $http({
                        method: 'POST',
                        url: translateApiUrl + "AddAltText"
                    })
                );
            }
        };
    });
})();