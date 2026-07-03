(function () {
    'use strict';

    angular.module('umbraco.resources').factory('phImageCropsResources', function ($http, umbRequestHelper) {

        var baseApiUrl = "/Umbraco/backoffice/PhImageCrops/ImageCropsApi/";

        return {
            getStats: function () {
                return umbRequestHelper.resourcePromise(
                    $http.get(baseApiUrl + "GetStats"));
            },

            getFailed: function (count) {
                return umbRequestHelper.resourcePromise(
                    $http.get(baseApiUrl + "GetFailed?count=" + count));
            },

            getProcessing: function (count) {
                return umbRequestHelper.resourcePromise(
                    $http.get(baseApiUrl + "GetProcessing?count=" + count));
            },

            retryJob: function (mediaId) {
                return umbRequestHelper.resourcePromise(
                    $http.post(baseApiUrl + "RetryJob?mediaId=" + mediaId));
            },

            getMediaStatus: function (mediaId) {
                return umbRequestHelper.resourcePromise(
                    $http.get(baseApiUrl + "GetMediaStatus?mediaId=" + mediaId));
            },

            getMediaCrops: function (mediaId) {
                return umbRequestHelper.resourcePromise(
                    $http.get(baseApiUrl + "GetMediaCrops?mediaId=" + mediaId));
            },

            regenerateCrop: function (mediaId, cropAlias, width, height) {
                return umbRequestHelper.resourcePromise(
                    $http.post(baseApiUrl + "RegenerateCrop?mediaId=" + mediaId +
                        "&cropAlias=" + encodeURIComponent(cropAlias) +
                        "&width=" + width +
                        "&height=" + height));
            },

            regenerateOriginalWebP: function (mediaId) {
                return umbRequestHelper.resourcePromise(
                    $http.post(baseApiUrl + "RegenerateOriginalWebP?mediaId=" + mediaId));
            },

            regenerateAllCrops: function (mediaId) {
                return umbRequestHelper.resourcePromise(
                    $http.post(baseApiUrl + "RegenerateAllCrops?mediaId=" + mediaId));
            },

            regenerateAllMedia: function () {
                return umbRequestHelper.resourcePromise(
                    $http.post(baseApiUrl + "RegenerateAllMedia"));
            },

            getCropAliases: function () {
                return umbRequestHelper.resourcePromise(
                    $http.get(baseApiUrl + "GetCropAliases"));
            },

            regenerateAllMediaWithCrops: function (aliases) {
                return umbRequestHelper.resourcePromise(
                    $http.post(baseApiUrl + "RegenerateAllMediaWithCrops", { aliases: aliases || [] }));
            }
        };
    });
})();
