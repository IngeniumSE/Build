// Copyright (c) 2021 Ingenium Software Engineering. All rights reserved.
// This work is licensed under the terms of the MIT license.
// For a copy, see <https://opensource.org/licenses/MIT>.

namespace Build.Tasks
{
	using System.Linq;

	using Cake.Frosting;

	/// <summary>
	/// Executes any unit tests for available test projects.
	/// After a solution-level build, SDK test projects in the solution are
	/// run with <c>dotnet test</c> on the solution and <c>--no-build</c>.
	/// Projects outside the solution or using MSBuild are still tested individually.
	/// </summary>
	[TaskName("Test")]
	[IsDependentOn(typeof(BuildProjects))]
	public class TestProjects : BuildTask
	{
		public TestProjects(BuildServices services) : base(services) { }

		/// <inheritdoc />
		protected override void RunCore(BuildContext context)
		{
			var tests = context.Projects[BuildType.Test];
			if (tests.Count == 0)
			{
				return;
			}

			bool solutionTested = false;
			if (context.SolutionBuilt)
			{
				bool hasSdkTestsInSolution = tests.Any(project =>
					project.BuildEngine == BuildEngine.DotNetSdk &&
					context.IsProjectInSolution(project));

				if (hasSdkTestsInSolution)
				{
					context.TestSolution();
					solutionTested = true;
				}
			}

			foreach (var project in tests)
			{
				if (solutionTested &&
					project.BuildEngine == BuildEngine.DotNetSdk &&
					context.IsProjectInSolution(project))
				{
					continue;
				}

				context.TestProject(project);
			}
		}
	}
}
