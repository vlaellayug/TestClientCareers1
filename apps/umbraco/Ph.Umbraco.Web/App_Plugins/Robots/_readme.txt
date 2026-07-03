Robots.txt
----------

This folder contains two robots.txt files - one for Production and one for Dev/UAT.

On application start-up a number of checks are run in Ph.Modules.Composers.StartUpComposer:

* Does a robots.txt already exist?
* Does the first line indicate it is correct for the environment it is running on?
* If either of these are not true then a new robots.txt file is written out. The contents are either from 'Robots_Production.txt' or 'Robots_UAT.txt' based on the current environment.

Whilst you can add or change these files it is IMPORTANT that you leave the respective "# Development" and "# Production" lines as the first line of the file. This ensures the correct file is served.