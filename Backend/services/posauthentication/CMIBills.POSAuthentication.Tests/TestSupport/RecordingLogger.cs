using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Logging;

namespace CMIBills.POSAuthentication.Tests.TestSupport
{
    /// <summary>One log entry, flattened to the two things a test can meaningfully assert on.</summary>
    public sealed record RecordedLog(LogLevel Level, string Message, Exception? Exception);

    /// <summary>
    /// A real <see cref="ILogger"/> that keeps what was written to it.
    ///
    /// <para>
    /// Needed because D2's deliverable IS a log line: the fail-open decision is kept, and what changes
    /// is that the "the disabled-terminal control did not run" case stops being silent. Asserting that
    /// through an NSubstitute logger means asserting on <c>Log&lt;TState&gt;</c> call arguments, which
    /// pins the framework's calling convention rather than the message; recording the FORMATTED message
    /// asserts the thing an operator would actually alert on.
    /// </para>
    /// </summary>
    public sealed class RecordingLogger : ILogger, ILoggerProvider
    {
        private readonly ConcurrentQueue<RecordedLog> _entries = new();

        public IReadOnlyList<RecordedLog> Entries => _entries.ToList();

        public IEnumerable<RecordedLog> Warnings => Entries.Where(e => e.Level == LogLevel.Warning);

        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable BeginScope<TState>(TState state) where TState : notnull => NullScope.Instance;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            _entries.Enqueue(new RecordedLog(logLevel, formatter(state, exception), exception));
        }

        public void Dispose()
        {
        }

        private sealed class NullScope : IDisposable
        {
            public static readonly NullScope Instance = new();

            public void Dispose()
            {
            }
        }
    }

    /// <summary>The generic face of the same recorder, for collaborators that ask for ILogger&lt;T&gt;.</summary>
    public sealed class RecordingLogger<T> : ILogger<T>
    {
        private readonly RecordingLogger _inner;

        public RecordingLogger(RecordingLogger inner) => _inner = inner;

        public IDisposable BeginScope<TState>(TState state) where TState : notnull => _inner.BeginScope(state);

        public bool IsEnabled(LogLevel logLevel) => _inner.IsEnabled(logLevel);

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
            => _inner.Log(logLevel, eventId, state, exception, formatter);
    }
}
