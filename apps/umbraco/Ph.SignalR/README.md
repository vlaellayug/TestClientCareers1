# Ph.SignalR

This project contains the SignalR integration used by the solution for server-to-client messaging.

## Overview

It registers the application hubs, exposes their routes to the Umbraco backoffice through server variables, and provides client service abstractions for pushing messages to connected users.

The main hubs currently are:

* `ImportHub` for import progress and operational alerts
* `PhHub` for more general Happydance real-time messaging

## Key Files

* `HubComposer.cs` wires the hubs into Umbraco composition and endpoint registration.
* `HubServerVariablesHandler.cs` exposes the configured hub routes to AngularJS backoffice code.
* `Hubs/ImportHubClientService.cs` and `Hubs/PhHubClientService.cs` provide the main server-side messaging services.

## Usage

Projects that need to publish live updates should depend on the relevant hub client service interface from this project rather than talking to SignalR directly.
