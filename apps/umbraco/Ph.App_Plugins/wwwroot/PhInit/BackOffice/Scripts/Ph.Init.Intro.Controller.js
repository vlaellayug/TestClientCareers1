(function () {
    'use strict';
    angular.module("umbraco").controller("Ph.Init.Intro.Controller",
        function ($routeParams, navigationService, phInitResources, phHub) {

            const vm = this;
            vm.isLoading = false;
            vm.response = null;
            vm.alerts = [];
            vm.tableMap = null;
            vm.selectedTable = null;

            navigationService.syncTree({ tree: $routeParams.tree, path: [], forceReload: false });

            vm.doctypeAlias = '';
            vm.initialiseShow = location.hostname === "localhost" || location.hostname === "127.0.0.1" || location.hostname === "";
            vm.defaultButtonState = vm.initialiseButtonState = vm.truncateTableButtonState = vm.removePreviousButtonState = "init";

            phInitResources.getTablesToTruncate().then(function (data) {
                vm.tableMap = data;
            });

            InitHub(); // initialise signalR Hub

            vm.initialiseSite = function () {

                if (!window.confirm("Are you sure you wish to intialise the site? This will make permanent changes.")) {
                    return;
                }

                if (!window.confirm("Look, I know you said you wanted to do this, but are you really, really sure?")) {
                    return;
                }

                vm.initialiseButtonState = "busy";
                vm.isLoading = true;

                vm.alerts.push({ "alertType": "info", "message": "Site initialisation started..." });

                phInitResources.initialiseSite().then(function (data) {
                    vm.response = data;
                    vm.isLoading = false;
                    vm.initialiseButtonState = "success";
                });
            }
            vm.removePreviousVersions = function () {

                if (!window.confirm("Are you sure you wish to delete previous versions of pages?")) {
                    return;
                }

                vm.removePreviousButtonState = "busy";
                vm.isLoading = true;

                vm.alerts.push({ "alertType": "info", "message": "Remove previous versions started..." });

                phInitResources.removePreviousVersions(vm.versionsToKeep).then(function (data) {
                    if (data) {
                        vm.response = data;
                        vm.isLoading = false;
                        vm.removePreviousButtonState = "success";
                    }
                });
            }

            vm.truncateTable = function () {

                if (vm.selectedTable) {
                    if (!window.confirm(`Are you sure you wish to truncate the table ${vm.selectedTable} ?`)) {
                        vm.selectedTable = null;
                        return;
                    }

                    if (!window.confirm(`Are you really, really sure you wish to truncate the table ${vm.selectedTable} ? This cannot be undone.`)) {
                        vm.selectedTable = null;
                        return;
                    }

                    vm.truncateTableButtonState = "busy";
                    vm.isLoading = true;

                    phInitResources.truncateTable(vm.selectedTable).then(function (data) {
                        if (data) {
                            vm.response = data;
                            vm.isLoading = false;
                            vm.truncateTableButtonState = "success";
                        }
                    });
                }
            };

            vm.clearLog = function () {
                vm.alerts = [];
            }

            // SignalR Hub
            function InitHub() {

                phHub.initHub(function (hub) {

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