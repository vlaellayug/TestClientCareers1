(function () {
    'use strict';
    angular.module("umbraco").controller("Ph.Scripts.Controller",
        function (phScriptsResources, notificationsService, editorService) {

            var vm = this;

            vm.loading = true;
            vm.error = null;
            vm.lastUpdated = null;
            vm.pages = [];
            vm.filtered = [];
            vm.classifications = [];
            vm.selectedClassification = '';
            vm.keyword = '';

            vm.editNode = function (nodeId) {
                if (!nodeId) {
                    return;
                }

                editorService.contentEditor({
                    id: nodeId,
                    submit: function () {
                        editorService.close();
                        vm.refresh();
                    },
                    close: function () {
                        editorService.close();
                    }
                });
            };

            vm.refresh = function () {
                vm.loading = true;
                vm.error = null;
                loadData();
            };

            vm.applyFilters = function () {
                var keyword = (vm.keyword || '').toLowerCase().trim();
                var classification = vm.selectedClassification || '';

                vm.filtered = vm.pages.reduce(function (acc, page) {
                    var scripts = page.Scripts.filter(function (script) {
                        var classMatch = !classification || script.ClassificationCode === classification;
                        var keywordMatch = !keyword ||
                            page.PageName.toLowerCase().indexOf(keyword) > -1 ||
                            (script.Description || '').toLowerCase().indexOf(keyword) > -1;
                        return classMatch && keywordMatch;
                    });

                    if (scripts.length > 0) {
                        acc.push({
                            NodeId: page.NodeId,
                            PageName: page.PageName,
                            Url: page.Url,
                            IsGlobal: page.IsGlobal,
                            Scripts: scripts
                        });
                    }

                    return acc;
                }, []);
            };

            vm.clearFilters = function () {
                vm.keyword = '';
                vm.selectedClassification = '';
                vm.applyFilters();
            };

            vm.selectClassification = function (code) {
                vm.selectedClassification = vm.selectedClassification === code ? '' : code;
                vm.applyFilters();
            };

            vm.totalScripts = function () {
                return vm.pages.reduce(function (sum, p) { return sum + p.Scripts.length; }, 0);
            };

            vm.filteredScriptCount = function () {
                return vm.filtered.reduce(function (sum, p) { return sum + p.Scripts.length; }, 0);
            };

            vm.positionClass = function (position) {
                var p = (position || '').toLowerCase();
                if (p.indexOf('head') > -1) return 'sc-pill sc-pill-head';
                if (p.indexOf('footer') > -1) return 'sc-pill sc-pill-footer';
                if (p.indexOf('body') > -1) return 'sc-pill sc-pill-body';
                return 'sc-pill';
            };

            function buildClassifications(configured) {
                // Start from the full list of cookie categories configured in the back-office
                // so an editor sees a chip for every category, even ones with no scripts yet.
                var byCode = {};
                vm.classifications = [];
                (configured || []).forEach(function (c) {
                    var code = c.Code || '';
                    var entry = { count: 0, name: c.Name, code: code };
                    byCode[code || '__none__'] = entry;
                    vm.classifications.push(entry);
                });

                // Layer in counts from the actual scripts, adding any orphan classifications
                // (e.g. "[Not Configured]" or codes that no longer match a category).
                vm.pages.forEach(function (page) {
                    page.Scripts.forEach(function (script) {
                        var key = script.ClassificationCode || '__none__';
                        var entry = byCode[key];
                        if (!entry) {
                            entry = { count: 0, name: script.Classification, code: script.ClassificationCode || '' };
                            byCode[key] = entry;
                            vm.classifications.push(entry);
                        }
                        entry.count++;
                    });
                });

                vm.classifications.sort(function (a, b) { return a.name.localeCompare(b.name); });
            }

            function loadData() {
                phScriptsResources.getScripts().then(function (data) {
                    var payload = data || {};
                    vm.pages = payload.Pages || [];
                    vm.lastUpdated = new Date();
                    buildClassifications(payload.Classifications);
                    vm.applyFilters();
                    vm.loading = false;
                }, function (error) {
                    vm.loading = false;
                    var msg = (error && error.data && (error.data.Message || error.data.message)) ||
                              (error && error.statusText) || 'Unable to load scripts.';
                    vm.error = msg;
                    notificationsService.error('Failed to load scripts: ' + msg);
                });
            }

            loadData();
        });
})();
