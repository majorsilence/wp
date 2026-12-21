// Forms keeps Theme, Application.OpenForms and similar process-wide, so UI tests must not run in parallel.
[assembly: Xunit.CollectionBehavior(DisableTestParallelization = true)]
