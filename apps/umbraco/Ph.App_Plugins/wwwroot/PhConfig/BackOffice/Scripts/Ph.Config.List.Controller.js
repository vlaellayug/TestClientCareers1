(function () {
    'use strict';
    angular.module("umbraco").controller("Ph.Config.List.Controller",
        function ($routeParams, navigationService, notificationsService, editorService, overlayService, phConfigResources) {

            let vm = this;
            vm.isOffline = false;
            vm.environment = $routeParams.id;
            navigationService.syncTree({ tree: $routeParams.tree, path: [], forceReload: false });

            // gets the settings and binds them

            vm.getSettings = function () {

                vm.isLoading = true;
                phConfigResources.getConfigSettings(vm.environment).then(function (data) {
                    vm.settings = data.Settings;
                    vm.isLoading = false;
                });
            };

            vm.getSettings();

            // opens the edit dialog

            vm.edit = function (id, env) {
                const editor = {
                    view: "/App_Plugins/PhConfig/BackOffice/configTree/edit.html",
                    id: id,
                    env: env,
                    environment: vm.environment,
                    size: "medium",
                    submit: function () {
                        editorService.close();
                    },
                    close: function () {
                        editorService.close();
                    },
                    refreshTable: function () {
                        vm.getSettings();
                    }
                };
                editorService.open(editor);
            };

            // opens the create dialog

            vm.create = function () {
                const editor = {
                    view: "/App_Plugins/PhConfig/BackOffice/configTree/create.html",
                    environment: vm.environment,
                    size: "medium",
                    submit: function () {
                        editorService.close();
                    },
                    close: function () {
                        editorService.close();
                    },
                    refreshTable: function () {
                        vm.getSettings();
                    }
                };
                editorService.open(editor);
            };

            vm.createFile = function () {
                const editor = {
                    view: "/App_Plugins/PhConfig/BackOffice/configTree/createFile.html",
                    environment: vm.environment,
                    size: "medium",
                    submit: function () {
                        editorService.close();
                    },
                    close: function () {
                        editorService.close();
                    },
                    refreshTable: function () {
                        vm.getSettings();
                    }
                };
                editorService.open(editor);
            };

            vm.copy = function (id, env) {
                const editor = {
                    view: "/App_Plugins/PhConfig/BackOffice/configTree/copy.html",
                    id: id,
                    sourceEnv: env,
                    size: "small",
                    submit: function () {
                        editorService.close();
                    },
                    close: function () {
                        editorService.close();
                    },
                    refreshTable: function () {
                        vm.getSettings();
                    }
                };
                editorService.open(editor);
            };

            vm.importJson = function () {
                const editor = {
                    view: "/App_Plugins/PhConfig/BackOffice/configTree/import.html",
                    environment: vm.environment,
                    size: "large",
                    submit: function () {
                        editorService.close();
                    },
                    close: function () {
                        editorService.close();
                    },
                    refreshTable: function () {
                        vm.getSettings();
                    }
                };
                editorService.open(editor);
            };

            // deletes a key with confirmation

            vm.delete = function (id, env) {

                let message;

                if (!vm.environment) {
                    message = `Are you sure you want to permanently delete the <strong>global</strong> key:<br><strong>${id}</strong> ?`;
                }
                else {
                    message = `Are you sure you want to permanently delete the <strong>${vm.environment}</strong> key:<br><strong>${id}</strong> ?`;
                }

                openConfirmOverlay(message, "Confirm Deletion", null, function () {

                    openConfirmOverlay(message, "Are you really sure?", null, function () {
                        vm.isLoading = true;

                        phConfigResources.deleteSetting(id, env)
                            .then(function (response) {
                                vm.isLoading = false;

                                if (response.Success) {
                                    notificationsService.success(response.Message);
                                }
                                else {
                                    notificationsService.error(response.Message);
                                }

                                vm.getSettings();
                            });
                    });
                });
            }

            // Reloads the settings (not currently used)

            vm.reload = function () {
                phConfigResources.reload().then(function (success) {

                    if (success) {
                        notificationsService.success("Reloaded configuration from database...");
                        vm.getSettings();
                    }
                    else {
                        notificationsService.error("Couldn't reload configuration from database.");
                    }
                });
            }

            // Stops the application and takes the site offline

            vm.stopApplication = function () {
                openConfirmOverlay("Are you <em>really</em> sure you want to stop the appplication? It will be taken off line and be down for <strong>everyone</strong>.<br><br>It won't restart until you make a fresh request. When it restarts any changed settings will be reloaded.", "Confirm Stop Application", null, function () {

                    openConfirmOverlay("Taking the application offline takes it offline for <em>everyone</em>. You will need to <strong>manually</strong> make a new request to the URL to restart it and it will take time to come back up.", "Are you really sure?", null, function () {
                        vm.isLoading = true;
                        vm.isOffline = true;
                        phConfigResources.stopApplication();
                    });
                });
            }

            function openConfirmOverlay(content, title, confirmType, doMethod) {

                const options = {
                    title: title,
                    content: content,
                    disableBackdropClick: true,
                    disableEscKey: true,
                    confirmType: confirmType,
                    submit: function () {
                        overlayService.close();
                        doMethod();
                    }
                };

                overlayService.confirm(options);
            }

        });
})();
