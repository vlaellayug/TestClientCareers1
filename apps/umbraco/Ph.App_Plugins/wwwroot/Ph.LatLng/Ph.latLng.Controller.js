(function () {
    'use strict';

    // Basic property editor for adding a lat/lng value

    angular.module("umbraco")
        .controller("Ph.LatLng.Controller",
            function ($scope) {

                $scope.lat = null;
                $scope.lng = null;
                $scope.latValid = true;
                $scope.lngVaLid = true;

                $scope.valueChanged = function () {
                    $scope.latValid = $scope.lat != null && ($scope.lat >= -90 && $scope.lat <= 90);
                    $scope.lngValid = $scope.lng != null && ($scope.lng >= -180 && $scope.lng <= 180);

                    if ($scope.latValid && $scope.lngValid) {
                        $scope.model.value = $scope.lat + "," + $scope.lng;
                    }
                    else {
                        $scope.model.value = null;
                    }
                }

                if ($scope.model.value) {

                    const vals = $scope.model.value.split(',');

                    if (vals && vals.length === 2) {
                        $scope.lat = vals[0];
                        $scope.lng = vals[1];
                    }
                    else {
                        $scope.model.value = null;
                    }

                    $scope.valueChanged();
                }

            });
})();