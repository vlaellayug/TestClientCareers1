(function () {
    'use strict';

    angular.module("umbraco").controller("Ph.ApplicationLogRecent.Controller",
        function ($routeParams, editorService, navigationService, phVacancyResources, notificationsService) {

            const vm = this;
            vm.isLoading = true;
            vm.dashboard = null;
            vm.daysBack = 30;

            vm.daysBackOptions = [
                { label: "Last 24 Hours", value: 1 },
                { label: "Last 7 Days", value: 7 },
                { label: "Last 14 Days", value: 14 },
                { label: "Last 30 Days", value: 30 },
                { label: "Last 60 Days", value: 60 },
                { label: "Last 90 Days", value: 90 }
            ];

            vm.filterLogsByError = function (errorCode, upstreamStatus) {
                const logViewer = {
                    title: "Instances: " + errorCode + (upstreamStatus ? " (" + upstreamStatus + ")" : ""),
                    view: "/App_Plugins/PhVacancies/BackOffice/vacanciesTree/applicationLogViewer.html",
                    size: "large",
                    errorCode: errorCode,
                    upstreamStatus: upstreamStatus,
                    daysBack: vm.daysBack,
                    submit: function (model) {
                        editorService.close();
                    },
                    close: function () {
                        editorService.close();
                    }
                };

                editorService.open(logViewer);
            };

            navigationService.syncTree({ tree: $routeParams.tree, path: [], forceReload: false });

            function calculatePercentage(part, total) {
                if (!total || total === 0) return 0;
                return Math.round((part / total) * 100 * 10) / 10;
            }

            function loadDashboardData() {
                vm.isLoading = true;
                phVacancyResources.getApplicationLogDashboardData(vm.daysBack).then(function (data) {
                    vm.dashboard = data;

                    if (vm.dashboard.Counts) {
                        const total = vm.dashboard.Counts.Total;
                        const totalErrors = vm.dashboard.Counts.Error;

                        // Raw Attempt Percentages
                        vm.dashboard.Counts.SuccessPercent = calculatePercentage(vm.dashboard.Counts.Success, total);
                        vm.dashboard.Counts.ErrorPercent = calculatePercentage(totalErrors, total);

                        // Error Table Percentages
                        if (vm.dashboard.TopErrors) {
                            vm.dashboard.TopErrors.forEach(err => {
                                err.PercentOfErrors = calculatePercentage(err.Count, totalErrors);
                            });
                        }
                    }

                    // Session/Human Metrics
                    if (vm.dashboard.SessionCounts) {
                        // Conversion rate is calculated in C#
                        vm.dashboard.SessionCounts.AbandonmentRate = 100 - vm.dashboard.SessionCounts.ConversionRate;
                    }

                    if (vm.dashboard.Languages) {
                        vm.dashboard.Languages.forEach(lang => {
                            lang.SuccessRate = calculatePercentage(lang.Success, lang.Total);
                        });
                    }

                    vm.isLoading = false;
                });
            }

            vm.changePeriod = function () {
                loadDashboardData();
            };

            loadDashboardData();
        });
})();