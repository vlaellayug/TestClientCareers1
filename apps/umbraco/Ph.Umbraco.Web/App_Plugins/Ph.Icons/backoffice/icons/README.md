# Happy Dance Icon Picker

A customized icon picker that is built on top of Contentment Data List, mostly used on Icons Block / Widget.

This can be found under Data Types -> Data Sources -> Icon Picker

# Register icons to Umbraco

Paste the icons here, and they get registered to Umbraco's ecosystem, resulting in them being readable in the back office.

# Updating icons on our main site

Navigate to the frontend folder(Ph.Umbraco.Web -> _Templates) and run gulp. It will use all of the icons here to generate a file under wwwroot -> images -> client-sprite.svg

Please see https://github.com/PhCreative/JobBoard-v13/blob/develop/Ph.Umbraco.Web/_Templates/gulpfile.js#L54