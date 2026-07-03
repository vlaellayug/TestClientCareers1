angular.module("umbraco").controller("Ph.ApplicationLogViewer.Controller",
    function ($scope, $timeout, phVacancyResources) {

        const vm = this;
        vm.isLoading = true;
        vm.logs = [];
        vm.distinctSessionCount = 0;
        vm.groupBySession = false; // The toggle state

        // 1. Setup metadata from the model
        const errorCode = ($scope.model && $scope.model.errorCode) ? $scope.model.errorCode : "Unknown";
        const upstreamStatus = ($scope.model && $scope.model.upstreamStatus !== undefined) ? $scope.model.upstreamStatus : null;
        const daysBack = ($scope.model && $scope.model.daysBack) ? $scope.model.daysBack : 30;

        // 2. Build the title
        const statusLabel = upstreamStatus === 0 ? "Local" : (upstreamStatus || "");
        const periodLabel = daysBack === 1 ? "Last 24 Hours" : "Last " + daysBack + " Days";
        vm.title = "Instances: " + errorCode + (statusLabel ? " (" + statusLabel + ")" : "") + " — " + periodLabel;

        // 3. The logic that the HTML table "listens" to
        vm.getDisplayLogs = function () {
            // 1. Initial safety check
            if (!vm.logs || vm.logs.length === 0) {
                return [];
            }

            // 2. If toggle is off, return the raw list
            if (!vm.groupBySession) {
                return vm.logs;
            }

            // 3. Filter logic with property safety
            const seenSessions = new Set();
            return vm.logs.filter(log => {
                // Handle potential casing differences (SubmissionGroupId vs submissionGroupId)
                const sid = log.SubmissionGroupId || log.submissionGroupId;

                if (!sid || seenSessions.has(sid)) {
                    return false;
                }
                seenSessions.add(sid);
                return true;
            });
        };

        function init() {
            $timeout(function () {
                // One-time fetch of the raw data
                phVacancyResources.searchApplicationLogs(
                    'E', null, null, errorCode, null, null, null, null, null, daysBack, 1, 50, upstreamStatus
                ).then(function (data) {
                    vm.logs = (data && data.Items) ? data.Items : [];

                    // Pre-calculate the total distinct count for the header info
                    const uniqueSessions = new Set(vm.logs.map(log => log.SubmissionGroupId));
                    vm.distinctSessionCount = uniqueSessions.size;

                    vm.isLoading = false;
                }, function () {
                    vm.isLoading = false;
                });
            }, 200);
        }

        vm.close = function () {
            if ($scope.model && $scope.model.close) { $scope.model.close(); }
        };

        init();
    });