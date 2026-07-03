angular.module('umbraco').controller('Ph.Alumni.EditController', function ($scope, $routeParams, $location, alumniResource, notificationsService, overlayService) {
    $scope.loading = true;
    $scope.savingState = 'init';
    $scope.item = null;
    $scope.title = 'Alumni';
    $scope.availableTags = [];
    $scope.assignedTagKeys = {}; // map: tagKey -> true
    $scope.availableTeams = [];
    $scope.assignedTeamKeys = {}; // map: teamKey -> true

    // Full label map for display (badge, read-only text). Editable choices
    // are filtered separately below — see allowedTransitions.
    var allStatuses = [
        { value: 0, label: 'Pending approval' },
        { value: 1, label: 'Pending activation' },
        { value: 2, label: 'Active' },
        { value: 3, label: 'Locked out' },
        { value: 4, label: 'Disabled' }
    ];

    // Admin transitions allowed by AlumniAdminController.IsAllowedStatusTransition.
    // PendingApproval (0) and PendingActivation (1) are intentionally absent:
    // those states have side effects (audit / activation email / token /
    // password-set) that must happen through the dedicated workflow endpoints
    // (Access Requests > Approve / Reject and the public activation flow).
    // Keep this in sync with the C# whitelist on the server.
    var allowedTransitions = {
        2: [3, 4], // Active -> LockedOut | Disabled
        3: [2, 4], // LockedOut -> Active | Disabled
        4: [2, 3]  // Disabled -> Active | LockedOut
    };

    var statusLabels = {};
    var statusBadge = {
        0: 'ph-alumni-badge--pending',
        1: 'ph-alumni-badge--awaiting',
        2: 'ph-alumni-badge--active',
        3: 'ph-alumni-badge--locked',
        4: 'ph-alumni-badge--disabled'
    };
    allStatuses.forEach(function (o) { statusLabels[o.value] = o.label; });

    $scope.statusLabel = function (s) { return statusLabels[s] || ('Unknown (' + s + ')'); };
    $scope.statusBadgeClass = function (s) { return statusBadge[s] || ''; };

    // True when the current row is in a live state (Active / LockedOut /
    // Disabled) and the admin can pick a different status from the dropdown.
    // PendingApproval / PendingActivation rows are shown as read-only with
    // a hint pointing the admin at the right workflow endpoint.
    $scope.isStatusEditable = function () {
        if (!$scope.item) return false;
        return !!allowedTransitions[$scope.item.status];
    };

    // Options to render in the dropdown: the current status (identity / no-op)
    // plus any whitelisted target. Returns [] when the status is not editable
    // here — the template renders a read-only label in that case.
    $scope.getEditableStatusOptions = function () {
        if (!$scope.item) return [];
        var current = $scope.item.status;
        var targets = allowedTransitions[current];
        if (!targets) return [];
        var values = [current].concat(targets);
        return allStatuses.filter(function (o) { return values.indexOf(o.value) >= 0; });
    };

    // Hint copy for the read-only case. Tells the admin where the workflow
    // for this state actually lives.
    $scope.statusReadOnlyHint = function () {
        if (!$scope.item) return '';
        switch ($scope.item.status) {
            case 0: return 'Use the Access Requests tree to approve or reject this row.';
            case 1: return 'The alumni completes activation from the link in their email.';
            default: return '';
        }
    };

    function refreshTitle() {
        if (!$scope.item) { $scope.title = 'Alumni'; return; }
        var i = $scope.item;
        var named = (i.firstName || i.lastName) ? ((i.firstName || '') + ' ' + (i.lastName || '')).trim() : '';
        $scope.title = named || i.email || 'Alumni';
    }

    // Umbraco's tree-routed back-office URLs decompose as
    // /:section/:tree/edit/:id, so the trailing URL segment lands in
    // $routeParams.id regardless of what we named it in $location.path().
    var key = $routeParams.id;

    Promise.all([
        alumniResource.get(key),
        alumniResource.listAvailableTags(),
        alumniResource.getTagsForAlumni(key),
        alumniResource.listAvailableHistoricalTeams(),
        alumniResource.getHistoricalTeamsForAlumni(key)
    ]).then(function (results) {
        $scope.$apply(function () {
            $scope.item = results[0];
            refreshTitle();

            $scope.availableTags = (results[1] || []).slice();
            $scope.availableTags.sort(function (a, b) {
                return (a.name || '').localeCompare(b.name || '');
            });
            $scope.assignedTagKeys = {};
            (results[2] || []).forEach(function (t) { $scope.assignedTagKeys[t.key] = true; });

            $scope.availableTeams = (results[3] || []).slice();
            $scope.availableTeams.sort(function (a, b) {
                return (a.name || '').localeCompare(b.name || '');
            });
            $scope.assignedTeamKeys = {};
            (results[4] || []).forEach(function (t) { $scope.assignedTeamKeys[t.key] = true; });

            $scope.loading = false;
        });
    }, function (err) {
        $scope.$apply(function () {
            notificationsService.error('Error', 'Failed to load: ' + err);
            $scope.loading = false;
        });
    });

    $scope.toggleTag = function (tag) {
        if ($scope.assignedTagKeys[tag.key]) {
            delete $scope.assignedTagKeys[tag.key];
        } else {
            $scope.assignedTagKeys[tag.key] = true;
        }
    };

    $scope.isTagAssigned = function (tag) { return !!$scope.assignedTagKeys[tag.key]; };

    $scope.toggleTeam = function (team) {
        if ($scope.assignedTeamKeys[team.key]) {
            delete $scope.assignedTeamKeys[team.key];
        } else {
            $scope.assignedTeamKeys[team.key] = true;
        }
    };

    $scope.isTeamAssigned = function (team) { return !!$scope.assignedTeamKeys[team.key]; };

    $scope.save = function () {
        $scope.savingState = 'busy';
        var tagKeys = Object.keys($scope.assignedTagKeys);
        var teamKeys = Object.keys($scope.assignedTeamKeys);
        Promise.all([
            alumniResource.update(key, $scope.item),
            alumniResource.setTagsForAlumni(key, tagKeys),
            alumniResource.setHistoricalTeamsForAlumni(key, teamKeys)
        ]).then(function (results) {
            $scope.$apply(function () {
                $scope.item = results[0];
                refreshTitle();
                $scope.savingState = 'success';
                notificationsService.success('Saved', 'Alumni updated');
            });
        }, function (err) {
            $scope.$apply(function () {
                notificationsService.error('Error', 'Failed to save: ' + err);
                $scope.savingState = 'error';
            });
        });
    };

    $scope.back = function () { $location.path('/alumni/alumniMembers/list'); };

    $scope.deletingState = 'init';
    $scope.remove = function () {
        if (!$scope.item) return;
        var who = (($scope.item.firstName || '') + ' ' + ($scope.item.lastName || '')).trim()
            || $scope.item.email
            || 'this alumni';

        // Umbraco's overlayService is the standard back-office confirm
        // surface for destructive actions. Matches the "Reject and delete"
        // overlay used in access-requests-list.controller.js — confirmType
        // 'delete' renders the danger styling and the umb-button's busy
        // state is driven from the overlay so the spinner shows while the
        // API call is in flight.
        var overlay = {
            title: 'Delete ' + who,
            content: 'This permanently removes the alumni row, their tag assignments, and their historical-team links. Any existing bearer tokens stop working immediately. This cannot be undone.',
            confirmType: 'delete',
            submitButtonLabel: 'Delete',
            submitButtonStyle: 'danger',
            closeButtonLabel: 'Cancel',
            submitButtonState: 'init',
            close: function () { overlayService.close(); },
            submit: function () {
                overlay.submitButtonState = 'busy';
                $scope.deletingState = 'busy';
                // alumniResource.remove returns an Angular $q promise via
                // umbRequestHelper.resourcePromise, which auto-digests on
                // resolution. Do NOT wrap these handlers in $scope.$apply —
                // that re-enters the digest and throws $rootScope:inprog.
                // (The save() handler nearby uses $scope.$apply only because
                // it composes via native Promise.all, which doesn't digest.)
                alumniResource.remove(key).then(function () {
                    overlay.submitButtonState = 'success';
                    overlayService.close();
                    $scope.deletingState = 'success';
                    notificationsService.success('Deleted', who + ' removed.');
                    $location.path('/alumni/alumniMembers/list');
                }, function (err) {
                    overlay.submitButtonState = 'error';
                    $scope.deletingState = 'error';
                    notificationsService.error('Could not delete', extractMessage(err) || 'Unexpected error.');
                });
            }
        };
        overlayService.open(overlay);
    };

    function extractMessage(err) {
        if (!err) { return null; }
        if (typeof err === 'string') { return err; }
        if (err.message && typeof err.message === 'string') { return err.message; }
        if (err.data) {
            if (typeof err.data === 'string') { return err.data; }
            if (err.data.message) { return err.data.message; }
        }
        return null;
    }
});
