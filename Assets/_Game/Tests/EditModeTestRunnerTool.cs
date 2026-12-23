#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Evidence-gathering utility (NOT a test) -- runs the full EditMode suite and writes
    /// an NUnit-XML result file to the project root, so results can be verified from the
    /// file directly (Unity MCP RunCommand's own success flag is not reliable for a run
    /// that registers TestRunnerApi callbacks in the same call). Lives in Game.Tests
    /// because this assembly is the one with the nunit.framework precompiled reference.
    /// </summary>
    public static class EditModeTestRunnerTool
    {
        private class Callbacks : ICallbacks
        {
            public void RunStarted(ITestAdaptor testsToRun) { }

            public void RunFinished(ITestResultAdaptor result)
            {
                try
                {
                    string xml = result.ToXml().OuterXml;
                    string path = Path.Combine(Directory.GetCurrentDirectory(), "TestResults-dispatch3.xml");
                    File.WriteAllText(path, xml);
                    Debug.Log($"[EditModeTestRunnerTool] Wrote {path} (PassCount={result.PassCount}, FailCount={result.FailCount}, SkipCount={result.SkipCount}, InconclusiveCount={result.InconclusiveCount})");
                }
                catch (Exception ex)
                {
                    Debug.LogError("[EditModeTestRunnerTool] Failed to write results: " + ex);
                }
            }

            public void TestStarted(ITestAdaptor test) { }
            public void TestFinished(ITestResultAdaptor result) { }
        }

        public static void RunAll()
        {
            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            api.RegisterCallbacks(new Callbacks());
            var filter = new Filter { testMode = TestMode.EditMode };
            api.Execute(new ExecutionSettings(filter));
        }
    }
}
#endif
