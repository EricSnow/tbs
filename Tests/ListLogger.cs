using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Logging;

namespace TBS.Tests
{
	/// <summary>
	/// A fake logger that keeps what is logged, so tests can check that a problem
	/// was logged, at which level and with which exception.
	/// </summary>
	internal sealed class ListLogger<T> : ILogger<T>
	{
		public sealed record Entry(LogLevel Level, string Message, Exception Exception);

		public List<Entry> Entries { get; } = new List<Entry>();

		public IEnumerable<Entry> Warnings => Entries.Where(e => e.Level == LogLevel.Warning);

		public IDisposable BeginScope<TState>(TState state) where TState : notnull => null;

		public bool IsEnabled(LogLevel logLevel) => true;

		public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)
		{
			Entries.Add(new Entry(logLevel, formatter(state, exception), exception));
		}

		/// <summary>The one warning logged, failing the test if there isn't exactly one.</summary>
		public Entry SingleWarning()
		{
			var warnings = Warnings.ToList();
			if (warnings.Count != 1)
				throw new InvalidOperationException($"Expected one warning but got {warnings.Count}: {string.Join(" | ", Entries.Select(e => e.Message))}");
			return warnings[0];
		}
	}
}
