(function () {
    'use strict';

    angular.module("umbraco").controller("Ph.Init.UserCleanup.Controller",
        function ($http, $window, notificationsService, overlayService, editorService) {

            var vm = this;

            vm.loading = true;
            vm.error = null;
            vm.users = [];
            vm.filteredUsers = [];
            vm.deletableCount = 0;
            vm.isLocalhost = false;

            vm.filters = {
                showDeletableOnly: false,
                search: ''
            };

            // Check if running on localhost
            function checkLocalhost() {
                var hostname = $window.location.hostname;
                vm.isLocalhost = (hostname === 'localhost' || hostname === '127.0.0.1' || hostname.startsWith('localhost:'));

                if (vm.isLocalhost) {
                    loadUsers();
                } else {
                    vm.loading = false;
                }
            }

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
                if (!user.canDelete) {
                    notificationsService.warning("Cannot Delete", "This user has critical references and cannot be deleted. Use 'Details' to reassign references first.");
                    return;
                }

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
            checkLocalhost();
        });
})();
