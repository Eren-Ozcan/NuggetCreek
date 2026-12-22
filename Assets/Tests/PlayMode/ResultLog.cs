using System;
using System.IO;
using NUnit.Framework.Interfaces;
using UnityEngine.TestRunner;

[assembly: TestRunCallback(typeof(NuggetCreek.PlayModeTests.ResultLog))]

namespace NuggetCreek.PlayModeTests
{
    /// <summary>
    /// Writes each result to NC_SHOT_DIR/results.txt as it comes in. The runner saves its own
    /// file only at the very end, so a run that is cut short would leave nothing.
    /// </summary>
    public sealed class ResultLog : ITestRunCallback
    {
        public void RunStarted(ITest testsToRun)
        {
        }

        public void RunFinished(ITestResult testResults)
        {
        }

        public void TestStarted(ITest test)
        {
        }

        public void TestFinished(ITestResult result)
        {
            string dir = Environment.GetEnvironmentVariable("NC_SHOT_DIR");
            if (string.IsNullOrEmpty(dir) || result.Test.IsSuite)
                return;
            Directory.CreateDirectory(dir);
            string message = (result.Message ?? "").Replace("\r", "").Replace("\n", " | ");
            File.AppendAllText(Path.Combine(dir, "results.txt"),
                $"{result.ResultState.Status}\t{result.Duration:0.0}s\t{result.Test.FullName}\t{message}\n");
        }
    }
}
