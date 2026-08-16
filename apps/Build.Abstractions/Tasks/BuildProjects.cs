// Copyright (c) 2021 Ingenium Software Engineering. All rights reserved.
// This work is licensed under the terms of the MIT license.
// For a copy, see <https://opensource.org/licenses/MIT>.

namespace Build.Tasks
{
	using System.Collections.Generic;
	using System.Linq;
	using System.Threading.Tasks;

	using Cake.Common.Diagnostics;
	using Cake.Frosting;

	/// <summary>
	/// Performs a build of available projects.
	/// Prefers a solution-level compile so MSBuild can parallelize independent
	/// projects and build each project once. Per-project hooks still run:
	/// all <see cref="IBuildHook.BeforeBuild"/> / <see cref="IAsyncBuildHook.BeforeBuildAsync"/>
	/// callbacks execute first (so extensions can generate sources), then the
	/// solution is built, then leftover projects not in the solution are built
	/// without project-reference rebuilds, then AfterBuild hooks run.
	/// </summary>
	[TaskName("Build")]
	[IsDependentOn(typeof(ResolveVersion))]
	[IsDependentOn(typeof(CleanArtefacts))]
	public class BuildProjects : AsyncBuildTask
	{
		public BuildProjects(BuildServices services) : base(services) { }

		/// <inheritdoc />
		protected override async Task RunCoreAsync(BuildContext context)
		{
			var projects = context.GetProjectsInBuildOrder();
			var syncHooks = Services.GetHooks<IBuildHook>().ToList();
			var asyncHooks = Services.GetHooks<IAsyncBuildHook>().ToList();

			await RunBeforeBuildHooksAsync(context, projects, syncHooks, asyncHooks);

			bool solutionBuilt = context.TryBuildSolution();

			foreach (var project in projects)
			{
				if (!solutionBuilt || !context.IsProjectInSolution(project))
				{
					context.Information(
						"Building {0} {1}",
						project.BuildType,
						project.Name);

					context.BuildProject(
						project,
						noRestore: solutionBuilt,
						noDependencies: solutionBuilt);
				}

				project.MarkAsBuilt();
			}

			await RunAfterBuildHooksAsync(context, projects, syncHooks, asyncHooks);
		}

		static async Task RunBeforeBuildHooksAsync(
			BuildContext context,
			IReadOnlyList<BuildProject> projects,
			IReadOnlyCollection<IBuildHook> syncHooks,
			IReadOnlyCollection<IAsyncBuildHook> asyncHooks)
		{
			foreach (var project in projects)
			{
				foreach (var hook in syncHooks)
				{
					hook.BeforeBuild(context, project);
				}

				foreach (var hook in asyncHooks)
				{
					await hook.BeforeBuildAsync(context, project);
				}
			}
		}

		static async Task RunAfterBuildHooksAsync(
			BuildContext context,
			IReadOnlyList<BuildProject> projects,
			IReadOnlyCollection<IBuildHook> syncHooks,
			IReadOnlyCollection<IAsyncBuildHook> asyncHooks)
		{
			foreach (var project in projects)
			{
				foreach (var hook in syncHooks)
				{
					hook.AfterBuild(context, project);
				}

				foreach (var hook in asyncHooks)
				{
					await hook.AfterBuildAsync(context, project);
				}
			}
		}
	}
}
