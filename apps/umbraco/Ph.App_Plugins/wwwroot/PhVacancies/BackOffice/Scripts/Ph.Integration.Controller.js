(function () {
    'use strict';

    angular.module("umbraco").controller("Ph.Integration.Controller",
        function ($q, $routeParams, navigationService, phVacancyResources) {

            const vm = this;

            vm.isLoading = true;
            vm.integration = {};
            vm.customFields = {};
            vm.integrationChecks = [];
            vm.supportsIntegrationData = false;
            vm.supportsIntegrationChecks = false;

            vm.runIntegrationChecks = runIntegrationChecks;
            vm.getStatusClass = getStatusClass;
            vm.checkButtonState = "init";

            // --- Mappings for Status Classes ---
            const classMappings = {
                coverage: { 'SUPPORTED': 'success', 'UNSUPPORTED': 'danger', 'NOT_IMPLEMENTED': 'warning' },
                status: { 'ACTIVE': 'success', 'INVALID': 'danger', 'INACTIVE': 'warning' },
                setup: { 'COMPLETED': 'success', 'INCOMPLETE': 'danger', 'FINAL_SYNC_PENDING': 'warning' },
                scope: { 'ENABLED': 'success', 'DISABLED': 'danger' },
                boolean: { true: 'success', false: 'danger' },
                integrationCheck: { 'Success': 'success', 'Error': 'danger', 'Warning': 'warning', "Info": 'info' }
            };

            // --- Initialization ---
            activate();

            // --- Function Definitions ---

            /**
             * @desc Main function to initialize the controller.
             */
            function activate() {
                navigationService.syncTree({ tree: $routeParams.tree, path: [], forceReload: false });

                // Create promises for each independent feature.
                const dataPromise = phVacancyResources.getSupportsIntegrationData().then(function (supported) {
                    vm.supportsIntegrationData = supported;
                    if (supported) {
                        return fetchIntegrationDetails(); // Fetch details only if supported.
                    }
                });

                const checksPromise = phVacancyResources.getSupportsIntegrationChecks().then(function (supported) {
                    vm.supportsIntegrationChecks = supported;
                    // No further data to fetch here on load.
                });

                // Use $q.all to wait for all independent startup tasks to finish.
                $q.all([dataPromise, checksPromise]).catch(function (error) {
                    console.error("Error during controller activation:", error);
                }).finally(function () {
                    // This runs after both features have been checked.
                    vm.isLoading = false;
                });
            }

            /**
             * @desc Fetches integration and custom field data
             */
            function fetchIntegrationDetails() {
                return phVacancyResources.getIntegrationData()
                    .then(function (integrationData) {
                        vm.integration = safeJsonParse(integrationData, { message: "Fatal error retrieving integration data" });
                        return phVacancyResources.getCustomFieldData();
                    })
                    .then(function (customFieldData) {
                        vm.customFields = safeJsonParse(customFieldData, { message: "Fatal error retrieving custom fields data" });
                    });
            }

            /**
             * @desc Runs the integration health checks.
             */
            function runIntegrationChecks(event) {
                if (event) {
                    event.preventDefault();
                }

                vm.checkButtonState = "busy";

                phVacancyResources.getIntegrationChecks()
                    .then(function (data) {
                        vm.integrationChecks = data || [];
                    })
                    .catch(function (error) {
                        console.error("Failed to run integration checks:", error);
                    })
                    .finally(function () {
                        vm.checkButtonState = "init";
                    });
            }

            /**
             * @desc A function to get the CSS class based on a value and its type.
             */
            function getStatusClass(type, value) {
                if (classMappings[type]) {
                    return classMappings[type][value] || '';
                }
                return '';
            }

            /**
             * @desc Safely parses a JSON string.
             */
            function safeJsonParse(jsonString, errorPayload) {
                try {
                    if (typeof jsonString === 'object') return jsonString;
                    return JSON.parse(jsonString);
                } catch (e) {
                    return { status: "error", error: errorPayload };
                }
            }
        });
})();