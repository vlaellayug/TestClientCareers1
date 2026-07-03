(function () {
    'use strict';

    function importHub($rootScope, $q, assetsService) {

        let starting = false;
        let callbacks = [];

        const scripts = [
            Umbraco.Sys.ServerVariables.umbracoSettings.umbracoPath + '/lib/signalr/signalr.min.js']

        let resource = {
            initHub: initHub
        };

        return resource;

        //////////////

        function initHub(callback) {

            callbacks.push(callback);

            if (!starting) {
                if ($.connection === undefined) {
                    starting = true;

                    let promises = [];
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

            //console.log(Umbraco.Sys.ServerVariables);

            $.connection = new signalR.HubConnectionBuilder()
                .withUrl(Umbraco.Sys.ServerVariables.PhCreativeHubs.importHub)
                .withAutomaticReconnect()
                .configureLogging(signalR.LogLevel.Warning)
                .build();

            let hub = {};

            if ($.connection !== undefined) {
                hub = {
                    active: true,
                    start: function (cb) {

                        try {
                            $.connection.start().then(function () {
                                console.info('Import Hub started', $.connection.connectionId);
                                if (cb) {
                                    cb(true);
                                }
                            }).catch(function () {
                                console.warn('Failed to start Ph.Import hub');
                                if (cb) {
                                    cb(false);
                                }
                            });
                        } catch (e) {
                            console.warn('Could not setup signalR connection for Ph.Import hub', e);
                            if (cd) {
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
                    start: function () { console.warn('No hub to start - missing signalR library?'); }
                };
            }

            return callback(hub);
        }
    }

    angular.module('umbraco.resources')
        .factory('importHub', importHub);
})();