// Copyright (c) 2021 Ingenium Software Engineering. All rights reserved.
// This work is licensed under the terms of the MIT license.
// For a copy, see <https://opensource.org/licenses/MIT>.

namespace Build
{
	using System;
	using System.Collections.Generic;
	using System.IO;
	using System.Text.RegularExpressions;

	using Cake.Common.Diagnostics;
	using Cake.Common.Tools.DotNet;
	using Cake.Common.Tools.DotNet.Build;
	using Cake.Common.Tools.DotNet.MSBuild;
	using Cake.Core;
	using Cake.Core.IO;

	using IOPath = System.IO.Path;

	/// <summary>
	/// Provides helpers for solution-level builds.
	/// </summary>
	public static class SolutionHelpers
	{
		static readonly Regex SolutionProjectLine = new Regex(
			@"^Project\(""[^""]+""\)\s*=\s*""[^""]+"",\s*""([^""]+\.(?:csproj|vbproj|fsproj|sqlproj))""",
			RegexOptions.IgnoreCase | RegexOptions.Compiled);

		/// <summary>
		/// Builds the resolved solution with parallel MSBuild, compiling each
		/// project once and building independent projects concurrently.
		/// </summary>
		/// <param name="context">The build context.</param>
		/// <returns>
		/// <c>true</c> when a solution file was found and built; otherwise <c>false</c>.
		/// </returns>
		public static bool TryBuildSolution(this BuildContext context)
		{
			context = context ?? throw new ArgumentNullException(nameof(context));

			if (context.SolutionPath is null || !context.FileSystem.Exist(context.SolutionPath))
			{
				context.Information("No solution file was resolved; falling back to per-project builds.");
				return false;
			}

			context.Information("Building solution {0} (parallel MSBuild)", context.SolutionPath.FullPath);

			var settings = new DotNetBuildSettings
			{
				Configuration = context.Configuration,
				MSBuildSettings = new DotNetMSBuildSettings
				{
					MaxCpuCount = 0
				},
				ArgumentCustomization = args => ApplyCommonProperties(args, context)
			};

			context.DotNetBuild(context.SolutionPath.FullPath, settings);
			context.SolutionBuilt = true;
			return true;
		}

		/// <summary>
		/// Determines whether the project is included in the resolved solution.
		/// </summary>
		/// <param name="context">The build context.</param>
		/// <param name="project">The project.</param>
		/// <returns><c>true</c> when the project is listed in the solution.</returns>
		public static bool IsProjectInSolution(this BuildContext context, BuildProject project)
		{
			context = context ?? throw new ArgumentNullException(nameof(context));
			project = project ?? throw new ArgumentNullException(nameof(project));

			return GetSolutionProjectPaths(context).Contains(NormalizePath(project.ProjectFilePath.FullPath));
		}

		/// <summary>
		/// Gets the set of project file paths listed in the resolved solution.
		/// </summary>
		/// <param name="context">The build context.</param>
		/// <returns>Normalized full paths of projects in the solution.</returns>
		public static IReadOnlyCollection<string> GetSolutionProjectPaths(this BuildContext context)
		{
			context = context ?? throw new ArgumentNullException(nameof(context));

			var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			if (context.SolutionPath is null || !context.FileSystem.Exist(context.SolutionPath))
			{
				return paths;
			}

			var solutionDirectory = context.SolutionPath.GetDirectory();
			foreach (string line in File.ReadAllLines(context.SolutionPath.FullPath))
			{
				var match = SolutionProjectLine.Match(line);
				if (!match.Success)
				{
					continue;
				}

				string relativePath = match.Groups[1].Value.Replace('\\', '/');
				var projectPath = solutionDirectory.CombineWithFilePath(new FilePath(relativePath));
				paths.Add(NormalizePath(projectPath.FullPath));
			}

			return paths;
		}

		internal static ProcessArgumentBuilder ApplyCommonProperties(
			ProcessArgumentBuilder args,
			BuildContext context,
			bool noDependencies = false)
		{
			if (context.Version is not null)
			{
				args.Append($"/p:SemVer={context.Version}");
			}

			if (context.SolutionPath is not null)
			{
				args.Append($"/p:SolutionDir={context.SolutionPath.FullPath}");
			}

			if (noDependencies)
			{
				args.Append("/p:BuildProjectReferences=false");
			}

			return args;
		}

		static string NormalizePath(string path)
			=> IOPath.GetFullPath(path).TrimEnd(IOPath.DirectorySeparatorChar, IOPath.AltDirectorySeparatorChar);
	}
}
