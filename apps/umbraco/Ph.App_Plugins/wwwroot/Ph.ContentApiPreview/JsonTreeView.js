(function () {
    'use strict';

    /**
     * @ngdoc directive
     * @name phJsonTree
     * @description
     * Interactive JSON tree viewer with collapsible/expandable nodes.
     *
     * Usage:
     * <ph-json-tree data="vm.jsonData" initial-depth="2" control="vm.treeControl"></ph-json-tree>
     *
     * Then in controller: vm.treeControl.expandAll() or vm.treeControl.collapseAll()
     */
    angular.module('umbraco').directive('phJsonTree', function () {
        return {
            restrict: 'E',
            scope: {
                data: '=',
                initialDepth: '@',
                control: '='
            },
            template: '<div class="ph-json-tree-root"></div>',
            link: function (scope, element) {
                const container = element.find('.ph-json-tree-root');
                const defaultDepth = parseInt(scope.initialDepth, 10) || 2;
                let nodeStates = {};
                let nodeIdCounter = 0;

                // Initialize control object if provided
                if (scope.control) {
                    scope.control.expandAll = function () {
                        setAllStates(true);
                        render();
                    };
                    scope.control.collapseAll = function () {
                        nodeStates = {};
                        render();
                    };
                }

                scope.$watch('data', function (newVal) {
                    if (newVal !== undefined) {
                        nodeStates = {};
                        nodeIdCounter = 0;
                        render();
                    }
                }, true);

                function setAllStates(expanded) {
                    collectAllNodeIds(scope.data, '');
                    Object.keys(nodeStates).forEach(function (key) {
                        nodeStates[key] = expanded;
                    });
                }

                function collectAllNodeIds(obj, path) {
                    if (obj === null || obj === undefined) return;

                    if (Array.isArray(obj)) {
                        nodeStates[path] = true;
                        obj.forEach(function (item, index) {
                            collectAllNodeIds(item, path + '[' + index + ']');
                        });
                    } else if (typeof obj === 'object') {
                        nodeStates[path] = true;
                        Object.keys(obj).forEach(function (key) {
                            collectAllNodeIds(obj[key], path + '.' + key);
                        });
                    }
                }

                function render() {
                    container.empty();
                    if (scope.data === undefined || scope.data === null) {
                        return;
                    }
                    const html = renderValue(scope.data, 0, '');
                    container.html(html);
                    bindEvents();
                }

                function renderValue(value, depth, path) {
                    if (value === null) {
                        return '<span class="ph-json-null">null</span>';
                    }

                    if (value === undefined) {
                        return '<span class="ph-json-null">undefined</span>';
                    }

                    const type = typeof value;

                    if (type === 'boolean') {
                        return '<span class="ph-json-boolean">' + value + '</span>';
                    }

                    if (type === 'number') {
                        return '<span class="ph-json-number">' + value + '</span>';
                    }

                    if (type === 'string') {
                        const escaped = escapeHtml(value);
                        return '<span class="ph-json-string">"' + escaped + '"</span>';
                    }

                    if (Array.isArray(value)) {
                        return renderArray(value, depth, path);
                    }

                    if (type === 'object') {
                        return renderObject(value, depth, path);
                    }

                    return '<span>' + escapeHtml(String(value)) + '</span>';
                }

                function renderArray(arr, depth, path) {
                    if (arr.length === 0) {
                        return '<span class="ph-json-bracket">[]</span>';
                    }

                    const nodeId = 'node-' + (nodeIdCounter++);
                    const isExpanded = nodeStates[path] !== undefined ? nodeStates[path] : depth < defaultDepth;
                    nodeStates[path] = isExpanded;

                    let html = '<span class="ph-json-toggle" data-path="' + escapeAttr(path) + '" data-node="' + nodeId + '">';
                    html += isExpanded ? '&#9660;' : '&#9654;';
                    html += '</span>';
                    html += '<span class="ph-json-bracket">[</span>';

                    if (!isExpanded) {
                        html += '<span class="ph-json-summary">' + arr.length + ' item' + (arr.length !== 1 ? 's' : '') + '</span>';
                        html += '<span class="ph-json-bracket">]</span>';
                        return html;
                    }

                    html += '<div class="ph-json-children" id="' + nodeId + '">';

                    arr.forEach(function (item, index) {
                        const itemPath = path + '[' + index + ']';
                        html += '<div class="ph-json-item">';
                        html += '<span class="ph-json-index">' + index + ': </span>';
                        html += renderValue(item, depth + 1, itemPath);
                        if (index < arr.length - 1) {
                            html += '<span class="ph-json-comma">,</span>';
                        }
                        html += '</div>';
                    });

                    html += '</div>';
                    html += '<span class="ph-json-bracket">]</span>';

                    return html;
                }

                function renderObject(obj, depth, path) {
                    const keys = Object.keys(obj);

                    if (keys.length === 0) {
                        return '<span class="ph-json-bracket">{}</span>';
                    }

                    const nodeId = 'node-' + (nodeIdCounter++);
                    const isExpanded = nodeStates[path] !== undefined ? nodeStates[path] : depth < defaultDepth;
                    nodeStates[path] = isExpanded;

                    let html = '<span class="ph-json-toggle" data-path="' + escapeAttr(path) + '" data-node="' + nodeId + '">';
                    html += isExpanded ? '&#9660;' : '&#9654;';
                    html += '</span>';
                    html += '<span class="ph-json-bracket">{</span>';

                    if (!isExpanded) {
                        html += '<span class="ph-json-summary">' + keys.length + ' propert' + (keys.length !== 1 ? 'ies' : 'y') + '</span>';
                        html += '<span class="ph-json-bracket">}</span>';
                        return html;
                    }

                    html += '<div class="ph-json-children" id="' + nodeId + '">';

                    keys.forEach(function (key, index) {
                        const keyPath = path + '.' + key;
                        html += '<div class="ph-json-item">';
                        html += '<span class="ph-json-key">"' + escapeHtml(key) + '"</span>';
                        html += '<span class="ph-json-colon">: </span>';
                        html += renderValue(obj[key], depth + 1, keyPath);
                        if (index < keys.length - 1) {
                            html += '<span class="ph-json-comma">,</span>';
                        }
                        html += '</div>';
                    });

                    html += '</div>';
                    html += '<span class="ph-json-bracket">}</span>';

                    return html;
                }

                function bindEvents() {
                    container.find('.ph-json-toggle').off('click').on('click', function (e) {
                        e.stopPropagation();
                        const $toggle = angular.element(this);
                        const path = $toggle.attr('data-path');

                        nodeStates[path] = !nodeStates[path];
                        render();
                    });
                }

                function escapeHtml(str) {
                    if (typeof str !== 'string') return str;
                    return str
                        .replace(/&/g, '&amp;')
                        .replace(/</g, '&lt;')
                        .replace(/>/g, '&gt;')
                        .replace(/"/g, '&quot;')
                        .replace(/'/g, '&#039;');
                }

                function escapeAttr(str) {
                    if (typeof str !== 'string') return str;
                    return str.replace(/"/g, '&quot;');
                }
            }
        };
    });
})();
