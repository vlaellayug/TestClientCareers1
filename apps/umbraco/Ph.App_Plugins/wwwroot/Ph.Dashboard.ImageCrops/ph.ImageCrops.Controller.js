(function () {
    'use strict';

    // Dashboard controller
    angular.module("umbraco").controller("Ph.ImageCrops.Controller",
        function (phImageCropsResources, notificationsService, overlayService) {

            var vm = this;

            vm.loading = true;
            vm.stats = {};
            vm.failedJobs = [];
            vm.processingJobs = [];
            vm.lastUpdated = null;
            vm.retryingStates = {};
            vm.regeneratingAll = false;
            vm.regeneratingScoped = false;
            vm.aliasGroups = [];       // [{ alias, count, dimensions: [{width,height,selected}], selected, partial }]
            vm.aliasesLoading = true;
            vm.expandedGroup = null;

            vm.refresh = function () {
                vm.loading = true;
                loadData();
            };

            vm.retryJob = function (mediaId) {
                vm.retryingStates[mediaId] = 'busy';

                phImageCropsResources.retryJob(mediaId).then(function () {
                    vm.retryingStates[mediaId] = 'success';
                    notificationsService.success("Job queued for retry");
                    loadData();
                }, function (error) {
                    vm.retryingStates[mediaId] = 'error';
                    notificationsService.error("Failed to retry job: " + (error.data || error.message || 'Unknown error'));
                });
            };

            vm.getProcessingDuration = function (processingStartedUtc) {
                if (!processingStartedUtc) return 'Unknown';

                var started = new Date(processingStartedUtc);
                var now = new Date();
                var diffMs = now - started;
                var diffMins = Math.floor(diffMs / 60000);
                var diffHours = Math.floor(diffMins / 60);
                var diffDays = Math.floor(diffHours / 24);

                if (diffDays > 0) {
                    return diffDays + (diffDays === 1 ? ' day' : ' days');
                } else if (diffHours > 0) {
                    return diffHours + (diffHours === 1 ? ' hour' : ' hours');
                } else if (diffMins > 0) {
                    return diffMins + (diffMins === 1 ? ' minute' : ' minutes');
                } else {
                    return 'just now';
                }
            };

            function openConfirmOverlay(content, confirmType, doMethod) {
                var options = {
                    title: 'Confirmation',
                    content: content,
                    disableBackdropClick: true,
                    disableEscKey: true,
                    confirmType: confirmType,
                    submit: function () {
                        overlayService.close();
                        doMethod();
                    }
                };

                overlayService.confirm(options);
            }

            function allDimsSelected(group) {
                return group.dimensions.length > 0 && group.dimensions.every(function (d) { return d.selected; });
            }

            function anyDimSelected(group) {
                return group.dimensions.some(function (d) { return d.selected; });
            }

            function syncGroupState(group) {
                var all = allDimsSelected(group);
                var any = anyDimSelected(group);
                group.selected = all;
                group.partial = any && !all;
            }

            vm.toggleAlias = function (group) {
                var turnOn = !allDimsSelected(group);
                group.dimensions.forEach(function (d) { d.selected = turnOn; });
                syncGroupState(group);
            };

            vm.toggleDimension = function (group, dim, $event) {
                if ($event) $event.stopPropagation();
                dim.selected = !dim.selected;
                syncGroupState(group);
            };

            vm.toggleExpanded = function (group, $event) {
                if ($event) $event.stopPropagation();
                vm.expandedGroup = (vm.expandedGroup === group) ? null : group;
            };

            vm.isExpanded = function (group) {
                return vm.expandedGroup === group;
            };

            vm.closeExpanded = function () {
                vm.expandedGroup = null;
            };

            vm.selectAllInGroup = function (group) {
                group.dimensions.forEach(function (d) { d.selected = true; });
                syncGroupState(group);
            };

            vm.selectNoneInGroup = function (group) {
                group.dimensions.forEach(function (d) { d.selected = false; });
                syncGroupState(group);
            };

            vm.selectAllAliases = function () {
                vm.aliasGroups.forEach(function (g) {
                    g.dimensions.forEach(function (d) { d.selected = true; });
                    syncGroupState(g);
                });
            };

            vm.selectNoAliases = function () {
                vm.aliasGroups.forEach(function (g) {
                    g.dimensions.forEach(function (d) { d.selected = false; });
                    syncGroupState(g);
                });
            };

            // Emit compact tokens: if every dimension in a group is selected,
            // send bare alias; otherwise send one "Alias:WxH" per selected dimension.
            vm.selectedTokens = function () {
                var tokens = [];
                vm.aliasGroups.forEach(function (g) {
                    if (!anyDimSelected(g)) return;
                    if (allDimsSelected(g)) {
                        tokens.push(g.alias);
                    } else {
                        g.dimensions.forEach(function (d) {
                            if (d.selected) tokens.push(g.alias + ':' + d.width + 'x' + d.height);
                        });
                    }
                });
                return tokens;
            };

            vm.selectedCount = function () {
                return vm.aliasGroups.filter(anyDimSelected).length;
            };

            vm.selectedDimensionCount = function () {
                return vm.aliasGroups.reduce(function (sum, g) {
                    return sum + g.dimensions.filter(function (d) { return d.selected; }).length;
                }, 0);
            };

            vm.totalDimensionCount = function () {
                return vm.aliasGroups.reduce(function (sum, g) { return sum + (g.count || 0); }, 0);
            };

            vm.groupSelectedCount = function (group) {
                return group.dimensions.filter(function (d) { return d.selected; }).length;
            };

            vm.regenerateAll = function () {
                openConfirmOverlay('This will queue all image media items for full crop regeneration. Continue?', 'warning', function () {
                    vm.regeneratingAll = true;

                    phImageCropsResources.regenerateAllMedia().then(function (response) {
                        vm.regeneratingAll = false;
                        notificationsService.success(buildQueuedMessage(response, null));
                        loadData();
                    }, function (error) {
                        vm.regeneratingAll = false;
                        notificationsService.error("Failed to queue media items: " + extractError(error));
                    });
                });
            };

            vm.regenerateSelected = function () {
                var tokens = vm.selectedTokens();
                if (tokens.length === 0) {
                    notificationsService.warning("Select at least one crop to regenerate.");
                    return;
                }

                var summary = tokens.length <= 6
                    ? tokens.join(", ")
                    : tokens.slice(0, 6).join(", ") + " and " + (tokens.length - 6) + " more";

                var message = "This will queue all image media items for regeneration of the selected crop"
                    + (tokens.length === 1 ? "" : "s") + ": " + summary + ". Continue?";

                openConfirmOverlay(message, 'warning', function () {
                    vm.regeneratingScoped = true;

                    phImageCropsResources.regenerateAllMediaWithCrops(tokens).then(function (response) {
                        vm.regeneratingScoped = false;
                        notificationsService.success(buildQueuedMessage(response, tokens));
                        loadData();
                    }, function (error) {
                        vm.regeneratingScoped = false;
                        notificationsService.error("Failed to queue media items: " + extractError(error));
                    });
                });
            };

            function buildQueuedMessage(response, tokens) {
                var message = response.queuedCount + " image"
                    + (response.queuedCount === 1 ? "" : "s")
                    + " queued for ";

                if (tokens && tokens.length) {
                    message += tokens.length === 1
                        ? ("'" + tokens[0] + "' regeneration")
                        : (tokens.length + " crop regenerations");
                } else {
                    message += "regeneration";
                }

                if (response.skippedCount > 0) {
                    message += " (" + response.skippedCount + " already pending/processing)";
                }
                return message;
            }

            function extractError(error) {
                if (error.data && error.data.error) return error.data.error;
                return error.data || error.message || 'Unknown error';
            }

            function loadAliases() {
                vm.aliasesLoading = true;
                phImageCropsResources.getCropAliases().then(function (data) {
                    vm.aliasGroups = (data || []).map(function (g) {
                        var dimensions = (g.dimensions || []).map(function (d) {
                            return { width: d.width, height: d.height, selected: false };
                        });
                        return {
                            alias: g.alias,
                            count: g.count,
                            dimensions: dimensions,
                            selected: false,
                            partial: false
                        };
                    });
                    vm.expandedGroup = null;
                    vm.aliasesLoading = false;
                }, function () {
                    vm.aliasesLoading = false;
                });
            }

            function loadData() {
                phImageCropsResources.getStats().then(function (data) {
                    vm.stats = data;
                    vm.lastUpdated = new Date();
                });

                phImageCropsResources.getFailed(50).then(function (data) {
                    vm.failedJobs = data;
                });

                phImageCropsResources.getProcessing(50).then(function (data) {
                    vm.processingJobs = data;
                    vm.loading = false;
                });
            }

            loadAliases();
            loadData();
        });

    // Media crops detail controller (for media item view)
    angular.module("umbraco").controller("Ph.ImageCrops.MediaDetail.Controller",
        function ($scope, phImageCropsResources, notificationsService, editorState, navigationService) {

            var vm = this;

            vm.loading = true;
            vm.crops = [];
            vm.status = null;
            vm.regeneratingStates = {};
            vm.regeneratingAll = false;

            vm.close = function () {
                navigationService.hideDialog();
            };

            vm.regenerateCrop = function (cropAlias) {
                vm.regeneratingStates[cropAlias] = 'busy';

                var mediaId = editorState.current.id;
                phImageCropsResources.regenerateCrop(mediaId, cropAlias).then(function (response) {
                    vm.regeneratingStates[cropAlias] = 'success';
                    notificationsService.success("Crop '" + cropAlias + "' regenerated successfully");

                    // Reset state after a short delay
                    setTimeout(function () {
                        vm.regeneratingStates[cropAlias] = null;
                        loadData();
                    }, 1000);
                }, function (error) {
                    vm.regeneratingStates[cropAlias] = 'error';
                    var errorMsg = error.data && error.data.error ? error.data.error : (error.data || error.message || 'Unknown error');
                    notificationsService.error("Failed to regenerate crop: " + errorMsg);

                    // Reset error state after delay
                    setTimeout(function () {
                        vm.regeneratingStates[cropAlias] = null;
                    }, 3000);
                });
            };

            vm.regenerateAll = function () {
                vm.regeneratingAll = true;

                // Set all individual crops to busy state
                vm.crops.forEach(function (crop) {
                    vm.regeneratingStates[crop.alias] = 'busy';
                });

                var mediaId = editorState.current.id;
                phImageCropsResources.regenerateAllCrops(mediaId).then(function (response) {
                    vm.regeneratingAll = false;

                    // Set all individual crops to success state
                    vm.crops.forEach(function (crop) {
                        vm.regeneratingStates[crop.alias] = 'success';
                    });

                    notificationsService.success("All crops regenerated successfully");

                    // Reset states and reload data after a short delay
                    setTimeout(function () {
                        vm.crops.forEach(function (crop) {
                            vm.regeneratingStates[crop.alias] = null;
                        });
                        loadData();
                    }, 1000);
                }, function (error) {
                    vm.regeneratingAll = false;

                    // Set all individual crops to error state
                    vm.crops.forEach(function (crop) {
                        vm.regeneratingStates[crop.alias] = 'error';
                    });

                    var errorMsg = error.data && error.data.error ? error.data.error : (error.data || error.message || 'Unknown error');
                    notificationsService.error("Failed to regenerate crops: " + errorMsg);

                    // Reset error states after delay
                    setTimeout(function () {
                        vm.crops.forEach(function (crop) {
                            vm.regeneratingStates[crop.alias] = null;
                        });
                    }, 3000);
                });
            };

            function loadData() {
                var mediaId = editorState.current.id;

                phImageCropsResources.getMediaCrops(mediaId).then(function (data) {
                    vm.crops = data.crops || [];
                    vm.status = data.status;
                    vm.loading = false;
                }, function () {
                    vm.loading = false;
                });
            }

            loadData();
        });

    // Property editor controller (for media item property tab)
    angular.module("umbraco").controller("Ph.ImageCrops.Property.Controller",
        function ($scope, phImageCropsResources, notificationsService, editorState) {

            var vm = this;

            vm.loading = true;
            vm.crops = [];
            vm.groups = [];
            vm.status = null;
            vm.originalWebPUrl = null;
            vm.regeneratingStates = {};
            vm.regeneratingAll = false;
            vm.regeneratingOriginalWebP = false;
            vm.cacheBusters = {}; // Track cache busters per crop key
            vm.collapsedGroups = { '__original': true };

            function stateKeyFor(crop) {
                return crop.alias + '_' + crop.width + 'x' + crop.height;
            }

            function buildGroups() {
                var map = {};
                var order = [];
                vm.crops.forEach(function (c) {
                    if (!map[c.alias]) {
                        map[c.alias] = { alias: c.alias, crops: [] };
                        order.push(c.alias);
                    }
                    map[c.alias].crops.push(c);
                });
                vm.groups = order.map(function (a) { return map[a]; });
            }

            vm.toggleGroup = function (alias) {
                vm.collapsedGroups[alias] = !vm.collapsedGroups[alias];
            };

            vm.expandAll = function () {
                vm.collapsedGroups = {};
            };

            vm.collapseAll = function () {
                var next = {};
                if (vm.originalWebPUrl) next['__original'] = true;
                vm.groups.forEach(function (g) { next[g.alias] = true; });
                vm.collapsedGroups = next;
            };

            vm.generatedCount = function () {
                var count = vm.crops.filter(function (c) { return !!c.url; }).length;
                if (vm.originalWebPUrl) count++;
                return count;
            };

            vm.missingCount = function () {
                return vm.crops.filter(function (c) { return !c.url; }).length;
            };

            vm.busyCount = function () {
                var count = vm.regeneratingOriginalWebP ? 1 : 0;
                vm.crops.forEach(function (c) {
                    if (vm.regeneratingStates[stateKeyFor(c)] === 'busy') count++;
                });
                return count;
            };

            vm.groupStatus = function (group) {
                var anyBusy = group.crops.some(function (c) {
                    return vm.regeneratingStates[stateKeyFor(c)] === 'busy';
                });
                if (anyBusy) return 'busy';
                var anyMissing = group.crops.some(function (c) { return !c.url; });
                if (anyMissing) return 'missing';
                return 'generated';
            };

            vm.groupStatusLabel = function (group) {
                var s = vm.groupStatus(group);
                if (s === 'busy') return 'Regenerating';
                if (s === 'missing') {
                    var m = group.crops.filter(function (c) { return !c.url; }).length;
                    return m + ' missing';
                }
                return 'Generated';
            };

            vm.regenerateGroup = function (group) {
                group.crops.forEach(function (c) {
                    vm.regenerateCrop(c);
                });
            };

            vm.copyUrl = function (url) {
                if (!url) return;
                var onSuccess = function () { notificationsService.success("URL copied to clipboard"); };
                var onFail = function () { notificationsService.error("Failed to copy URL"); };
                if (navigator.clipboard && navigator.clipboard.writeText) {
                    navigator.clipboard.writeText(url).then(onSuccess, onFail);
                    return;
                }
                try {
                    var ta = document.createElement('textarea');
                    ta.value = url;
                    ta.style.position = 'fixed';
                    ta.style.opacity = '0';
                    document.body.appendChild(ta);
                    ta.select();
                    document.execCommand('copy');
                    document.body.removeChild(ta);
                    onSuccess();
                } catch (e) {
                    onFail();
                }
            };

            // Helper function to extract relative path from full URL with optional cache busting
            vm.getRelativePath = function (url, cacheKey) {
                if (!url) return '';
                try {
                    var urlObj = new URL(url);
                    var path = urlObj.pathname;
                    var buster = cacheKey && vm.cacheBusters[cacheKey];
                    return buster ? path + '?v=' + buster : path;
                } catch (e) {
                    // If URL parsing fails, return original
                    console.error("Failed to parse URL:", url, e);
                    var buster = cacheKey && vm.cacheBusters[cacheKey];
                    return buster ? url + '?v=' + buster : url;
                }
            };

            vm.regenerateOriginalWebP = function () {
                vm.regeneratingOriginalWebP = true;

                var mediaId = editorState.current.id;
                phImageCropsResources.regenerateOriginalWebP(mediaId).then(function (response) {
                    vm.regeneratingOriginalWebP = false;
                    notificationsService.success("Original WebP regenerated successfully");

                    // Reset state and reload data after a short delay
                    setTimeout(function () {
                        vm.cacheBusters['original'] = Date.now();
                        loadData();
                    }, 1000);
                }, function (error) {
                    vm.regeneratingOriginalWebP = false;
                    var errorMsg = error.data && error.data.error ? error.data.error : (error.data || error.message || 'Unknown error');
                    notificationsService.error("Failed to regenerate original WebP: " + errorMsg);
                });
            };

            vm.regenerateCrop = function (crop) {
                var stateKey = crop.alias + '_' + crop.width + 'x' + crop.height;
                vm.regeneratingStates[stateKey] = 'busy';

                var mediaId = editorState.current.id;
                phImageCropsResources.regenerateCrop(mediaId, crop.alias, crop.width, crop.height).then(function (response) {
                    vm.regeneratingStates[stateKey] = 'success';
                    notificationsService.success("Crop '" + crop.alias + "' (" + crop.width + "x" + crop.height + ") regenerated successfully");

                    // Reset state and reload data after a short delay
                    setTimeout(function () {
                        vm.regeneratingStates[stateKey] = null;
                        vm.cacheBusters[stateKey] = Date.now();
                        loadData();
                    }, 1000);
                }, function (error) {
                    vm.regeneratingStates[stateKey] = 'error';
                    var errorMsg = error.data && error.data.error ? error.data.error : (error.data || error.message || 'Unknown error');
                    notificationsService.error("Failed to regenerate crop: " + errorMsg);

                    // Reset error state after delay
                    setTimeout(function () {
                        vm.regeneratingStates[stateKey] = null;
                    }, 3000);
                });
            };

            vm.regenerateAll = function () {
                vm.regeneratingAll = true;

                // Set all individual crops to busy state
                vm.crops.forEach(function (crop) {
                    var stateKey = crop.alias + '_' + crop.width + 'x' + crop.height;
                    vm.regeneratingStates[stateKey] = 'busy';
                });

                var mediaId = editorState.current.id;
                phImageCropsResources.regenerateAllCrops(mediaId).then(function (response) {
                    vm.regeneratingAll = false;

                    // Set all individual crops to success state
                    vm.crops.forEach(function (crop) {
                        var stateKey = crop.alias + '_' + crop.width + 'x' + crop.height;
                        vm.regeneratingStates[stateKey] = 'success';
                    });

                    notificationsService.success("All crops regenerated successfully");

                    // Reset states and reload data after a short delay
                    setTimeout(function () {
                        var now = Date.now();
                        vm.cacheBusters['original'] = now;
                        vm.crops.forEach(function (crop) {
                            var stateKey = crop.alias + '_' + crop.width + 'x' + crop.height;
                            vm.regeneratingStates[stateKey] = null;
                            vm.cacheBusters[stateKey] = now;
                        });
                        loadData();
                    }, 1000);
                }, function (error) {
                    vm.regeneratingAll = false;

                    // Set all individual crops to error state
                    vm.crops.forEach(function (crop) {
                        var stateKey = crop.alias + '_' + crop.width + 'x' + crop.height;
                        vm.regeneratingStates[stateKey] = 'error';
                    });

                    var errorMsg = error.data && error.data.error ? error.data.error : (error.data || error.message || 'Unknown error');
                    notificationsService.error("Failed to regenerate crops: " + errorMsg);

                    // Reset error states after delay
                    setTimeout(function () {
                        vm.crops.forEach(function (crop) {
                            var stateKey = crop.alias + '_' + crop.width + 'x' + crop.height;
                            vm.regeneratingStates[stateKey] = null;
                        });
                    }, 3000);
                });
            };

            function loadData() {
                var mediaId = editorState.current.id;

                if (!mediaId) {
                    vm.loading = false;
                    return;
                }

                phImageCropsResources.getMediaCrops(mediaId).then(function (data) {
                    vm.crops = data.crops || [];
                    vm.status = data.status;
                    vm.originalWebPUrl = data.originalWebPUrl;
                    buildGroups();
                    vm.loading = false;
                }, function () {
                    vm.loading = false;
                });
            }

            loadData();
        });
})();
