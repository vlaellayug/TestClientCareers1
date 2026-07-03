(function () {
    'use strict';
    angular.module("umbraco").controller("Ph.Init.Clone.Controller",
        function ($routeParams, navigationService, phInitResources, phHub) {

            let vm = this;
            vm.isLoading = false;
            vm.response = null;
            vm.languages = null;
            vm.alerts = [];

            InitHub(); // initialise signalR Hub

            navigationService.syncTree({ tree: $routeParams.tree, path: [], forceReload: false });

            vm.copyPages = true;
            vm.translate = false;
            vm.createDomain = true;

            vm.cloneSiteState == "init";

            phInitResources.getAllLanguages().then(function (data) {
                vm.languages = data;
            });

            vm.toggleCopyPages = function () {
                vm.copyPages = !vm.copyPages;
            }

            vm.toggleTranslate = function () {
                vm.translate = !vm.translate;
            }

            vm.toggleCreateDomain = function () {
                vm.createDomain = !vm.createDomain;
            }

            vm.buttonEnabled = function () {
                var set = vm.langFrom && vm.langTo;
                if (set) {
                    return vm.langFrom.IsoCode != vm.langTo.IsoCode;
                }
                return set;
            }

            vm.cloneSite = function (reportOnly) {

                var message = "Are you sure you wish to clone the " + vm.langTo.CultureName + " site from the " + vm.langFrom.CultureName + " site ? ";

                if (reportOnly) {
                    message += " (This option just creates a report and doesn't change any data)";
                }

                if (!window.confirm(message)) {
                    return;
                }

                if (!reportOnly) {
                    if (!window.confirm("Hi! Me again! Just checking you are really sure?")) {
                        return;
                    }
                }

                vm.cloneSiteState = "busy";
                vm.isLoading = true;

                phInitResources.copySite(vm.langFrom.IsoCode, vm.langTo.IsoCode, vm.copyPages, vm.translate, reportOnly, vm.createDomain).then(function (data) {
                    vm.response = data;
                    vm.isLoading = false;
                    vm.cloneSiteState = "success";
                });
            }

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