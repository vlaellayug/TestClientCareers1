(function () {
    'use strict';

    const vacanciesApiUrl = "/Umbraco/backoffice/Vacancies/";

    angular.module('umbraco.resources').factory('phVacancyResources', function ($http, umbRequestHelper) {
        return {
            getVacancies: function (page, pageSize, search) {
                return umbRequestHelper.resourcePromise(
                    $http.get(vacanciesApiUrl + "VacanciesApi/GetVacancies", {
                        params:
                        {
                            page: page,
                            pageSize: pageSize,
                            search: search
                        }
                    })
                );
            },
            getVacancyJson: function (id) {
                return umbRequestHelper.resourcePromise(
                    $http.get(vacanciesApiUrl + "VacanciesApi/GetAzureJobJsonById", {
                        params:
                        {
                            id: id
                        }
                    })
                );
            },
            getAtsVacancyJson: function (id) {
                return umbRequestHelper.resourcePromise(
                    $http.get(vacanciesApiUrl + "VacanciesApi/GetAtsJobJsonById", {
                        params:
                        {
                            id: id
                        }
                    })
                );
            },
            searchAtsVacancies: function (request) {
                return umbRequestHelper.resourcePromise(
                    $http.get(vacanciesApiUrl + "VacanciesApi/SearchAtsJobs", {
                        params: request,
                        paramsSerializer: function (params) {
                            return Object.keys(params)
                                .map(key => {
                                    if (Array.isArray(params[key])) {
                                        return params[key].map(value => `${encodeURIComponent(key)}=${encodeURIComponent(value)}`).join('&');
                                    }
                                    return `${encodeURIComponent(key)}=${encodeURIComponent(params[key])}`;
                                })
                                .join('&');
                        }
                    })
                );
            },
            getSupportsAtsVacancyJson: function () {
                return umbRequestHelper.resourcePromise(
                    $http.get(vacanciesApiUrl + "VacanciesApi/SupportsAtsJobJson")
                );
            },
            getAtsConfig: function () {
                return umbRequestHelper.resourcePromise(
                    $http.get(vacanciesApiUrl + "VacanciesApi/GetAtsConfig")
                );
            },
            getConfig: function () {
                return umbRequestHelper.resourcePromise(
                    $http.get(vacanciesApiUrl + "VacanciesApi/GetConfig")
                );
            },
            getSearchState: function () {
                return umbRequestHelper.resourcePromise(
                    $http.get(vacanciesApiUrl + "VacanciesApi/GetSearchState")
                );
            },
            updateVacancies: function (force, user, bypassSummarySkip) {
                return umbRequestHelper.resourcePromise(
                    $http.get(vacanciesApiUrl + "VacanciesApi/UpdateVacancies", {
                        params:
                        {
                            json: true,
                            forceUpdate: force,
                            bypassSummarySkip: bypassSummarySkip === true,
                            user: user
                        }
                    })
                );
            },
            getImportLog: function () {
                return umbRequestHelper.resourcePromise(
                    $http.get(vacanciesApiUrl + "VacanciesApi/GetImportLog")
                );
            },
            getImportLogHistory: function () {
                return umbRequestHelper.resourcePromise(
                    $http.get(vacanciesApiUrl + "VacanciesApi/GetImportLogHistory")
                );
            },
            getImportLogHistoryById: function (id) {
                return umbRequestHelper.resourcePromise(
                    $http.get(vacanciesApiUrl + "VacanciesApi/GetImportLogHistoryById", {
                        params:
                        {
                            id: id,
                        }
                    })
                );
            },
            getSupportsIntegrationData: function () {
                return umbRequestHelper.resourcePromise(
                    $http.get(vacanciesApiUrl + "VacanciesApi/SupportsIntegrationJson")
                );
            },
            getIntegrationData: function () {
                return umbRequestHelper.resourcePromise(
                    $http.get(vacanciesApiUrl + "VacanciesApi/GetIntegrationJson")
                );
            },
            getSupportsIntegrationChecks: function () {
                return umbRequestHelper.resourcePromise(
                    $http.get(vacanciesApiUrl + "VacanciesApi/SupportsIntegrationChecks")
                );
            },
            getIntegrationChecks: function () {
                return umbRequestHelper.resourcePromise(
                    $http.get(vacanciesApiUrl + "VacanciesApi/GetIntegrationChecks")
                );
            },
            getCustomFieldData: function () {
                return umbRequestHelper.resourcePromise(
                    $http.get(vacanciesApiUrl + "VacanciesApi/GetCustomFieldsJson")
                );
            },
            getSupportsApplications: function () {
                return umbRequestHelper.resourcePromise(
                    $http.get(vacanciesApiUrl + "VacanciesApi/SupportsApplications")
                );
            },
            getApplications: function (jobId, applicationId) {
                return umbRequestHelper.resourcePromise(
                    $http.get(vacanciesApiUrl + "VacanciesApi/GetApplications", {
                        params:
                        {
                            jobId: jobId,
                            applicationId: applicationId
                        }
                    })
                );
            },
            getCandidates: function (email, jobId) {
                return umbRequestHelper.resourcePromise(
                    $http.get(vacanciesApiUrl + "VacanciesApi/GetCandidates", {
                        params:
                        {
                            email: email,
                            jobId: jobId
                        }
                    })
                );
            },
            getRawAtsDownloadUrl: function () {
                return vacanciesApiUrl + "VacanciesDownload/DownloadRawAtsResponse";
            },
            getSupportsRawAtsDownload: function () {
                return umbRequestHelper.resourcePromise(
                    $http.get(vacanciesApiUrl + "VacanciesDownload/SupportsRawAtsResponse")
                );
            },
            getJobGraderRequests: function (query) {
                return umbRequestHelper.resourcePromise(
                    $http({
                        method: 'POST',
                        url: vacanciesApiUrl + "ContentGraderApi/GetJobsToGrade",
                        data: JSON.stringify(query)
                    })
                );
            },
            gradeJob: function (request) {
                return umbRequestHelper.resourcePromise(
                    $http({
                        method: 'POST',
                        url: vacanciesApiUrl + "ContentGraderApi/GradeContent",
                        data: JSON.stringify(request)
                    })
                );
            },
            regenerateLookups: function (request) {
                return umbRequestHelper.resourcePromise(
                    $http({
                        method: 'POST',
                        url: vacanciesApiUrl + "VacanciesApi/RegenerateLookups",
                        data: JSON.stringify(request)
                    })
                );
            },
            clearJobCache: function (request) {
                return umbRequestHelper.resourcePromise(
                    $http({
                        method: 'POST',
                        url: vacanciesApiUrl + "VacanciesApi/ClearJobCache",
                        data: JSON.stringify(request)
                    })
                );
            },
            verifyJobCache: function (request) {
                return umbRequestHelper.resourcePromise(
                    $http({
                        method: 'POST',
                        url: vacanciesApiUrl + "VacanciesApi/VerifyJobCache",
                        data: JSON.stringify(request)
                    })
                );
            },
            getJobCacheInfo: function (id) {
                return umbRequestHelper.resourcePromise(
                    $http.get(vacanciesApiUrl + "VacanciesApi/GetCacheInfo", {
                        params:
                        {
                            id: id
                        }
                    })
                );
            },
            deleteCachedJob: function (id) {
                return umbRequestHelper.resourcePromise(
                    $http({
                        method: 'POST',
                        url: vacanciesApiUrl + "VacanciesApi/DeleteCachedJob",
                        params:
                        {
                            id: id
                        }
                    })
                );
            },
            clearXmlCache: function (request) {
                return umbRequestHelper.resourcePromise(
                    $http({
                        method: 'POST',
                        url: vacanciesApiUrl + "VacanciesApi/ClearXmlCache",
                        data: JSON.stringify(request)
                    })
                );
            },
            clearGeoCache: function (request) {
                return umbRequestHelper.resourcePromise(
                    $http({
                        method: 'POST',
                        url: vacanciesApiUrl + "VacanciesApi/ClearGeoCache",
                        data: JSON.stringify(request)
                    })
                );
            },
            getIndexNames: function () {
                return umbRequestHelper.resourcePromise(
                    $http.get(vacanciesApiUrl + "AzureApi/GetIndexNames")
                );
            },
            createOrUpdateIndex: function (request) {
                return umbRequestHelper.resourcePromise(
                    $http({
                        method: 'POST',
                        url: vacanciesApiUrl + "AzureApi/CreateOrUpdateIndex",
                        data: JSON.stringify(request)
                    })
                );
            },
            getIndexDetails: function (request) {
                return umbRequestHelper.resourcePromise(
                    $http({
                        method: 'POST',
                        url: vacanciesApiUrl + "AzureApi/GetIndexDetails",
                        data: JSON.stringify(request)
                    })
                );
            },
            getIndexStats: function (request) {
                return umbRequestHelper.resourcePromise(
                    $http({
                        method: 'POST',
                        url: vacanciesApiUrl + "AzureApi/GetIndexStats",
                        data: JSON.stringify(request)
                    })
                );
            },
            dropIndex: function (request) {
                return umbRequestHelper.resourcePromise(
                    $http({
                        method: 'POST',
                        url: vacanciesApiUrl + "AzureApi/DropIndex",
                        data: JSON.stringify(request)
                    })
                );
            },
            getServiceStats: function () {
                return umbRequestHelper.resourcePromise(
                    $http.get(vacanciesApiUrl + "AzureApi/GetServiceStats")
                );
            },
            getIndexCapacity: function () {
                return umbRequestHelper.resourcePromise(
                    $http.get(vacanciesApiUrl + "AzureApi/GetIndexCapacity")
                );
            },
            getGtsTenants: function () {
                return umbRequestHelper.resourcePromise(
                    $http.get(vacanciesApiUrl + "GtsApi/GetTenants")
                );
            },
            getGtsCompanies: function () {
                return umbRequestHelper.resourcePromise(
                    $http.get(vacanciesApiUrl + "GtsApi/GetCompanies")
                );
            },
            createGtsTenant: function (externalId) {
                return umbRequestHelper.resourcePromise(
                    $http.post(vacanciesApiUrl + "GtsApi/CreateTenant?externalId=" + externalId)
                );
            },
            createGtsCompany: function (company) {
                return umbRequestHelper.resourcePromise(
                    $http({
                        method: 'POST',
                        url: vacanciesApiUrl + "GtsApi/CreateCompany",
                        data: JSON.stringify(company)
                    })
                );
            },
            deleteGtsTenant: function (tenantId) {
                return umbRequestHelper.resourcePromise(
                    $http.post(vacanciesApiUrl + "GtsApi/DeleteTenant?tenantId=" + tenantId)
                );
            },
            deleteGtsCompany: function (companyId) {
                return umbRequestHelper.resourcePromise(
                    $http.post(vacanciesApiUrl + "GtsApi/DeleteCompany?companyId=" + companyId)
                );
            },
            deleteGtsVacancies: function () {
                return umbRequestHelper.resourcePromise(
                    $http.post(vacanciesApiUrl + "GtsApi/DeleteVacancies")
                );
            },
            getApplicationLogDashboardData: function (daysBack) {
                return umbRequestHelper.resourcePromise(
                    $http.get(vacanciesApiUrl + "VacanciesApi/GetApplicationLogDashboardData", {
                        params: { daysBack: daysBack }
                    })
                );
            },
            searchApplicationLogs: function (status, jobId, jobRef, errorCode, submissionGroupId, langCode, errorMessage, fromDate, toDate, daysBack, page, pageSize, upstreamStatus) {
                return umbRequestHelper.resourcePromise(
                    $http.get(vacanciesApiUrl + "VacanciesApi/SearchApplicationLogs", {
                        params: {
                            status: status,
                            jobId: jobId,
                            jobRef: jobRef,
                            errorCode: errorCode,
                            submissionGroupId: submissionGroupId,
                            langCode: langCode,
                            errorMessage: errorMessage,
                            fromDate: fromDate,
                            toDate: toDate,
                            daysBack: daysBack,
                            page: page,
                            pageSize: pageSize,
                            upstreamStatus: upstreamStatus
                        }
                    })
                );
            },
            getMonthlyTotals: function () {
                return umbRequestHelper.resourcePromise(
                    $http.get(vacanciesApiUrl + "VacanciesApi/GetMonthlyTotals")
                );
            },
            getCurrentMonthTotals: function () {
                return umbRequestHelper.resourcePromise(
                    $http.get(vacanciesApiUrl + "VacanciesApi/GetCurrentMonthTotals")
                );
            },
            getMonthlyErrors: function (year, month) {
                return umbRequestHelper.resourcePromise(
                    $http.get(vacanciesApiUrl + "VacanciesApi/GetMonthlyErrors", {
                        params: { year: year, month: month }
                    })
                );
            },
            getApplicationLogErrorCodes: function () {
                return umbRequestHelper.resourcePromise(
                    $http.get(vacanciesApiUrl + "VacanciesApi/GetApplicationLogErrorCodes")
                );
            },
            getApplicationLogLanguageCodes: function () {
                return umbRequestHelper.resourcePromise(
                    $http.get(vacanciesApiUrl + "VacanciesApi/GetApplicationLogLanguageCodes")
                );
            },
            exportLogs: function (search) {
                return $http.get(vacanciesApiUrl + "VacanciesApi/ExportLogs", {
                    params: search,
                    responseType: 'blob'
                });
            }
        };
    });
})();