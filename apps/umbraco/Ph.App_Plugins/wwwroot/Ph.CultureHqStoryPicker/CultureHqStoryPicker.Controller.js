function CultureHqStoryPickerController($scope, phCultureHqStoriesResource) {

    // Single mode (one story, stored as a single { id, snapshot } object) vs multi mode
    // (an ordered array of selections). Driven by the "singleMode" prevalue on the Data Type.
    var cfg = $scope.model.config || {};
    $scope.single = cfg.singleMode === true || cfg.singleMode === "1" || cfg.singleMode === 1;

    // Normalise the persisted value to the shape this mode expects. Guards against a Data
    // Type being switched between modes after content was already saved.
    if ($scope.single) {
        if (angular.isArray($scope.model.value)) {
            $scope.model.value = $scope.model.value.length ? $scope.model.value[0] : null;
        }
    } else if (!angular.isArray($scope.model.value)) {
        // A lone object is kept as a single entry; anything else becomes an empty array.
        $scope.model.value = ($scope.model.value && $scope.model.value.id) ? [$scope.model.value] : [];
    }

    // Search state.
    $scope.search = { query: '' };
    $scope.results = [];
    $scope.loading = false;
    $scope.errorMessage = null;
    $scope.nextCursor = null;
    $scope.hasMore = false;
    var lastQuery = '';

    // Drag-to-reorder the selected stories (multi mode only). ng-model binding keeps
    // model.value (and therefore the persisted order) in sync as items move.
    $scope.sortableOptions = {
        axis: 'y',
        containment: 'parent',
        cursor: 'move',
        items: '> .ph-chq-selected__item',
        tolerance: 'pointer'
    };

    $scope.isSelected = function (id) {
        if ($scope.single) {
            return !!$scope.model.value && $scope.model.value.id === id;
        }
        return $scope.model.value.some(function (s) { return s.id === id; });
    };

    // Toggle a result in/out of the selection. Single mode replaces (or clears) the one
    // selection; multi mode appends/removes, preserving order. The full story is snapshotted.
    $scope.toggle = function (story) {
        if ($scope.single) {
            $scope.model.value = $scope.isSelected(story.id) ? null : { id: story.id, snapshot: story };
            return;
        }
        var index = indexOfSelected(story.id);
        if (index >= 0) {
            $scope.model.value.splice(index, 1);
        } else {
            $scope.model.value.push({ id: story.id, snapshot: story });
        }
    };

    // Clear the current selection. Single mode nulls the value; multi mode removes by index.
    $scope.remove = function (index) {
        if ($scope.single) {
            $scope.model.value = null;
        } else {
            $scope.model.value.splice(index, 1);
        }
    };

    $scope.runSearch = function () {
        lastQuery = $scope.search.query;
        $scope.results = [];
        $scope.nextCursor = null;
        $scope.hasMore = false;
        load(null);
    };

    $scope.loadMore = function () {
        if ($scope.hasMore && $scope.nextCursor) {
            load($scope.nextCursor);
        }
    };

    function indexOfSelected(id) {
        for (var i = 0; i < $scope.model.value.length; i++) {
            if ($scope.model.value[i].id === id) { return i; }
        }
        return -1;
    }

    function load(cursor) {
        $scope.loading = true;
        $scope.errorMessage = null;

        phCultureHqStoriesResource.search(lastQuery, 20, cursor).then(function (data) {
            $scope.loading = false;

            // The proxy always responds 200 with an { ok } envelope. A downstream failure
            // (bad token, rate limit, invalid organisation, server error) comes back as
            // ok:false with a friendly message rather than an auth-shaped status code, so
            // it never trips the back-office login redirect.
            if (!data || data.ok === false) {
                $scope.errorMessage = (data && data.message)
                    ? data.message
                    : 'Unable to load Employee stories. Please try again.';
                return;
            }

            $scope.results = $scope.results.concat(data.stories || []);
            $scope.nextCursor = data.pagination ? data.pagination.nextCursor : null;
            $scope.hasMore = data.pagination ? data.pagination.hasMore : false;
        }, function () {
            // Transport-level failure (the proxy itself was unreachable / errored).
            $scope.loading = false;
            $scope.errorMessage = 'Unable to load Employee stories. Please try again.';
        });
    }

    // Load the latest approved stories on open so the picker isn't empty.
    $scope.runSearch();
}

angular.module("umbraco").controller("Ph.CultureHqStoryPickerController", CultureHqStoryPickerController);
