(function () {
    'use strict';

    const recognitionsApiUrl = "/Umbraco/backoffice/Recognitions/RecognitionsBackOfficeApi/";

    angular.module('umbraco.resources').factory('phRecognitionsResources', function ($http, umbRequestHelper) {
        return {
            getRecognitions: function (page, pageSize, search, visibility, isApproved, emailSent) {
                return umbRequestHelper.resourcePromise(
                    $http.get(recognitionsApiUrl + "GetRecognitions", {
                        params:
                        {
                            page: page,
                            pageSize: pageSize,
                            searchQuery: search,
                            visibility: visibility,
                            emailSent: emailSent,
                            isApproved: isApproved
                        }
                    })
                );
            },
            getRecognition: function (id) {
                return umbRequestHelper.resourcePromise(
                    $http.get(recognitionsApiUrl + "GetRecognitionById", {
                        params:
                        {
                            id: id
                        }
                    })
                );
            },                      

            updateRecognition: function (updateModel) {
                return umbRequestHelper.resourcePromise(                    
                    $http.put(recognitionsApiUrl + "UpdateRecognition", updateModel)
                );
            },

            deleteRecognition: function (id) {
                return umbRequestHelper.resourcePromise(
                    $http.delete(recognitionsApiUrl + "DeleteRecognition", {
                        params: {
                            id: id
                        }
                    })
                );
            },

            sendEmail: function (recognitionId) {
                return umbRequestHelper.resourcePromise(
                    $http.post(recognitionsApiUrl + `SendEmail?id=${recognitionId}`)
                );
            },

        };
    });
})();