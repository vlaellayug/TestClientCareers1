(function () {
    'use strict';

    function phHub($rootScope, $q, assetsService) {

        let starting = false;
        let callbacks = [];

        let resource = {
            initHub: initHub
        };

        return resource;

        //////////////

        // Resolves the signalR library path lazily. Reading umbracoPath at call time (rather than at
        // factory load) avoids an 'undefined' path when a deep-linked route is hard-reloaded before
        // Umbraco.Sys.ServerVariables has been populated.
        function getSignalRScripts() {
            var serverVars = (typeof Umbraco !== 'undefined' && Umbraco.Sys) ? Umbraco.Sys.ServerVariables : null;
            var umbracoPath = serverVars && serverVars.umbracoSettings ? serverVars.umbracoSettings.umbracoPath : null;

            if (!umbracoPath) {
                return null;
            }

            return [umbracoPath + '/lib/signalr/signalr.min.js'];
        }

        function initHub(callback) {

            callbacks.push(callback);

            if (!starting) {
                if ($.connection === undefined) {
                    var scripts = getSignalRScripts();

                    if (!scripts) {
                        // ServerVariables not ready yet (e.g. hard-reload of a deep route). Leave the
                        // callback queued so a later initHub call can complete it; do not throw.
                        console.warn('Ph. Hub: umbracoPath not available yet, deferring hub init.');
                        return;
                    }

                    starting = true;

                    var promises = [];
                    scripts.forEach(function (script) {
                        promises.push(assetsService.loadJs(script));
                    });

                    $q.all(promises)
                        .then(function () {
                            while (callbacks.length) {
                                let cb = callbacks.pop();
                                hubSetup(cb);
                            }
                            starting = false;
                        })
                        .catch(function () {
                            // Failed to load the signalR library; degrade gracefully rather than
                            // leaving an unhandled rejection that can break the hosting view.
                            console.warn('Ph. Hub: failed to load signalR library.');
                            starting = false;
                            callbacks.length = 0;
                        });
                }
                else {
                    while (callbacks.length) {
                        let cb = callbacks.pop();
                        hubSetup(cb);
                    }
                    starting = false;
                }
            }
        }

        function hubSetup(callback) {

            //console.info(Umbraco.Sys.ServerVariables);

            $.connection = new signalR.HubConnectionBuilder()
                .withUrl(Umbraco.Sys.ServerVariables.PhCreativeHubs.phHub)
                .withAutomaticReconnect()
                .configureLogging(signalR.LogLevel.Warning)
                .build();

            var hub = {};

            if ($.connection !== undefined) {
                hub = {
                    active: true,
                    start: function (cb) {

                        try {
                            $.connection.start().then(function () {
                                console.info('Ph. Hub started', $.connection.connectionId);
                                if (cb) {
                                    cb(true);
                                }
                            }).catch(function () {
                                console.warn('Failed to start Ph. Hub');
                                if (cb) {
                                    cb(false);
                                }
                            });
                        } catch (e) {
                            console.warn('Could not setup signalR connection for Ph. Hub', e);
                            if (cb) {
                                cb(false);
                            }
                        }

                    },
                    on: function (eventName, callback) {
                        $.connection.on(eventName, function (result) {
                            $rootScope.$apply(function () {
                                if (callback) {
                                    callback(result);
                                }
                            });
                        });
                    },
                    invoke: function (methodName, callback) {
                        $.connection.invoke(methodName)
                            .done(function (result) {
                                $rootScope.$apply(function () {
                                    if (callback) {
                                        callback(result);
                                    }
                                });
                            });
                    }
                };
            }
            else {
                hub = {
                    on: function () { },
                    invoke: function () { },
                    start: function () { console.warn('no hub to start - missing signalR library?'); }
                };
            }

            return callback(hub);
        }
    }

    angular.module('umbraco.resources')
        .factory('phHub', phHub);
})();