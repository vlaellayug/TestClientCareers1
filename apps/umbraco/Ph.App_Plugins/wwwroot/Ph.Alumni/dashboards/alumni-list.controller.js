angular.module('umbraco').controller('Ph.Alumni.ListController', function ($scope, $location, alumniResource, notificationsService) {
    $scope.loading = false;
    $scope.searchText = '';
    $scope.pageIndex = 0;
    $scope.pageSize = 25;
    $scope.items = [];
    $scope.total = 0;
    $scope.queryMs = 0;
    $scope.totalPages = 1;
    $scope.jumpPage = 1;

    var statusLabels = {
        0: 'Pending approval',
        1: 'Pending activation',
        2: 'Active',
        3: 'Locked out',
        4: 'Disabled'
    };

    var statusBadge = {
        0: 'ph-alumni-badge--pending',
        1: 'ph-alumni-badge--awaiting',
        2: 'ph-alumni-badge--active',
        3: 'ph-alumni-badge--locked',
        4: 'ph-alumni-badge--disabled'
    };

    $scope.statusLabel = function (s) { return statusLabels[s] || ('Unknown (' + s + ')'); };
    $scope.statusBadgeClass = function (s) { return statusBadge[s] || ''; };

    $scope.load = function () {
        $scope.loading = true;
        alumniResource.list($scope.pageIndex, $scope.pageSize, $scope.searchText).then(function (data) {
            $scope.items = data.items;
            $scope.total = data.totalItems;
            $scope.queryMs = data.queryMs;
            $scope.totalPages = Math.max(1, Math.ceil(data.totalItems / $scope.pageSize));
            $scope.loading = false;
        }, function (err) {
            notificationsService.error('Error', 'Failed to load: ' + err);
            $scope.loading = false;
        });
    };

    $scope.search = function () { $scope.pageIndex = 0; $scope.load(); };

    $scope.clear = function () {
        $scope.searchText = '';
        $scope.pageIndex = 0;
        $scope.load();
    };

    $scope.next = function () {
        if (($scope.pageIndex + 1) < $scope.totalPages) {
            $scope.pageIndex++;
            $scope.load();
        }
    };

    $scope.prev = function () {
        if ($scope.pageIndex > 0) {
            $scope.pageIndex--;
            $scope.load();
        }
    };

    $scope.first = function () {
        if ($scope.pageIndex !== 0) {
            $scope.pageIndex = 0;
            $scope.load();
        }
    };

    $scope.last = function () {
        var lastIndex = Math.max(0, $scope.totalPages - 1);
        if ($scope.pageIndex !== lastIndex) {
            $scope.pageIndex = lastIndex;
            $scope.load();
        }
    };

    $scope.goToPage = function (oneBasedPage) {
        var n = parseInt(oneBasedPage, 10);
        if (isNaN(n) || n < 1) { return; }
        var clamped = Math.min(n, $scope.totalPages) - 1;
        if (clamped !== $scope.pageIndex) {
            $scope.pageIndex = clamped;
            $scope.load();
        }
    };

    $scope.edit = function (item) {
        $location.path('/alumni/alumniMembers/edit/' + item.key);
    };

    $scope.$watch('pageIndex', function (newVal) {
        $scope.jumpPage = (newVal || 0) + 1;
    });

    $scope.load();
});
