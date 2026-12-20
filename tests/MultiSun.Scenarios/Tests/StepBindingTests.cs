using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using Reqnroll;
using Reqnroll.Bindings;
using Reqnroll.Infrastructure;

namespace MultiSun.Scenarios.Tests;

// Every step of the features has exactly one definition, here or in NebulaScenarios: the check that needs no game.
[TestClass]
public partial class StepBindingTests
{
    private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");

    private static readonly string FeaturesDir = typeof(StepBindingTests).Assembly
        .GetCustomAttributes<AssemblyMetadataAttribute>().Single(attribute => attribute.Key == "FeaturesDir").Value!;

    [GeneratedRegex(@"^\s*(Given|When|Then|And|But)\s+(.+?)\s*$")]
    private static partial Regex StepLine();

    [TestMethod]
    public void EveryStepHasOneDefinition()
    {
        var runner = TestRunnerManager.GetTestRunnerForAssembly();
        try
        {
            var matcher = runner.TestThreadContext.TestThreadContainer.Resolve<IStepDefinitionMatchService>();
            var problems = new List<string>();
            var steps = 0;
            foreach (var file in Directory.GetFiles(FeaturesDir, "*.feature"))
            {
                foreach (var (type, keyword, text) in StepsOf(File.ReadAllLines(file)))
                {
                    steps++;
                    var step = new StepInstance(type, keyword, keyword + " ", text, new StepContext("feature", "scenario", [], English));
                    var match = matcher.GetBestMatch(step, English, out var ambiguity, out var candidates);
                    if (!match.Success)
                    {
                        problems.Add($"{Path.GetFileName(file)}: \"{text}\": {(candidates.Count > 0 ? ambiguity.ToString() : "no definition")}");
                    }
                }
            }
            Assert.IsGreaterThan(50, steps, "the features were read");
            Assert.IsEmpty(problems, string.Join('\n', problems));
        }
        finally
        {
            TestRunnerManager.ReleaseTestRunner(runner);
        }
    }

    // The steps of a feature with the type their keyword gives them; And and But take that of the step before.
    private static IEnumerable<(StepDefinitionType Type, StepDefinitionKeyword Keyword, string Text)> StepsOf(IEnumerable<string> lines)
    {
        var type = StepDefinitionType.Given;
        foreach (var line in lines.Where(line => !line.TrimStart().StartsWith('#')))
        {
            var match = StepLine().Match(line);
            if (!match.Success)
            {
                continue;
            }
            var keyword = Enum.Parse<StepDefinitionKeyword>(match.Groups[1].Value);
            type = keyword switch
            {
                StepDefinitionKeyword.Given => StepDefinitionType.Given,
                StepDefinitionKeyword.When => StepDefinitionType.When,
                StepDefinitionKeyword.Then => StepDefinitionType.Then,
                _ => type
            };
            yield return (type, keyword, match.Groups[2].Value);
        }
    }
}
