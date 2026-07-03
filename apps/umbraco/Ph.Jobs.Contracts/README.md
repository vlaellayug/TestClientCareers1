# Ph.Jobs.Contracts

## Models

This is where the main Job and related models are found. These define what fields go in the Azure Index and also what fields are returned when running queries. 

There are a number of job-related classes that use inheritance to include the fields they require:

`AzureJobBase` - This is the base class that has the bare minimum fields a job can have. All jobs require these fields.

`AzureJobResult` - This represents the data required to display a job in the "results" list after a search. It also contains many of the
common fields used for filtering a job.

`AzureJob` - This contains the full details for a job and has all the fields that will appear in the index.

`AzureJobWithRelated` - Is the same as `AzureJob` but it also contains an array of jobs related to that job.

`AzureFeedJob` - An `AzureJob` modified and extended to be used in the generation of XML feeds.

`AzureJobTeam` - Used for mapping teams and sub-teams.

`AzureJobLocation` - A job can have one or more locations. This model represents one of those locations. It can be expanded to add more fields if required.

`AzureJobUrl` - Represents the URL for a job, including the culture.

`AzureJobSalary` - Represents salary details.

---

Jobs used attributes to determine the type of field, whether it is searchable or filterable etc. See the SDK docs for more info.

