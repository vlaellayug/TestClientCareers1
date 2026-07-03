(function () {
    'use strict';
    angular.module("umbraco").controller("Ph.Dashboard.Controller",
        function ($routeParams, navigationService, editorService, userService, phVacancyResources, importHub) {

            const vm = this;
            vm.isLoading = false;
            vm.vacanciesLog = false;
            vm.alerts = [];
            vm.config = {};
            vm.response = null;
            vm.totalVacancies = 0;
            vm.currentPage = 1;
            vm.totalPages = 1;
            vm.pageSize = 50;
            vm.search = "";
            vm.supportsAtsJson = false;
            vm.colspan = 6;
            vm.updateButtonState = "init";
            vm.updateMode = "full"; // 'fast' | 'full' | 'force' — defaults to 'full', flipped to 'fast' below if the ATS supports it
            vm.updateModeDescriptions = {
                fast: "Fast — fetches only jobs whose source-side timestamp has changed since the last import. Default for scheduled imports.",
                full: "Full — re-fetches every job from the ATS, but only writes those whose content has actually changed.",
                force: "Force — re-fetches AND rewrites every job regardless of whether the content has changed. Avoid using as slowest; triggers webhooks and cache invalidation for every job."
            };
            vm.user = null;

            vm.startUpdate = function () {
                updateVacancies(vm.updateMode);
            }

            vm.openAzureJobDetail = function (id) {
                const editor = {
                    view: "/App_Plugins/PhVacancies/BackOffice/vacanciesTree/job.html",
                    id: id,
                    submit: function () {
                        editorService.close();
                    },
                    close: function () {
                        editorService.close();
                    }
                };
                editorService.open(editor);
            };

            vm.openAtsJobDetail = function (id) {
                const editor = {
                    view: "/App_Plugins/PhVacancies/BackOffice/vacanciesTree/jobAts.html",
                    id: id,
                    submit: function () {
                        editorService.close();
                    },
                    close: function () {
                        editorService.close();
                    }
                };
                editorService.open(editor);
            };

            navigationService.syncTree({ tree: $routeParams.tree, path: [], forceReload: false });

            phVacancyResources.getConfig().then(function (data) {
                vm.config = data;
                // Prefer Fast when the ATS exposes a change signal — partial updates are the cheap, recommended default.
                if (vm.config && vm.config.supportsSummarySkip) {
                    vm.updateMode = "fast";
                }
                phVacancyResources.getSupportsAtsVacancyJson().then(function (data) {
                    vm.supportsAtsJson = data;
                    if (vm.supportsAtsJson) {
                        vm.colspan = 7;
                    }
                });
            });

            // Gets the vacancies and displays the table
            const getVacancies = function () {
                vm.isLoading = true;

                phVacancyResources.getVacancies(vm.currentPage, vm.pageSize, vm.search).then(function (data) {
                    vm.vacancies = data.Vacancies;
                    vm.isLoading = false;
                    vm.vacanciesTable = true;
                    vm.totalVacancies = data.TotalCount;
                    vm.itemCount = vm.vacancies.length;
                    vm.totalPages = Math.round(vm.totalVacancies / vm.pageSize);
                });
            };

            vm.searchVacancies = function () {
                vm.currentPage = 1;
                getVacancies();
            }

            vm.clearSearch = function () {
                vm.search = "";
                vm.currentPage = 1;
                getVacancies();
            }

            // Runs the imports
            const updateVacancies = function (mode) {

                // Show a single confirmation, with a message tailored to the mode. Force/Full carry a more
                // detailed warning; everything else gets the generic prompt.
                let confirmMessage;
                if (mode === "force") {
                    confirmMessage = "You are about to perform a Force update which will rewrite EVERY vacancy in the index regardless of whether it has changed. This triggers webhooks and cache invalidation for every job. Are you sure?";
                } else if (mode === "full") {
                    confirmMessage = "You are about to perform a Full update. Every job will be re-fetched from " + vm.config.atsName + ", but only those whose content has actually changed will be rewritten.";
                    // Only mention Fast when this ATS actually offers it - otherwise Full is the only non-Force mode.
                    confirmMessage += vm.config.supportsSummarySkip ? " This is slower than Fast — continue?" : " Continue?";
                } else {
                    confirmMessage = "Are you sure you wish to perform a manual update from " + vm.config.atsName + "?";
                }

                if (!window.confirm(confirmMessage)) {
                    return;
                }

                vm.updateButtonState = "busy";
                vm.vacanciesLog = false;
                vm.isLoading = true;
                vm.vacanciesTable = false;
                vm.alerts = [];
                vm.vacanciesLog = true;
                vm.currentPage = 1;

                const force = (mode === "force");
                const bypassSummarySkip = (mode === "full");

                phVacancyResources.updateVacancies(force, vm.user.email, bypassSummarySkip);
            };

            // Pagination functions
            vm.prevPage = function () {
                if (vm.currentPage > 1) {
                    vm.currentPage--;
                    getVacancies();
                }
            };

            vm.nextPage = function () {
                if (vm.currentPage < vm.totalPages) {
                    vm.currentPage++;
                    getVacancies();
                }
            };

            vm.setPage = function (pageNumber) {
                vm.currentPage = pageNumber;
                getVacancies();
            };

            vm.clearLog = function () {
                vm.alerts = [];
                getVacancies();
            }

            InitHub();

            getVacancies();

            // Called when import/update finishes
            function importFinished() {
                vm.vacanciesTable = true;
                vm.isLoading = false;
                vm.updateButtonState = "success";
                // Reset to the cheapest applicable mode for the next manual trigger.
                vm.updateMode = (vm.config && vm.config.supportsSummarySkip) ? "fast" : "full";
            }

            // SignalR Hub
            function InitHub() {

                importHub.initHub(function (hub) {

                    vm.hub = hub;

                    // listen for these messages from server

                    vm.hub.on('addAlert', function (data) {
                        vm.alerts.unshift(data);
                    });

                    vm.hub.on('sendImportMessage', function (data) {
                        if (data.toString() === "Ph.Import Completed") {
                            importFinished();
                        }
                        else {
                            vm.updateButtonState = "error";
                        }
                    });

                    vm.hub.start();
                });

                userService.getCurrentUser().then(function (user) {
                    vm.user = user;
                });
            }

        });
})();