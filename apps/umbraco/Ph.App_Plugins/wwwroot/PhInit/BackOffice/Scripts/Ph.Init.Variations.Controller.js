(function () {
    'use strict';
    angular.module("umbraco").controller("Ph.Init.Variations.Controller",
        function ($routeParams, navigationService, phInitResources, phHub) {

            let vm = this;
            vm.isLoading = false;
            vm.response = null;
            vm.alerts = [];

            navigationService.syncTree({ tree: $routeParams.tree, path: [], forceReload: false });

            vm.defaultOverwriteChecked = false;
            vm.defaultTranslateChecked = false;

            vm.variationOverwriteChecked = false;
            vm.variationTranslateChecked = false;
            vm.variationOnlyMandatoryChecked = false;
            vm.doctypeAlias = '';
            vm.defaultButtonState = vm.teamButtonState = vm.locationButtonState = vm.blogButtonState = vm.widgetsButtonState = vm.aliasButtonState = vm.initialiseButtonState = vm.removePreviousButtonState = "init";

            vm.versionsToKeep = null;

            InitHub(); // initialise signalR Hub

            // Default page variations

            vm.toggleDefaultOverwrite = function () {
                vm.defaultOverwriteChecked = !vm.defaultOverwriteChecked;
            }

            vm.toggleDefaultTranlsate = function () {
                vm.defaultTranslateChecked = !vm.defaultTranslateChecked;
            }

            vm.createDefaultVariations = function () {

                if (!window.confirm("Are you sure you wish to create the default page variations using the configured settings?")) {
                    return;
                }

                vm.isLoading = true;
                vm.defaultButtonState = "busy";
                vm.response = null;

                vm.alerts.push({ "alertType": "info", "message": "Starting default variation creation..." });

                phInitResources.createDefaultVariations(vm.defaultOverwriteChecked, vm.defaultTranslateChecked).then(function (data) {
                    vm.response = data;
                    vm.defaultButtonState = "success";
                    vm.isLoading = false;
                });
            }

            // Other variations

            vm.toggleVariationOverwrite = function () {
                vm.variationOverwriteChecked = !vm.variationOverwriteChecked;
            }

            vm.toggleVariationTranlsate = function () {
                vm.variationTranslateChecked = !vm.variationTranslateChecked;
            }

            vm.toggleVariationOnlyMandatory = function () {
                vm.variationOnlyMandatoryChecked = !vm.variationOnlyMandatoryChecked;
            }

            vm.createPageVariations = function (pageType) {

                if (!window.confirm("Are you sure you wish to create variations for " + pageType + "?")) {
                    return;
                }

                vm.isLoading = true;

                vm.alerts.push({ "alertType": "info", "message": "Starting variation creation..." });

                if (pageType == "team") {
                    vm.teamButtonState = "busy";
                } else if (pageType == "location") {
                    vm.locationButtonState = "busy";
                } else if (pageType == "blog") {
                    vm.blogButtonState = "busy";
                } else if (pageType == "widgets") {
                    vm.widgetsButtonState = "busy";
                }

                phInitResources.createVariationsFor(pageType, vm.variationOnlyMandatoryChecked, vm.variationOverwriteChecked, vm.variationTranslateChecked).then(function (data) {
                    vm.response = data;
                    vm.isLoading = false;

                    if (pageType == "team") {
                        vm.teamButtonState = "success";
                    } else if (pageType == "location") {
                        vm.locationButtonState = "success"
                    } else if (pageType == "blog") {
                        vm.blogButtonState = "success"
                    } else if (pageType == "widgets") {
                        vm.widgetsButtonState = "success"
                    }
                });
            }

            vm.createVariationsForAlias = function () {

                if (!vm.doctypeAlias || vm.doctypeAlias.length < 3) {
                    vm.response = "Please enter an alias!";
                    return;
                }

                if (!window.confirm("Are you sure you wish to create variations for all pages with the alias of '" + vm.doctypeAlias + "' ?")) {
                    return;
                }

                vm.aliasButtonState = "busy";
                vm.isLoading = true;

                vm.alerts.push({ "alertType": "info", "message": "Starting variation creation..." });

                phInitResources.createVariationsByAlias(vm.doctypeAlias, vm.variationOnlyMandatoryChecked, vm.variationOverwriteChecked, vm.variationTranslateChecked).then(function (data) {
                    vm.response = data;
                    vm.isLoading = false;
                    vm.aliasButtonState = "success";
                    vm.doctypeAlias = '';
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