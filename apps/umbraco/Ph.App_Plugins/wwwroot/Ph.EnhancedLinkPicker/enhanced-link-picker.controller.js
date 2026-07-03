(function () {
    "use strict";

    // Field-type registry: maps a field definition's `type` to how its control behaves.
    // Add a new entry (e.g. "checkbox") to support a new field type — the row loop is unchanged.
    var fieldTypes = {
        dropdown: {
            edit: function (ctx, item, def) {
                ctx.editorService.open({
                    title: def.label || "Choose",
                    view: "/App_Plugins/Ph.EnhancedLinkPicker/field-dropdown.overlay.html",
                    size: "small",
                    options: angular.isArray(def.options) ? def.options : [],
                    selected: item.fields ? item.fields[def.key] : null,
                    choose: function (opt) {
                        ensureFields(item)[def.key] = opt.value;
                        ctx.editorService.close();
                    },
                    clear: function () {
                        if (item.fields) { delete item.fields[def.key]; }
                        ctx.editorService.close();
                    },
                    close: function () { ctx.editorService.close(); }
                });
            },
            display: function (item, def) {
                var value = item.fields ? item.fields[def.key] : null;
                if (!value) { return def.label || ""; }
                var opts = angular.isArray(def.options) ? def.options : [];
                var match = opts.filter(function (o) { return o.value === value; })[0];
                return match ? match.label : value;
            },
            hasValue: function (item, def) {
                return !!(item.fields && item.fields[def.key]);
            }
        }
    };

    function ensureFields(item) {
        if (!item.fields) { item.fields = {}; }
        return item.fields;
    }

    function EnhancedLinkPickerController($scope, editorService, entityResource) {
        var vm = this;
        var config = $scope.model.config || {};
        vm.fields = angular.isArray(config.fields) ? config.fields : [];
        var maxNumber = parseInt(config.maxNumber, 10) || 0;
        var minNumber = parseInt(config.minNumber, 10) || 0;
        var ctx = { editorService: editorService };

        function toBool(value) { return value === true || value === "1" || value === 1 || value === "true"; }

        $scope.model.value = angular.isArray($scope.model.value) ? $scope.model.value : [];
        vm.value = $scope.model.value;

        // Match Umbraco's MultiUrlPicker: the server-resolved url is culture-invariant (resolved
        // with the default culture), so reload document link urls client-side to reflect the
        // culture currently being edited.
        (function reloadDocumentUrls() {
            var ids = [];
            vm.value.forEach(function (item) {
                if (item.udi && item.udi.indexOf("/document/") > 0 && ids.indexOf(item.udi) < 0) {
                    ids.push(item.udi);
                    item.url = null;
                }
            });
            if (ids.length) {
                entityResource.getUrlsByIds(ids, "Document").then(function (urlMap) {
                    Object.keys(urlMap).forEach(function (udi) {
                        vm.value
                            .filter(function (item) { return item.udi === udi; })
                            .forEach(function (item) { item.url = urlMap[udi]; });
                    });
                });
            }
        })();

        vm.sortableOptions = { axis: "y", cursor: "move", handle: ".ph-elp__handle", tolerance: "pointer" };

        vm.canAdd = function () { return maxNumber <= 0 || vm.value.length < maxNumber; };

        vm.fieldDisplay = function (item, def) {
            var ft = fieldTypes[def.type];
            return ft ? ft.display(item, def) : "";
        };
        vm.fieldHasValue = function (item, def) {
            var ft = fieldTypes[def.type];
            return ft ? ft.hasValue(item, def) : false;
        };
        vm.editField = function (item, def) {
            var ft = fieldTypes[def.type];
            if (ft) { ft.edit(ctx, item, def); }
        };

        vm.hasLink = function (item) { return !!(item.name || item.nodeName || item.url || item.udi); };
        vm.linkName = function (item) { return item.name || item.nodeName || item.url || ""; };
        vm.linkUrl = function (item) { return (item.name || item.nodeName) ? (item.url || "") : ""; };

        vm.showRequiredWarning = function () {
            return vm.fields.some(function (def) {
                return toBool(def.required) && vm.value.some(function (item) {
                    return !(item.fields && item.fields[def.key]);
                });
            });
        };
        vm.minNumberDisplay = minNumber;
        vm.showMinWarning = function () { return minNumber > 0 && vm.value.length < minNumber; };

        vm.add = function () {
            if (!vm.canAdd()) { return; }
            var row = { name: "", target: "", udi: "", url: "", queryString: "", fields: {} };
            vm.fields.forEach(function (def) {
                if (def.default) { row.fields[def.key] = def.default; }
            });
            vm.value.push(row);
        };

        vm.remove = function (index) { vm.value.splice(index, 1); };

        vm.pickLink = function (item) {
            var currentTarget = (item.udi || item.url)
                ? { name: item.name, url: item.url, target: item.target, udi: item.udi, queryString: item.queryString }
                : null;
            editorService.linkPicker({
                currentTarget: currentTarget,
                size: config.overlaySize,
                hideAnchor: toBool(config.hideAnchor),
                ignoreUserStartNodes: toBool(config.ignoreUserStartNodes),
                submit: function (model) {
                    var target = model.target || {};
                    item.name = target.name;
                    item.url = target.url;
                    item.target = target.target;
                    item.udi = target.udi;
                    item.queryString = target.queryString;
                    editorService.close();
                },
                close: function () { editorService.close(); }
            });
        };
    }

    angular.module("umbraco")
        .controller("Ph.EnhancedLinkPicker.Controller", EnhancedLinkPickerController);
})();
