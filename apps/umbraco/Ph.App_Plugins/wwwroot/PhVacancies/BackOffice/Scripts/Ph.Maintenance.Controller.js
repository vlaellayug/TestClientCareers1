(function () {
    'use strict';
    angular.module("umbraco").controller("Ph.Maintenance.Controller",
        function ($routeParams, navigationService, phVacancyResources, importHub) {

            const vm = this;
            vm.isLoading = false;
            vm.alerts = [];
            vm.supportsRawAtsDownload = false;

            navigationService.syncTree({ tree: $routeParams.tree, path: [], forceReload: false });

            phVacancyResources.getConfig().then(function (data) {
                vm.config = data;

                if (vm.config.indexManagement) {
                    phVacancyResources.getIndexCapacity().then(function (data) {
                        vm.capacity = data;
                    });
                }
            });

            phVacancyResources.getSupportsRawAtsDownload().then(function (data) {
                vm.supportsRawAtsDownload = data;
            });

            InitHub();

            vm.createOrUpdateIndex = function () {

                if (!window.confirm("Are you sure you wish to create or update the index?")) {
                    return;
                }

                vm.isLoading = true;
                vm.alerts = [];

                phVacancyResources.createOrUpdateIndex().then(function (data) {
                    vm.isLoading = false;
                    vm.response = data;
                });
            };

            vm.dropIndex = function () {

                if (!window.confirm("Are you sure you wish to drop the index? This will delete all jobs in the index.")) {
                    return;
                }

                if (!window.confirm("Are you really, really sure you wish to drop the index? It really will delete all jobs permanently!")) {
                    return;
                }

                vm.isLoading = true;
                vm.alerts = [];

                phVacancyResources.dropIndex().then(function (data) {

                    if (vm.response == null) {
                        vm.response = {};
                    }

                    vm.isLoading = false;
                    vm.response.index = data;
                });
            };

            vm.getIndexDetails = function () {

                vm.isLoading = true;
                vm.alerts = [];

                if (vm.response == null) {
                    vm.response = {};
                }

                phVacancyResources.getIndexDetails().then(function (data) {
                    vm.isLoading = false;

                    if (data.HasIndex) {
                        phVacancyResources.getIndexStats().then(function (stats) {
                            vm.isLoading = false;
                            vm.response.stats = stats;
                        });

                        vm.response.index = data;
                    }
                    else {
                        vm.alerts.push({
                            AlertType: "Danger",
                            Message: data.Error
                        });
                    }
                });
            };

            vm.listIndexes = function () {

                vm.isLoading = true;
                vm.alerts = [];

                phVacancyResources.getIndexNames().then(function (data) {
                    vm.isLoading = false;

                    for (var i = 0; i < data.length; i++) {
                        vm.alerts.push({
                            alertType: "Info",
                            message: data[i]
                        });
                    }
                });
            };

            vm.serviceStats = function () {
                vm.isLoading = true;

                phVacancyResources.getServiceStats().then(function (data) {
                    vm.isLoading = false;
                    vm.response = data;
                });
            };

            vm.atsConfig = function () {
                vm.isLoading = true;

                phVacancyResources.getAtsConfig().then(function (data) {
                    vm.isLoading = false;
                    vm.response = JSON.parse(data);
                });
            };

            vm.getSearchState = function () {
                vm.isLoading = true;

                phVacancyResources.getSearchState().then(function (data) {
                    vm.isLoading = false;
                    if (data) {
                        vm.response = data;
                    }
                });
            };

            vm.regenerateLookups = function () {
                if (!window.confirm("Are you sure you wish to regenerate the lookups?")) {
                    return;
                }

                executeFunctionAndDisplayAlerts(phVacancyResources.regenerateLookups());
            };

            vm.clearJobCache = function () {
                if (!window.confirm("Are you sure you wish to delete the job cache?")) {
                    return;
                }

                executeFunctionAndDisplayAlerts(phVacancyResources.clearJobCache());
            };

            vm.clearXmlCache = function () {
                if (!window.confirm("Are you sure you wish to delete the job XML feed cache?")) {
                    return;
                }

                executeFunctionAndDisplayAlerts(phVacancyResources.clearXmlCache());
            };

            vm.clearGeoCache = function () {
                if (!window.confirm("Are you sure you wish to delete the geocoding cache?")) {
                    return;
                }

                executeFunctionAndDisplayAlerts(phVacancyResources.clearGeoCache());
            };

            vm.verifyJobCache = function () {
                if (!window.confirm("Are you sure you wish to verify the job cache?")) {
                    return;
                }

                executeFunctionAndDisplayAlerts(phVacancyResources.verifyJobCache());
            };

            vm.getRawAtsResponse = function () {
                var downloadUrl = phVacancyResources.getRawAtsDownloadUrl();
                document.location.assign(downloadUrl);
            }

            // Executes the passed function which is expected to return a collection of alerts.
            // These are then displayed.
            function executeFunctionAndDisplayAlerts(func) {

                vm.isLoading = true;
                vm.alerts = [];

                func.then(function (data) {
                    vm.isLoading = false;
                    vm.response = null;
                    vm.alerts = data;
                });
            }

            vm.sizeOf = function (bytes) {
                if (!bytes || bytes == 0) { return "0.00 B"; }
                var e = Math.floor(Math.log(bytes) / Math.log(1024));
                return (bytes / Math.pow(1024, e)).toFixed(2) + ' ' + ' KMGTP'.charAt(e) + 'B';
            }

            // SignalR Hub
            function InitHub() {

                importHub.initHub(function (hub) {

                    vm.hub = hub;

                    // listen for these messages from server

                    vm.hub.on('addAlert', function (data) {
                        vm.alerts.unshift(data);
                    });

                    vm.hub.start();
                });
            }

        });
})();