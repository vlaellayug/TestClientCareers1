(function () {
    'use strict';

    var vacanciesApiUrl = "/Umbraco/backoffice/Vacancies/ContentGraderApi/";

    angular.module('umbraco.resources').factory('phContentGraderResource', function ($http, umbRequestHelper) {
        return {
            gradeContent: function (request) {

                return umbRequestHelper.resourcePromise(
                    $http({
                        method: 'POST',
                        url: vacanciesApiUrl + "GradeContent",
                        data: JSON.stringify(request),
                        headers: {
                            'Content-Type': 'application/json'
                        },
                    })
                );
            },
            addContentFromArray: function (objArray, debugMode = false) {

                let content = "";

                if (debugMode) {
                    console.log("ARRAY = ", objArray);
                }

                //umbraco field list alias to search
               const fieldList = ["text", "heading", "richText", "introText", "authorCited", "html"];

                objArray.forEach(obj => {

                    if (debugMode) {
                        console.log(obj);
                    }

                    fieldList.forEach(field => {

                        let value = obj[field];

                        if (value) {

                            const hasMarkupField = typeof value.markup !== "undefined" && value.markup != null;

                            value = hasMarkupField ? value.markup.toString() : value.toString();

                            content += value.trim() + " ";
                        }
                    })

                    if (angular.isArray(obj.contentData)) {
                        addContentFromArray(obj.contentData);
                    }

                })

                return content;
			}
        };
    });
})();