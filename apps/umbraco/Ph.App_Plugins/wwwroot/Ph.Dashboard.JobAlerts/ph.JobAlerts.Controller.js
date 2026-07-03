(function () {
    'use strict';
    angular.module("umbraco").controller("Ph.JobAlerts.Controller",
        function (phjobAlertResources, notificationsService, userService, $scope, $timeout) {

            let vm = this;
            let pollPromise = null;
            const pollIntervalMs = 3000;
            const maxPolls = 40;

            vm.stats = null;
            vm.response = null;
            vm.runs = null;
            vm.config = null;
            vm.queueHealth = null;
            vm.daysBack = 1;
            vm.displayRunButton = false;
            vm.seedCount = 25;
            vm.sendButtonState = "init";
            vm.sendStatus = null;
            vm.isPollingRuns = false;
            vm.devToolStatus = null;
            vm.seedButtonState = "init";
            vm.cleanupButtonState = "init";
            vm.resetButtonState = "init";
            vm.smokeButtonState = "init";

            userService.getCurrentUser().then(function (user) {
                if (user.id === -1 || user.userGroups.indexOf("admin") > -1) {
                    vm.displayRunButton = true;
                }
            });

            vm.fetchStats = function () {
                phjobAlertResources.getJobAlertStats().then(function (data) {
                    vm.stats = data;
                });
            };

            vm.lastRuns = function () {
                phjobAlertResources.getLastRuns().then(function (data) {
                    vm.runs = data;
                });
            };

            vm.fetchConfig = function () {
                phjobAlertResources.getConfigSnapshot().then(function (data) {
                    vm.config = data;
                });
            };

            vm.fetchQueueHealth = function () {
                phjobAlertResources.getQueueHealth().then(function (data) {
                    vm.queueHealth = data;
                });
            };

            function cancelPolling() {
                if (pollPromise) {
                    $timeout.cancel(pollPromise);
                    pollPromise = null;
                }
            }

            function parseDate(value) {
                return value ? new Date(value) : null;
            }

            function findTriggeredRun(triggeredAt) {
                if (!vm.runs || !vm.runs.length) {
                    return null;
                }

                return vm.runs.find(function (run) {
                    const startDate = parseDate(run.StartDate);
                    return startDate && startDate >= triggeredAt;
                }) || null;
            }

            function refreshDashboard() {
                return phjobAlertResources.getJobAlertStats().then(function (stats) {
                    vm.stats = stats;
                    return phjobAlertResources.getLastRuns();
                }).then(function (runs) {
                    vm.runs = runs;
                    return phjobAlertResources.getQueueHealth();
                }).then(function (queueHealth) {
                    vm.queueHealth = queueHealth;
                });
            }

            function pollForRun(triggeredAt, count) {
                vm.isPollingRuns = true;

                refreshDashboard().then(function () {
                    const run = findTriggeredRun(triggeredAt);
                    const elapsedSeconds = Math.max(1, Math.round((new Date() - triggeredAt) / 1000));

                    if (run && run.FinishDate) {
                        vm.sendButtonState = "success";
                        vm.isPollingRuns = false;
                        vm.sendStatus = "Job alert run completed. The table has been refreshed.";
                        notificationsService.success("Job alert run completed");
                        pollPromise = $timeout(function () {
                            vm.sendButtonState = "init";
                        }, 2000);
                        return;
                    }

                    if (run) {
                        vm.sendStatus = "Job alert run is in progress. Refreshing table every 3 seconds. Elapsed: " + elapsedSeconds + "s.";
                    } else {
                        vm.sendStatus = "Job alert request was queued. Waiting for a run row to appear. Elapsed: " + elapsedSeconds + "s.";
                    }

                    if (count >= maxPolls) {
                        vm.sendButtonState = "init";
                        vm.isPollingRuns = false;
                        vm.sendStatus = "Still waiting for completion. The run may still be active; refresh the dashboard or check Umbraco logs.";
                        notificationsService.warning("Job alert run is still pending");
                        return;
                    }

                    pollPromise = $timeout(function () {
                        pollForRun(triggeredAt, count + 1);
                    }, pollIntervalMs);
                }, function () {
                    vm.sendButtonState = "error";
                    vm.isPollingRuns = false;
                    vm.sendStatus = "The dashboard could not refresh run status. Check Umbraco logs for details.";
                    notificationsService.error("Could not refresh job alert status");
                });
            }

            vm.sendAlerts = function () {

                if (!confirm("Are you sure you wish to trigger job alert sending?")) {
                    return;
                }

                cancelPolling();
                vm.sendButtonState = "busy";
                vm.isPollingRuns = true;
                vm.sendStatus = "Triggering job alert run...";
                const triggeredAt = new Date();

                phjobAlertResources.sendAlerts(vm.daysBack).then(function () {
                    vm.sendStatus = "Job alert run requested. Waiting for background processing to start.";
                    notificationsService.success("Job alert run requested");
                    pollForRun(triggeredAt, 0);
                }, function () {
                    vm.sendButtonState = "error";
                    vm.isPollingRuns = false;
                    vm.sendStatus = "The job alert request failed before it could be queued.";
                    notificationsService.error("Could not trigger job alert run");
                });
            };

            vm.showDevelopmentTools = function () {
                return vm.displayRunButton && vm.config && vm.config.EnvironmentName === "Development";
            };

            vm.canRunIntegrationSmokeTest = function () {
                return vm.showDevelopmentTools() && vm.config.SmtpIsLocalhost;
            };

            vm.seedRandomSubscriptions = function () {
                if (!vm.showDevelopmentTools()) {
                    return;
                }

                const count = Math.max(1, Math.min(500, parseInt(vm.seedCount, 10) || 1));
                if (!confirm("Create " + count + " random active job alert subscriptions?")) {
                    return;
                }

                vm.seedButtonState = "busy";
                vm.devToolStatus = "Creating random subscriptions...";

                phjobAlertResources.seedRandomSubscriptions(count).then(function (response) {
                    vm.seedButtonState = "success";
                    vm.devToolStatus = response.message || ("Created " + count + " random subscriptions.");
                    notificationsService.success(vm.devToolStatus);
                    vm.fetchStats();
                    $timeout(function () {
                        vm.seedButtonState = "init";
                    }, 2000);
                }, function () {
                    vm.seedButtonState = "error";
                    vm.devToolStatus = "Could not create random subscriptions.";
                    notificationsService.error(vm.devToolStatus);
                });
            };

            vm.runCleanup = function () {
                if (!vm.canRunIntegrationSmokeTest()) {
                    vm.devToolStatus = "Integration smoke test requires Umbraco SMTP host to be localhost.";
                    return;
                }

                if (!confirm("Run Job Alerts cleanup now?")) {
                    return;
                }

                vm.cleanupButtonState = "busy";
                vm.devToolStatus = "Running cleanup...";

                phjobAlertResources.runCleanup().then(function (response) {
                    vm.cleanupButtonState = "success";
                    vm.devToolStatus = response.message || "Cleanup complete.";
                    notificationsService.success("Job alert cleanup complete");
                    refreshDashboard();
                    $timeout(function () {
                        vm.cleanupButtonState = "init";
                    }, 2000);
                }, function () {
                    vm.cleanupButtonState = "error";
                    vm.devToolStatus = "Cleanup failed.";
                    notificationsService.error(vm.devToolStatus);
                });
            };

            vm.resetTables = function () {
                if (!vm.showDevelopmentTools()) {
                    return;
                }

                if (!confirm("Danger: this will permanently remove every Job Alert subscription, pending send, and run history row in this environment. Continue?")) {
                    return;
                }

                const confirmation = prompt("Type RESET JOB ALERTS to confirm the table reset.");
                if (confirmation !== "RESET JOB ALERTS") {
                    vm.devToolStatus = "Table reset cancelled. Confirmation phrase did not match.";
                    return;
                }

                vm.resetButtonState = "busy";
                vm.devToolStatus = "Resetting Job Alert tables...";

                phjobAlertResources.resetTables(confirmation).then(function (response) {
                    vm.resetButtonState = "success";
                    vm.devToolStatus = response.message || "Job Alert tables reset.";
                    notificationsService.success("Job Alert tables reset");
                    refreshDashboard();
                    $timeout(function () {
                        vm.resetButtonState = "init";
                    }, 2000);
                }, function () {
                    vm.resetButtonState = "error";
                    vm.devToolStatus = "Table reset failed.";
                    notificationsService.error(vm.devToolStatus);
                });
            };

            vm.runIntegrationSmokeTest = function () {
                if (!vm.showDevelopmentTools()) {
                    return;
                }

                const count = Math.max(3, Math.min(50, parseInt(vm.seedCount, 10) || 8));
                if (!confirm("Run a local integration smoke test with " + count + " seeded subscribers? This will hit the real Job Alert services and may send emails through your local SMTP setup.")) {
                    return;
                }

                vm.smokeButtonState = "busy";
                vm.devToolStatus = "Running integration smoke test...";

                phjobAlertResources.runIntegrationSmokeTest(count).then(function (response) {
                    vm.smokeButtonState = "success";
                    vm.devToolStatus = response.message || "Integration smoke test complete.";
                    notificationsService.success("Job alert smoke test complete");
                    refreshDashboard();
                    $timeout(function () {
                        vm.smokeButtonState = "init";
                    }, 2000);
                }, function () {
                    vm.smokeButtonState = "error";
                    vm.devToolStatus = "Integration smoke test failed. Check Umbraco logs for details.";
                    notificationsService.error(vm.devToolStatus);
                });
            };

            const unsubscribe = function (email) {
                phjobAlertResources.unsubscribeEmail(email).then(function (response) {

                    if (response.Success) {
                        notificationsService.success(response.Message);
                    }
                    else {
                        notificationsService.warning(response.Message);
                    }

                    vm.email = "";
                    vm.fetchStats();
                });
            };

            vm.submitEmail = function () {

                if (vm.email && confirm("Are you sure you want to unsubscribe " + vm.email + " from all job alerts?")) {
                    unsubscribe(vm.email);
                }
            }

            vm.fetchStats();
            vm.lastRuns();
            vm.fetchConfig();
            vm.fetchQueueHealth();

            $scope.$on("$destroy", function () {
                cancelPolling();
            });

        });
})();
