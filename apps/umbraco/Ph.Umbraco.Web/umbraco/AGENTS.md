# AGENTS.md

As most of the Umbraco CMS core files are embedded, this `/umbraco` folder contains primarily temporary files and log files.

`data/TEMP` - This folder contains examine indexes, NuCache files, distributed cache. 

`Logs` - Umbraco currently uses Serilog, and a file will be generated in this folder containing trace logs of your application, one JSON file for each day.

'Models' - NOT USED. Only use models in `Ph.Modules`.

## Guidance

Log files are by date. Do not read all log files, just relevant ones.

Ignore generated Models.