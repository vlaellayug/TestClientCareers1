angular.module('umbraco').controller('Ph.Alumni.AccessRequestsListController', function (
    $scope,
    alumniAccessRequestResource,
    notificationsService,
    editorService,
    overlayService
) {
    $scope.loading = true;
    $scope.requests = [];          // raw rows from the API
    $scope.visibleRequests = [];   // post-filter + post-sort, what the table renders
    // ng-if on the toolbar creates a child scope, so bind through an object
    // ("always use a dot") to avoid primitives being shadowed by the child.
    $scope.model = {
        searchInput: '',       // bound to the textbox (draft)
        appliedSearch: ''      // last value that recompute used
    };
    $scope.sortDesc = true;        // newest first

    function recompute() {
        var q = ($scope.model.appliedSearch || '').toLowerCase();
        var arr = $scope.requests.slice();
        if (q) {
            arr = arr.filter(function (r) {
                return ((r.email || '') + ' ' + (r.firstName || '') + ' ' + (r.lastName || '') + ' ' + (r.lastPosition || ''))
                    .toLowerCase().indexOf(q) >= 0;
            });
        }
        arr.sort(function (a, b) {
            var da = a.createdAt || '';
            var db = b.createdAt || '';
            if (da === db) { return 0; }
            return $scope.sortDesc ? (da < db ? 1 : -1) : (da < db ? -1 : 1);
        });
        $scope.visibleRequests = arr;
    }

    $scope.search = function () {
        $scope.model.appliedSearch = ($scope.model.searchInput || '').trim();
        recompute();
    };
    $scope.clearSearch = function () {
        $scope.model.searchInput = '';
        $scope.model.appliedSearch = '';
        recompute();
    };
    $scope.toggleSort = function () {
        $scope.sortDesc = !$scope.sortDesc;
        recompute();
    };

    function load() {
        $scope.loading = true;
        alumniAccessRequestResource.listPending(0, 200).then(function (data) {
            $scope.requests = (data && data.items) || [];
            recompute();
            $scope.loading = false;
        }, function (err) {
            notificationsService.error('Error', 'Failed to load: ' + err);
            $scope.loading = false;
        });
    }

    function removeFromList(r) {
        var idx = $scope.requests.indexOf(r);
        if (idx >= 0) { $scope.requests.splice(idx, 1); }
    }

    function label(r) {
        return (r.firstName || r.email) + (r.lastName ? (' ' + r.lastName) : '');
    }

    // umbRequestHelper wraps non-2xx responses so the rejected promise's
    // arg is either a string, an Error, or the response body (object).
    // Pull the human-readable message out of all three shapes so the
    // notification toast doesn't read "[object Object]".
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

    // Confirm overlays stack on top of the detail flyout (we do NOT close
    // the flyout when the overlay opens). The submit handler keeps the
    // overlay open while the API call is in flight and toggles
    // submitButtonState ('busy' / 'error') so the umb-button shows a
    // spinner. Both overlay + flyout close on success; on cancel we close
    // only the overlay so the editor stays open and the reviewer can
    // re-read the details before deciding.
    function confirmApprove(r) {
        var who = label(r);
        var overlay = {
            title: 'Approve ' + who,
            content: who + ' will receive an activation email with a one-time link to set their password.',
            confirmType: 'positive',
            submitButtonLabel: 'Approve',
            submitButtonStyle: 'success',
            closeButtonLabel: 'Cancel',
            submitButtonState: 'init',
            close: function () { overlayService.close(); },
            submit: function () {
                overlay.submitButtonState = 'busy';
                alumniAccessRequestResource.approve(r.key).then(function () {
                    overlay.submitButtonState = 'success';
                    overlayService.close();
                    editorService.close();
                    notificationsService.success('Approved', who + ' will receive an activation email shortly.');
                    removeFromList(r);
                }, function (err) {
                    overlay.submitButtonState = 'error';
                    notificationsService.error('Could not approve', extractMessage(err) || 'Unexpected error.');
                });
            }
        };
        overlayService.open(overlay);
    }

    function confirmReject(r) {
        var who = label(r);
        var overlay = {
            title: 'Reject and delete ' + who,
            content: 'The submission will be deleted entirely (no PII is kept for declined requests). This cannot be undone.',
            confirmType: 'delete',
            submitButtonLabel: 'Reject and delete',
            submitButtonStyle: 'danger',
            closeButtonLabel: 'Cancel',
            submitButtonState: 'init',
            close: function () { overlayService.close(); },
            submit: function () {
                overlay.submitButtonState = 'busy';
                alumniAccessRequestResource.reject(r.key).then(function () {
                    overlay.submitButtonState = 'success';
                    overlayService.close();
                    editorService.close();
                    notificationsService.success('Rejected', 'Request from ' + who + ' deleted.');
                    removeFromList(r);
                }, function (err) {
                    overlay.submitButtonState = 'error';
                    notificationsService.error('Could not reject', extractMessage(err) || 'Unexpected error.');
                });
            }
        };
        overlayService.open(overlay);
    }

    // editorService.open opens a Umbraco side-flyout that hosts a custom
    // view (umb-editor-view markup). The view exposes its action via
    // model.submit({action}); we route it to a confirm overlay (which
    // stacks on top of the flyout) so the reviewer has a final guardrail
    // against accidental clicks.
    $scope.openDetail = function (r) {
        editorService.open({
            view: '/App_Plugins/Ph.Alumni/dashboards/access-request-detail.html',
            size: 'small',
            title: 'Access request — ' + label(r),
            request: r,
            submit: function (overlayModel) {
                if (overlayModel && overlayModel.action === 'approve') {
                    confirmApprove(r);
                } else if (overlayModel && overlayModel.action === 'reject') {
                    confirmReject(r);
                }
            },
            close: function () { editorService.close(); }
        });
    };

    load();
});
