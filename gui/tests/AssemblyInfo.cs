// The tests share environment variables such as PSModulePath, so they run one at a time.
[assembly: Xunit.CollectionBehavior(DisableTestParallelization = true)]
