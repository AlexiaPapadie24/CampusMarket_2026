using Xunit;

// The integration tests set process-wide connection-string variables while a test host starts.
// Running them sequentially keeps those variables from leaking into another test host.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
