(function () {
    'use strict';

    // Job Grader Angular Controller

    angular.module("umbraco").controller("Ph.JobGrader.Controller",
        function ($route, $sce, notificationsService, phVacancyResources) {

            const vm = this;
            vm.isLoading = false;
            vm.responses = [];

            vm.totalVacancies = 0;
            vm.currentPage = 1;
            vm.totalPages = 1;
            vm.pageSize = 25;
            vm.searchJobs = "";
            vm.hasGrading = false;
            vm.graderButtonState = "init";
            vm.progressBar = 0;

            vm.criteria = {
                search: null,
                linter: true,
                readability: true,
                gender: true,
                sentiment: true
            };

            vm.settings = {
                ids: [],
                lint: true,
                readability: true,
                genderBias: true,
                sentiment: false
            };

            // Gets the vacancies and displays the table
            const getVacancies = function (callback) {
                vm.isLoading = true;
                vm.hasGrading = false;
                vm.graderButtonState = "busy";

                phVacancyResources.getVacancies(vm.currentPage, vm.pageSize, vm.searchJobs).then(function (data) {
                    vm.vacancies = data.Vacancies;
                    vm.isLoading = false;
                    vm.vacanciesTable = true;
                    vm.totalVacancies = data.TotalCount;
                    vm.itemCount = vm.vacancies.length;
                    vm.totalPages = Math.round(vm.totalVacancies / vm.pageSize);

                    if (callback) {
                        callback();
                    }

                    vm.graderButtonState = "init";
                });
            };

            vm.searchVacancies = function () {
                vm.currentPage = 1;
                getVacancies();
            }

            vm.clearSearchJobs = function () {
                vm.searchJobs = "";
                vm.currentPage = 1;
                getVacancies();
            }

            vm.gradeJobs = function () {
                vm.graderButtonState = "busy";
                vm.isLoading = true;
                vm.settings.ids = vm.vacancies.map(p => p.id);
                vm.progressBar = 0;

                phVacancyResources.getJobGraderRequests(vm.settings).then(function (response) {
                    const responsesCount = response.length;

                    let countdown = responsesCount;

                    for (let i = 0; i < responsesCount; i++) {
                        var request = response[i];

                        vm.progressBar = 1;

                        phVacancyResources.gradeJob(request).then(function (json) {
                            const result = JSON.parse(json);

                            let foundIndex = vm.vacancies.findIndex(x => x.id == result.id);
                            if (foundIndex === -1) {
                                foundIndex = vm.vacancies.findIndex(x => x.reference == result.id); // for GTS
                            }

                            var v = vm.vacancies[foundIndex];

                            if (v) {
                                v.grading = result;
                                vm.responses.push(result);
                            }

                            countdown--;
                            vm.progressBar = updateProgressBar(responsesCount, countdown);

                            if (countdown === 0) {
                                vm.isLoading = false;
                                vm.graderButtonState = "success";
                                vm.progressBar = 0;
                            }

                        }, function (response) {
                            console.error(response);
                            vm.isLoading = false;
                            vm.graderButtonState = "error";
                        });
                    };

                    vm.hasGrading = true;


                }, function (response) {
                    notificationsService.error("Error", "Could not load job grader data. Try again later.");
                    console.error(response);
                    vm.isLoading = false;
                    vm.graderButtonState = "error";
                });
            }

            vm.filterResults = function (job) {

                if (!job.grading) {
                    return true;
                }

                if (vm.settings.lint && vm.criteria.linter && job.grading.linter.result.ragScore !== "Green") {
                    return true;
                }

                if (vm.settings.readability && vm.criteria.readability && job.grading.readability.result.ragScore !== "Green") {
                    return true;
                }

                if (vm.settings.genderBias && vm.criteria.gender && job.grading.genderAnalysis.result.ragScore !== "Green") {
                    return true;
                }

                if (vm.settings.sentiment && vm.criteria.sentiment && job.grading.sentiment.result.ragScore !== "Green") {
                    return true;
                }

                return false;
            };

            vm.clearSearch = function () {
                vm.criteria.search = null;
            };

            vm.reload = function () {
                $route.reload();
            };

            vm.unsafe = function (html) {
                return $sce.trustAsHtml(html);
            }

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

            getVacancies();

            function updateProgressBar(responsesCount, countdown) {
                // Ensure responsesCount is not zero to avoid division by zero
                if (responsesCount === 0) {
                    return 100; // If there are no responses, consider progress as 100%
                }

                // Calculate the progress
                let progressBar = ((responsesCount - countdown) / responsesCount) * 100;

                // Optional: Round to two decimal places
                vm.progressBar = Math.round(progressBar * 100) / 100;

                return progressBar;
            }

        });


})();
