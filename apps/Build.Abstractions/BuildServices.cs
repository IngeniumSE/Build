// Copyright (c) 2021 Ingenium Software Engineering. All rights reserved.
// This work is licensed under the terms of the MIT license.
// For a copy, see <https://opensource.org/licenses/MIT>.

namespace Build
{
	using System;
	using System.Collections.Generic;
	using System.Linq;

	using Microsoft.Extensions.DependencyInjection;

	/// <summary>
	/// Represents build services.
	/// </summary>
	public class BuildServices
	{
		readonly IServiceProvider _services;

		/// <summary>
		/// Initialises a new instance of <see cref="BuildServices"/>
		/// </summary>
		/// <param name="services">The root service provider.</param>
		public BuildServices(IServiceProvider services)
		{
			_services = services;
		}

		/// <summary>
		/// Gets the available hooks of the requested type.
		/// Hooks are discovered from assemblies that reference this build
		/// system and registered as <see cref="ITaskHook"/> implementations.
		/// </summary>
		/// <typeparam name="THook">The hook type.</typeparam>
		/// <returns>The set of hooks.</returns>
		public IEnumerable<THook> GetHooks<THook>()
			where THook : ITaskHook
			=> _services.GetServices<ITaskHook>().OfType<THook>();
	}
}
