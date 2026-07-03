(function () {
    'use strict';

    angular.module("umbraco").controller("Ph.UserCleanup.Controller",
        function ($http, notificationsService, overlayService, editorService) {

            var vm = this;

            vm.loading = true;
            vm.error = null;
            vm.users = [];
            vm.filteredUsers = [];
            vm.deletableCount = 0;

            vm.filters = {
                showDeletableOnly: false,
                search: ''
            };

            // Load disabled users only
            function loadUsers() {
                vm.loading = true;
                vm.error = null;

                $http.get("/umbraco/backoffice/phusers/UserReferencesApi/GetDisabledUsersWithReferences")
                    .then(function (response) {
                        vm.users = response.data;
                        vm.applyFilters();
                        vm.loading = false;
                    })
                    .catch(function (error) {
                        vm.error = "Failed to load users: " + (error.data?.message || error.statusText || "Unknown error");
                        vm.loading = false;
                    });
            }

            // Apply filters to the user list
            vm.applyFilters = function () {
                vm.filteredUsers = vm.users.filter(function (user) {
                    // Filter by deletable status
                    if (vm.filters.showDeletableOnly && !user.canDelete) {
                        return false;
                    }

                    // Filter by search term
                    if (vm.filters.search) {
                        var searchLower = vm.filters.search.toLowerCase();
                        var nameMatch = (user.name || '').toLowerCase().indexOf(searchLower) !== -1;
                        var emailMatch = (user.email || '').toLowerCase().indexOf(searchLower) !== -1;
                        var usernameMatch = (user.username || '').toLowerCase().indexOf(searchLower) !== -1;
                        if (!nameMatch && !emailMatch && !usernameMatch) {
                            return false;
                        }
                    }

                    return true;
                });

                // Update deletable count
                vm.deletableCount = vm.users.filter(function (u) { return u.canDelete; }).length;
            };

            // View detailed references for a user
            vm.viewDetails = function (user) {
                $http.get("/umbraco/backoffice/phusers/UserReferencesApi/GetUserReferences?userId=" + user.id)
                    .then(function (response) {
                        var details = response.data;

                        var editor = {
                            title: "References for " + user.name,
                            view: "/App_Plugins/Ph.Dashboard.UserCleanup/userCleanupDetails.html",
                            size: "large",
                            details: details,
                            onReassigned: function () {
                                // Update the user in the list
                                user.criticalReferenceCount = 0;
                                user.canDelete = true;
                                vm.applyFilters();
                            },
                            close: function () {
                                editorService.close();
                            }
                        };
                        editorService.open(editor);
                    })
                    .catch(function (error) {
                        notificationsService.error("Error", "Failed to load user details: " + (error.data?.message || error.statusText));
                    });
            };

            // Confirm and delete a user
            vm.confirmDelete = function (user) {
                overlayService.confirmDelete({
                    title: "Delete User",
                    content: "Are you sure you want to permanently delete '" + user.name + "' (" + user.email + ")? This action cannot be undone.",
                    close: function () {
                        overlayService.close();
                    },
                    submit: function () {
                        vm.deleteUser(user);
                        overlayService.close();
                    }
                });
            };

            // Delete a user
            vm.deleteUser = function (user) {
                $http.delete("/umbraco/backoffice/phusers/UserReferencesApi/DeleteUser?userId=" + user.id)
                    .then(function (response) {
                        notificationsService.success("Success", response.data.message);
                        // Remove from local list
                        var index = vm.users.indexOf(user);
                        if (index > -1) {
                            vm.users.splice(index, 1);
                        }
                        vm.applyFilters();
                    })
                    .catch(function (error) {
                        notificationsService.error("Error", error.data?.message || "Failed to delete user");
                    });
            };

            // Initialize
            loadUsers();
        });

    // Details panel controller
    angular.module("umbraco").controller("Ph.UserCleanupDetails.Controller",
        function ($http, notificationsService, editorService, overlayService) {

            var vm = this;

            vm.model = null;
            vm.activeUsers = [];
            vm.selectedTargetUser = null;
            vm.loadingUsers = false;
            vm.reassigning = false;

            vm.init = function (model) {
                vm.model = model;
                // Auto-load active users if user has critical references
                if (!model.details.canDelete) {
                    vm.loadActiveUsers();
                }
            };

            vm.loadActiveUsers = function () {
                vm.loadingUsers = true;
                vm.selectedTargetUser = null;

                $http.get("/umbraco/backoffice/phusers/UserReferencesApi/GetActiveUsersForReassignment?excludeUserId=" + vm.model.details.userId)
                    .then(function (response) {
                        vm.activeUsers = response.data;
                        vm.loadingUsers = false;
                    })
                    .catch(function (error) {
                        notificationsService.error("Error", "Failed to load users: " + (error.data?.message || error.statusText));
                        vm.loadingUsers = false;
                    });
            };

            vm.confirmReassign = function () {
                if (!vm.selectedTargetUser) return;

                overlayService.confirm({
                    title: "Confirm Reassignment",
                    content: "Are you sure you want to reassign all " + vm.model.details.criticalReferenceCount + " critical reference(s) from '" + vm.model.details.userName + "' to '" + vm.selectedTargetUser.name + "'?\n\nThis will transfer content ownership, version history, and audit log entries. This action cannot be undone.",
                    confirmButtonStyle: "warning",
                    close: function () {
                        overlayService.close();
                    },
                    submit: function () {
                        overlayService.close();
                        vm.doReassign();
                    }
                });
            };

            vm.doReassign = function () {
                vm.reassigning = true;

                $http.post("/umbraco/backoffice/phusers/UserReferencesApi/ReassignReferences?userId=" + vm.model.details.userId + "&reassignToUserId=" + vm.selectedTargetUser.id)
                    .then(function (response) {
                        vm.reassigning = false;
                        notificationsService.success("Success", response.data.message);

                        // Update the model to reflect that user can now be deleted
                        vm.model.details.canDelete = true;
                        vm.model.details.criticalReferenceCount = 0;

                        // Update references counts to 0 for critical tables
                        angular.forEach(vm.model.details.references, function (ref) {
                            if (ref.isCritical) {
                                ref.count = 0;
                            }
                        });

                        // Notify parent to refresh the list
                        if (vm.model.onReassigned) {
                            vm.model.onReassigned();
                        }
                    })
                    .catch(function (error) {
                        vm.reassigning = false;
                        notificationsService.error("Error", error.data?.message || "Failed to reassign references");
                    });
            };

            vm.viewReferenceData = function (ref) {
                if (ref.count === 0) return;

                $http.get("/umbraco/backoffice/phusers/UserReferencesApi/GetReferenceData?userId=" + vm.model.details.userId + "&tableName=" + ref.tableName)
                    .then(function (response) {
                        var editor = {
                            title: ref.tableName + " - " + ref.description,
                            view: "/App_Plugins/Ph.Dashboard.UserCleanup/referenceDataModal.html",
                            size: "large",
                            referenceData: response.data,
                            close: function () {
                                editorService.close();
                            }
                        };
                        editorService.open(editor);
                    })
                    .catch(function (error) {
                        notificationsService.error("Error", "Failed to load reference data: " + (error.data?.message || error.statusText));
                    });
            };

            vm.isDate = function (value) {
                if (!value) return false;
                if (typeof value === 'string' && /^\d{4}-\d{2}-\d{2}T/.test(value)) {
                    return true;
                }
                return false;
            };
        });

    // Reference data modal controller
    angular.module("umbraco").controller("Ph.ReferenceDataModal.Controller",
        function () {
            var vm = this;

            vm.model = null;

            vm.init = function (model) {
                vm.model = model;
            };

            vm.isDate = function (value) {
                if (!value) return false;
                if (typeof value === 'string' && /^\d{4}-\d{2}-\d{2}T/.test(value)) {
                    return true;
                }
                return false;
            };
        });
})();
