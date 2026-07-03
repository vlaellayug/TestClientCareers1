(function () {
    'use strict';

    angular.module("umbraco").controller("Ph.ApplicationLogs.Controller",
        function ($routeParams, navigationService, phVacancyResources, notificationsService) {

            const vm = this;
            vm.isLoading = false;
            vm.logs = null;
            vm.errorCodes = [];
            vm.filterBySessionActive = false;
            vm.selectedDatePreset = "custom";

            vm.datePresets = [
                { label: "Custom Range", value: "custom" },
                { label: "Today", value: "today" },
                { label: "Yesterday", value: "yesterday" },
                { label: "Last 7 Days", value: "7d" },
                { label: "Last 14 Days", value: "14d" },
                { label: "Last 30 Days", value: "30d" },
                { label: "This Month", value: "thisMonth" }
            ];

            // Pagination setup
            vm.currentPage = 1;
            vm.totalPages = 1;
            vm.pageSize = 50;
            vm.totalLogs = 0;

            // Search model
            vm.search = {
                jobId: "",
                jobRef: "",
                status: "",
                errorCode: "",
                submissionGroupId: "",
                langCode: "",
                errorMessage: "",
                dateRange: "30",
                fromDate: null,
                toDate: null
            };

            if ($routeParams.errorCode) {
                vm.search.errorCode = $routeParams.errorCode;
                vm.search.status = $routeParams.status || 'E';
                vm.submitSearch();
            }

            navigationService.syncTree({ tree: $routeParams.tree, path: [], forceReload: false });

            // Fetch the distinct error codes for the dropdown
            function loadErrorCodes() {
                phVacancyResources.getApplicationLogErrorCodes().then(function (data) {
                    vm.errorCodes = data;
                });

                phVacancyResources.getApplicationLogLanguageCodes().then(function (data) {
                    vm.languages = data;
                });
            }

            function getLogs() {
                vm.isLoading = true;

                phVacancyResources.searchApplicationLogs(
                    vm.search.status,
                    vm.search.jobId,
                    vm.search.jobRef,
                    vm.search.errorCode,
                    vm.search.submissionGroupId,
                    vm.search.langCode,
                    vm.search.errorMessage,
                    vm.search.fromDate,
                    vm.search.toDate,
                    vm.search.dateRange,
                    vm.currentPage,
                    vm.pageSize
                ).then(function (response) {
                    vm.logs = response.Items;
                    vm.totalPages = response.TotalPages;
                    vm.totalLogs = response.TotalItems;
                    vm.isLoading = false;
                }, function (error) {
                    notificationsService.error("Error", "Could not load application logs.");
                    vm.isLoading = false;
                });
            }

            vm.submitSearch = function () {
                vm.currentPage = 1;
                getLogs();
            };

            vm.resetSearch = function () {
                vm.search.status = '';
                vm.search.jobId = '';
                vm.search.jobRef = '';
                vm.search.errorCode = '';
                vm.search.submissionGroupId = '';
                vm.search.langCode = "";
                vm.search.errorMessage = "";
                vm.search.daysBack = 45;
                vm.logs = null;
                vm.currentPage = 1;
                vm.totalPages = 1;
                vm.totalLogs = 0;
                vm.search.fromDate = null;
                vm.search.toDate = null;
                vm.filterBySessionActive = false;
            };

            vm.filterByErrorCode = function (code) {
                vm.search.errorCode = code;
                vm.search.status = 'E';
                vm.submitSearch();
            };

            vm.filterBySession = function (groupId) {
                vm.resetSearch();
                vm.search.submissionGroupId = groupId;
                vm.search.daysBack = 365;
                vm.filterBySessionActive = true;
                vm.submitSearch();
            };

            vm.prevPage = function () { if (vm.currentPage > 1) { vm.currentPage--; getLogs(); } };
            vm.nextPage = function () { if (vm.currentPage < vm.totalPages) { vm.currentPage++; getLogs(); } };
            vm.setPage = function (pageNumber) { vm.currentPage = pageNumber; getLogs(); };

            vm.getStatusClass = function (status) { return status === 'S' ? 'success' : 'danger'; };

            vm.applyDatePreset = function () {
                const now = new Date();
                const today = new Date(now.getFullYear(), now.getMonth(), now.getDate());

                switch (vm.selectedDatePreset) {
                    case "today":
                        vm.search.fromDate = today;
                        vm.search.toDate = today;
                        break;
                    case "yesterday":
                        const yesterday = new Date(today);
                        yesterday.setDate(yesterday.getDate() - 1);
                        vm.search.fromDate = yesterday;
                        vm.search.toDate = yesterday;
                        break;
                    case "7d":
                        const last7 = new Date(today);
                        last7.setDate(last7.getDate() - 7);
                        vm.search.fromDate = last7;
                        vm.search.toDate = today;
                        break;
                    case "14d":
                        const last14 = new Date(today);
                        last14.setDate(last14.getDate() - 14);
                        vm.search.fromDate = last14;
                        vm.search.toDate = today;
                        break;
                    case "30d":
                        const last30 = new Date(today);
                        last30.setDate(last30.getDate() - 30);
                        vm.search.fromDate = last30;
                        vm.search.toDate = today;
                        break;
                    case "thisMonth":
                        vm.search.fromDate = new Date(now.getFullYear(), now.getMonth(), 1);
                        vm.search.toDate = today;
                        break;
                    case "custom":
                        vm.search.fromDate = null;
                        vm.search.toDate = null;
                        break;
                    default:
                        return;
                }

                // Auto-trigger search when a preset is selected
                vm.submitSearch();
            };

            vm.onFilterChange = function () {
                // 1. Logic Gate: If Status is Success, Error Code must be cleared
                if (vm.search.status === 'S') {
                    vm.search.errorCode = '';
                }

                vm.submitSearch();
            };

            vm.exportLogs = function () {
                vm.isLoading = true;

                // Format dates for the API
                const searchParams = angular.copy(vm.search);
                if (searchParams.fromDate instanceof Date) searchParams.fromDate = searchParams.fromDate.toISOString().split('T')[0];
                if (searchParams.toDate instanceof Date) searchParams.toDate = searchParams.toDate.toISOString().split('T')[0];

                phVacancyResources.exportLogs(searchParams).then(function (response) {
                    // Create a hidden link and click it to trigger download
                    const blob = new Blob([response.data], { type: 'text/csv' });
                    const url = window.URL.createObjectURL(blob);
                    const a = document.createElement('a');
                    a.href = url;
                    a.download = 'ApplicationLogs_' + new Date().toISOString().slice(0, 10) + '.csv';
                    document.body.appendChild(a);
                    a.click();
                    window.URL.revokeObjectURL(url);
                    document.body.removeChild(a);

                    vm.isLoading = false;
                }, function (err) {
                    notificationsService.error("Export Failed", "Could not generate CSV.");
                    vm.isLoading = false;
                });
            };

            vm.copyToClipboard = function (text, event) {
                if (event) {
                    event.stopPropagation(); // Prevent triggering any row-level click events
                }

                if (!text) return;

                navigator.clipboard.writeText(text).then(function () {
                    notificationsService.success("Copied", "Error message copied to clipboard.");
                }, function (err) {
                    notificationsService.error("Copy Failed", "Could not copy text to clipboard.");
                });
            };

            vm.onCustomDateChanged = function () {
                vm.selectedDatePreset = 'custom';

                // Only search if BOTH dates are selected to avoid weird half-searches
                if (vm.search.fromDate && vm.search.toDate) {
                    vm.submitSearch();
                }
            };

            // Run on init
            loadErrorCodes();
        });
})();