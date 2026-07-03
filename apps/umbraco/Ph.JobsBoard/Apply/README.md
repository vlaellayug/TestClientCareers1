# Apply Functionality

This folder contains code that is used only when we process job applications within Happydance directly.

It is used to hold the content for the Application related pages that hold job application forms for certain ATS systems, when enabled.

## Configuration

This all works based on Feature configuration:

```json
"Features": {
    "ApplicationForms": true,
    "ApplicationFormProvider": "Workday",
    "CVParsing": true,
    "CrmCandidateCreation": true,
```

Above we are saying that we want to use the `Workday` ATS for application forms, and that we want to enable CV parsing and CRM candidate creation.

## Application Pages

Within Umbraco doc types we have a folder under `Jobs` called `Apply` that holds the document types related to the application pages. Currently there is one for every ATS eg. `greenhouseApplicationPage`, `workdayApplicationPage`, etc.

We use an `ApplicationTreeRenderingNotification` notification to only show the application pages for the ATS that is configured in the `ApplicationFormProvider` feature setting. This hides the other application pages from the content tree.
