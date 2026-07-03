(function () {
    'use strict';
    angular.module('umbraco.resources').factory('phjobAlertResources', function ($http, umbRequestHelper) {

        const baseApiUrl = "/umbraco/backoffice/JobAlerts/DashboardApi/";

        return {
            getJobAlertStats: function () {
                return umbRequestHelper.resourcePromise(
                    $http.get(baseApiUrl + "GetStats"));
            },
            getLastRuns: function () {
                return umbRequestHelper.resourcePromise(
                    $http.get(baseApiUrl + "GetLastRuns"));
            },
            getConfigSnapshot: function () {
                return umbRequestHelper.resourcePromise(
                    $http.get(baseApiUrl + "GetConfigSnapshot"));
            },
            getQueueHealth: function () {
                return umbRequestHelper.resourcePromise(
                    $http.get(baseApiUrl + "GetQueueHealth"));
            },
            sendAlerts: function (days) {
                return umbRequestHelper.resourcePromise(
                    $http.get(
                        baseApiUrl + "SendAlerts",
                        { params: { days: days } }
                    )
                );
            },
            seedRandomSubscriptions: function (count) {
                return umbRequestHelper.resourcePromise(
                    $http.post(
                        baseApiUrl + "SeedRandomSubscriptions",
                        null,
                        { params: { count: count } }
                    )
                );
            },
            runCleanup: function () {
                return umbRequestHelper.resourcePromise(
                    $http.post(baseApiUrl + "RunCleanup")
                );
            },
            resetTables: function (confirmation) {
                return umbRequestHelper.resourcePromise(
                    $http.post(
                        baseApiUrl + "ResetTables",
                        null,
                        { params: { confirmation: confirmation } }
                    )
                );
            },
            runIntegrationSmokeTest: function (seedCount) {
                return umbRequestHelper.resourcePromise(
                    $http.post(
                        baseApiUrl + "RunIntegrationSmokeTest",
                        null,
                        { params: { seedCount: seedCount } }
                    )
                );
            },
            unsubscribeEmail: function (email) {
                return umbRequestHelper.resourcePromise(
                    $http.post(
                        baseApiUrl + "UnsubscribeEmail",
                        null,
                        { params: { email: email } }
                    )
                );
            }
        };
    });
})();
