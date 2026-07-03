(function () {
    'use strict';

    const apiUrl = "/Umbraco/backoffice/PhInit/InitApi/";

    angular.module('umbraco.resources').factory('phInitResources', function ($http, umbRequestHelper) {
        return {
            createDefaultVariations: function (overwrite, translate) {
                return umbRequestHelper.resourcePromise(
                    $http.post(apiUrl + "CreateDefaultVariations?overwrite=" + overwrite + "&translate=" + translate)
                );
            },
            createVariationsFor: function (pageType, onlyMandatory, overwrite, translate) {
                return umbRequestHelper.resourcePromise(
                    $http.post(apiUrl + "CreateVariationsFor?pageType=" + pageType + "&onlyMandatory=" + onlyMandatory + "&" + "overwrite=" + overwrite + "&translate=" + translate)
                );
            },
            createVariationsByAlias: function (alias, onlyMandatory, overwrite, translate) {
                return umbRequestHelper.resourcePromise(
                    $http.post(apiUrl + "CreateVariationsByAlias?alias=" + alias + "&onlyMandatory=" + onlyMandatory + "&" + "overwrite=" + overwrite + "&translate=" + translate)
                );
            },
            initialiseSite: function () {
                return umbRequestHelper.resourcePromise(
                    $http.post(apiUrl + "InitialiseSite")
                );
            },
            removePreviousVersions: function (versionsToKeep) {
                return umbRequestHelper.resourcePromise(
                    $http.post(apiUrl + "RemovePreviousVersions?versionsToKeep=" + versionsToKeep)
                );
            },
            getAllLanguages: function () {
                return umbRequestHelper.resourcePromise(
                    $http.get(apiUrl + "GetAllLanguages")
                );
            },
            getTablesToTruncate: function () {
                return umbRequestHelper.resourcePromise(
                    $http.get(apiUrl + "GetTablesToTruncate")
                );
            },
            truncateTable: function (table) {
                return umbRequestHelper.resourcePromise(
                    $http.post(apiUrl + "TruncateTable?table=" + table)
                );
            },
            copySite: function (from, to, copyPages, translate, reportOnly, createDomain) {
                return umbRequestHelper.resourcePromise(
                    $http.post(apiUrl + "CopySite?from=" + from + "&to=" + to + "&copyPages=" + copyPages + "&translate=" + translate + "&reportOnly=" + reportOnly + "&createDomain" + createDomain)
                );
            },
        };
    });
})();