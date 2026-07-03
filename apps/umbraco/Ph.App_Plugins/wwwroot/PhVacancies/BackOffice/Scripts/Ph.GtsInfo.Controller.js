(function () {
    'use strict';
    angular.module("umbraco").controller("Ph.GtsInfo.Controller",
        function ($routeParams, navigationService, phVacancyResources, importHub, notificationsService) {

            const vm = this;
            vm.isLoading = false;
            vm.alerts = [];
            vm.newTenant = "";
            vm.company = {};
            let hubStarted = false;
            vm.noCompanyAlert = false;
            vm.noTenantAlert = false;

            navigationService.syncTree({ tree: $routeParams.tree, path: [], forceReload: false });

            phVacancyResources.getConfig().then(function (data) {
                vm.config = data;
            });

            function init() {
                phVacancyResources.getGtsTenants().then(function (data) {
                    vm.gtsTentants = data.Tenants;
                    vm.noTenantAlert = !data.HasDefaultTenant;
                });

                phVacancyResources.getGtsCompanies().then(function (data) {
                    vm.gtsCompanies = data.Companies;
                    vm.noCompanyAlert = !data.HasDefaultCompany;
                });

            };

            vm.createTenant = function () {

                vm.createTenantState = "busy";
                phVacancyResources.createGtsTenant(vm.newTenant).then(function (result) {


                    if (result.alertType == "Success") {
                        notificationsService.success(result.message);
                        vm.createTenantState = "success";
                        vm.newTenant = "";
                    }
                    else {
                        notificationsService.warning(result.message);
                        vm.createTenantState = "error";
                    }

                    init();
                });
            }

            vm.deleteTenant = function (tenantId, externalId) {

                if (!window.confirm("Are you sure you wish to delete the tenant '" + externalId + "' ?")) {
                    return;
                }

                vm.deleteTenantButtonState = "busy";

                phVacancyResources.deleteGtsTenant(tenantId).then(function (result) {
                    if (result.alertType == "Success") {
                        notificationsService.success(result.message);
                        vm.deleteTenantButtonState = "success";
                    }
                    else {
                        notificationsService.warning(result.message);
                        vm.deleteTenantButtonState = "error";
                    }

                    init();
                });
            }

            vm.deleteCompany = function (companyId, displayName) {

                if (!window.confirm("Are you sure you wish to delete the company '" + displayName + "' ?")) {
                    return;
                }

                vm.deleteCompanyButtonState = "busy";

                phVacancyResources.deleteGtsCompany(companyId).then(function (result) {
                    if (result.alertType == "Success") {
                        notificationsService.success(result.message);
                        vm.deleteCompanyButtonState = "success";
                    }
                    else {
                        notificationsService.warning(result.message);
                        vm.deleteCompanyButtonState = "error";
                    }

                    init();
                });
            }

            vm.createCompany = function () {

                if (vm.company == null || !vm.company.externalId || !vm.company.displayName) {
                    notificationsService.warning("Please complete the External ID and Name fields for your company...");
                    vm.createCompanyState = "error";
                    return;
                }

                vm.createCompanyState = "busy";

                phVacancyResources.createGtsCompany(vm.company).then(function (result) {

                    if (result.alertType == "Success") {
                        notificationsService.success(result.message);
                        vm.createCompanyState = "success";
                        vm.company = {};
                    }
                    else {
                        notificationsService.warning(result.message);
                        vm.createCompanyState = "error";
                    }

                    createNotificationFromResult(result, vm.createCompanyState, function () { vm.company = {}; })

                    init();
                });
            }

            vm.deleteVacancies = function () {

                if (!window.confirm("Are you sure you wish to delete ALL vacancies in this tenant?")) {
                    return;
                }

                if (!window.confirm("Look, this can't be undone, so I'll ask again. Are you REALLY sure?")) {
                    return;
                }

                vm.deleteVacanciesState = "busy";

                InitHub();

                let result = function () {
                    vm.deleteVacanciesState = "success";
                }

                executeFunctionAndDisplayAlerts(phVacancyResources.deleteGtsVacancies(), result);
            }

            init(); // run

            // Executes the passed function which is expected to return a collection of alerts.
            // These are then displayed.
            function executeFunctionAndDisplayAlerts(func, result) {

                vm.isLoading = true;
                vm.alerts = [];

                func.then(function (data) {
                    vm.isLoading = false;
                    vm.response = null;
                    vm.alerts = data;
                    if (result) {
                        result();
                    }
                });
            }

            // SignalR Hub
            function InitHub() {

                if (hubStarted) {
                    return;
                }

                importHub.initHub(function (hub) {

                    vm.hub = hub;

                    // listen for these messages from server

                    vm.hub.on('addAlert', function (data) {
                        vm.alerts.unshift(data);
                    });

                    vm.hub.start();

                    hubStarted = true;
                });
            }

        });
})();