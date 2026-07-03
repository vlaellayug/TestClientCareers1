(function () {
    "use strict";

    // Keep in sync with EnhancedLink.ReservedFieldKeys (C#). Compared lower-cased.
    var RESERVED_KEYS = ["route", "querystring", "title", "target", "destinationid", "destinationtype", "linktype"];

    function FieldsController($scope) {
        var vm = this;

        $scope.model.value = angular.isArray($scope.model.value) ? $scope.model.value : [];
        vm.items = $scope.model.value;
        vm.fieldTypes = ["dropdown"];

        vm.addField = function () {
            vm.items.push({ key: "", label: "", type: "dropdown", options: [], required: false, default: "" });
        };
        vm.removeField = function (index) { vm.items.splice(index, 1); };

        vm.addOption = function (field) {
            if (!angular.isArray(field.options)) { field.options = []; }
            field.options.push({ value: "", label: "" });
        };
        vm.removeOption = function (field, index) { field.options.splice(index, 1); };

        vm.keyWarning = function (field, index) {
            var key = (field.key || "").trim();
            if (!key) { return ""; }
            if (RESERVED_KEYS.indexOf(key.toLowerCase()) !== -1) { return "Reserved key — choose another."; }
            var dup = vm.items.some(function (f, i) { return i !== index && (f.key || "").trim() === key; });
            return dup ? "Duplicate key." : "";
        };
    }

    angular.module("umbraco")
        .controller("Ph.EnhancedLinkPicker.FieldsController", FieldsController);
})();
