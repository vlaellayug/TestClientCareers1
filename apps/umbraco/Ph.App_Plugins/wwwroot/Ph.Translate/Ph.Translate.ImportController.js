(function () {
    'use strict';

    angular.module("umbraco")
        .controller("Ph.Translate.ImportController",
            function ($scope, phTranslateResources, notificationsService, phHub) {
                var vm = this;

                vm.file = null;
                vm.fileName = null;
                vm.overwrite = false;
                vm.preview = null;
                vm.result = null;
                vm.alert = null;
                vm.previewButtonState = "init";
                vm.importButtonState = "init";
                vm.isLoading = false;

                vm.onFileSelected = onFileSelected;
                vm.runPreview = runPreview;
                vm.runImport = runImport;
                vm.toggle = toggle;
                vm.canImport = canImport;
                vm.statusClass = statusClass;
                vm.statusLabel = statusLabel;

                InitHub();

                // Stashes the selected File and resets any previous preview/result.
                function onFileSelected(files) {
                    vm.file = (files && files.length) ? files[0] : null;
                    vm.fileName = vm.file ? vm.file.name : null;
                    vm.preview = null;
                    vm.result = null;
                    vm.previewButtonState = "init";
                    vm.importButtonState = "init";
                }

                function toggle() {
                    vm.overwrite = !vm.overwrite;
                    // Overwrite changes how existing items are classified, so the preview is now stale.
                    vm.preview = null;
                    vm.result = null;
                }

                function runPreview() {
                    if (!vm.file) {
                        notificationsService.warning("Please choose a CSV file first.");
                        return;
                    }

                    vm.previewButtonState = "busy";
                    vm.isLoading = true;
                    vm.result = null;

                    buildRequest().then(function (request) {
                        return phTranslateResources.previewImport(request);
                    }).then(function (response) {
                        vm.preview = response;
                        vm.isLoading = false;

                        if (!response.IsValid) {
                            vm.previewButtonState = "error";
                            notificationsService.error(response.Message);
                            return;
                        }

                        vm.previewButtonState = "success";
                    }, function () {
                        vm.isLoading = false;
                        vm.previewButtonState = "error";
                        notificationsService.error("Failed to preview the file.");
                    });
                }

                function runImport() {
                    if (!canImport()) {
                        return;
                    }

                    if (vm.overwrite) {
                        if (!window.confirm("You have chosen to overwrite existing dictionary items. Are you sure?")) {
                            return;
                        }
                    }

                    vm.importButtonState = "busy";
                    vm.isLoading = true;

                    buildRequest().then(function (request) {
                        return phTranslateResources.runImport(request);
                    }).then(function (response) {
                        vm.result = response;
                        vm.isLoading = false;

                        if (!response.IsValid) {
                            vm.importButtonState = "error";
                            notificationsService.error(response.Message);
                            return;
                        }

                        vm.importButtonState = "success";

                        if (response.ErrorCount > 0) {
                            notificationsService.warning(response.Message);
                        } else {
                            notificationsService.success(response.Message);
                        }
                    }, function () {
                        vm.isLoading = false;
                        vm.importButtonState = "error";
                        notificationsService.error("The import failed.");
                    });
                }

                // Reads the selected file as Base64 and builds the request payload.
                function buildRequest() {
                    return readFileAsBase64(vm.file).then(function (contentBase64) {
                        return {
                            FileName: vm.file.name,
                            ContentBase64: contentBase64,
                            Overwrite: vm.overwrite === true
                        };
                    });
                }

                function readFileAsBase64(file) {
                    return new Promise(function (resolve, reject) {
                        var reader = new FileReader();
                        reader.onload = function () {
                            var result = reader.result || "";
                            // Strip the "data:<mime>;base64," prefix.
                            var base64 = result.toString().split(",")[1] || "";
                            resolve(base64);
                        };
                        reader.onerror = reject;
                        reader.readAsDataURL(file);
                    });
                }

                // The Import button is enabled only after a valid preview with at least one addable row.
                function canImport() {
                    return vm.preview && vm.preview.IsValid && vm.preview.AddCount > 0;
                }

                // Maps a status to a coloured badge: green = add, red = error, amber = any skip.
                function statusClass(status) {
                    switch (status) {
                        case "Add": return "badge-success";
                        case "Error": return "badge-danger";
                        default: return "badge-warning";
                    }
                }

                // A friendlier label than the raw enum value.
                function statusLabel(status) {
                    switch (status) {
                        case "Add": return "Add";
                        case "Error": return "Invalid";
                        case "SkippedExists": return "Skip (exists)";
                        case "SkippedAction": return "Skip (action)";
                        case "SkippedIncomplete": return "Skip (incomplete)";
                        default: return status;
                    }
                }

                // Live progress alerts during import.
                function InitHub() {
                    phHub.initHub(function (hub) {
                        vm.hub = hub;
                        vm.hub.on('addAlert', function (data) {
                            vm.alert = data;
                        });
                        vm.hub.start();
                    });
                }
            });

    // Binds a file input change to a controller callback (ng-model does not bind file inputs).
    angular.module("umbraco")
        .directive("phFileChange", function () {
            return {
                restrict: "A",
                scope: { phFileChange: "&" },
                link: function (scope, element) {
                    element.on("change", function () {
                        scope.$apply(function () {
                            scope.phFileChange({ files: element[0].files });
                        });
                    });
                }
            };
        });
})();
