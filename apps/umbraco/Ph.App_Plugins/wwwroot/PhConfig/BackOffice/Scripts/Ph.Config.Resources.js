(function () {
    'use strict';

    const baseApiUrl = "/Umbraco/backoffice/PhConfig/EditConfigApi/";
    const keySessionName = "hd.encryptionKey";

    angular.module('umbraco.resources').factory('phConfigResources', function ($q, $http, umbRequestHelper) {
        return {
            getConfigSettings: function (environment) {
                return umbRequestHelper.resourcePromise(
                    $http.get(baseApiUrl + "GetConfigSettings",
                        {
                            params: { "environment": environment }
                        })
                );
            },

            getSetting: function (id, env) {
                return umbRequestHelper.resourcePromise(
                    $http.get(baseApiUrl + "GetSetting",
                        {
                            params: {
                                "id": id,
                                "env": env
                            }
                        })
                );
            },

            updateSetting: function (setting) {
                return umbRequestHelper.resourcePromise(
                    $http.post(baseApiUrl + "UpdateSetting", setting)
                );
            },

            createSetting: function (setting) {
                return umbRequestHelper.resourcePromise(
                    $http.post(baseApiUrl + "CreateSetting", setting)
                );
            },

            uploadFileSetting: function (request) {
                return umbRequestHelper.resourcePromise(
                    $http.post(baseApiUrl + "UploadFileSetting", request)
                );
            },

            importSettings: function (request) {
                return umbRequestHelper.resourcePromise(
                    $http.post(baseApiUrl + "ImportSettings", request)
                );
            },

            previewImportSettings: function (request) {
                return umbRequestHelper.resourcePromise(
                    $http.post(baseApiUrl + "PreviewImportSettings", request)
                );
            },

            copySetting: function (request) {
                return umbRequestHelper.resourcePromise(
                    $http.post(baseApiUrl + "CopySetting", request)
                );
            },

            deleteSetting: function (id, env) {
                const setting = {
                    "Id": id,
                    "Env": env
                }
                return umbRequestHelper.resourcePromise(
                    $http.post(baseApiUrl + "DeleteSetting", setting)
                );
            },

            reload: function () {
                return umbRequestHelper.resourcePromise(
                    $http.get(baseApiUrl + "Reload")
                );
            },

            stopApplication: function () {
                return umbRequestHelper.resourcePromise(
                    $http.post(baseApiUrl + "StopApplication")
                );
            },

            validateKey: function (key) {
                return umbRequestHelper.resourcePromise(
                    $http.get(baseApiUrl + "ValidateEncryptionKey",
                        {
                            params: {
                                "key": key
                            }
                        })
                );
            },

            getEncryptedValue: function (key, id, env) {
                return umbRequestHelper.resourcePromise(
                    $http.get(baseApiUrl + "GetEncryptedValue",
                        {
                            params: {
                                "Key": key,
                                "Id": id,
                                "Env": env
                            }
                        })
                );
            },

            getKeyFromSession: function () {
                return sessionStorage.getItem(keySessionName);
            },

            addKeyToSession: function (key) {
                return sessionStorage.setItem(keySessionName, key);
            },

            getEnvironmentVariables: function (key) {
                const requestData = {
                    PassedKey: key
                };

                return umbRequestHelper.resourcePromise(
                    $http.post(baseApiUrl + "GetEnvironmentVariables", requestData)
                );
            },
        };
    });
})();
