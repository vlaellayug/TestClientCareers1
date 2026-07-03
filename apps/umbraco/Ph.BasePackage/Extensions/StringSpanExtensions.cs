namespace Ph.BasePackage.Extensions
{
    /// <summary>
    /// Provides extension methods for string manipulation using spans to minimize allocations.
    /// </summary>
    /// <remarks>
    /// For more information, see https://www.meziantou.net/split-a-string-into-lines-without-allocation.htm
    /// </remarks>
    public static class StringSpanExtensions
    {
        /// <summary>
        /// Splits the specified string into lines without allocating additional memory.
        /// </summary>
        /// <param name="str">The string to split into lines.</param>
        /// <returns>An enumerator that can iterate through the lines of the string.</returns>
        public static LineSplitEnumerator SplitLines(this string str)
        {
            // Convert the string to a ReadOnlySpan<char> and initialize the enumerator.
            // LineSplitEnumerator is a struct, ensuring no heap allocations occur.
            return new LineSplitEnumerator(str.AsSpan());
        }

        /// <summary>
        /// Enumerates through the lines of a ReadOnlySpan&lt;char&gt; without allocations.
        /// </summary>
        /// <remarks>
        /// This ref struct is necessary because it contains a ReadOnlySpan&lt;char&gt;, which is a ref struct itself.
        /// Ref structs cannot be boxed or stored on the managed heap, ensuring high performance and safety.
        /// </remarks>
        public ref struct LineSplitEnumerator
        {
            // The remaining portion of the string to process.
            private ReadOnlySpan<char> _str;

            /// <summary>
            /// Initializes a new instance of the <see cref="LineSplitEnumerator"/> struct.
            /// </summary>
            /// <param name="str">The span of characters to split into lines.</param>
            public LineSplitEnumerator(ReadOnlySpan<char> str)
            {
                _str = str;
                Current = default; // Initialize Current to its default value.
            }

            /// <summary>
            /// Returns the enumerator itself. Required for the foreach pattern.
            /// </summary>
            /// <returns>The enumerator instance.</returns>
            public readonly LineSplitEnumerator GetEnumerator() => this;

            /// <summary>
            /// Advances the enumerator to the next line.
            /// </summary>
            /// <returns>True if the enumerator was successfully advanced to the next line; false if the end was reached.</returns>
            public bool MoveNext()
            {
                var span = _str;

                // If there's no more characters to process, return false to end enumeration.
                if (span.Length == 0)
                    return false;

                // Find the index of the next line separator ('\r' or '\n').
                var index = span.IndexOfAny('\r', '\n');

                if (index == -1)
                {
                    // No line separators found; the entire remaining span is a single line.
                    _str = []; // Mark as fully processed.
                    Current = new LineSplitEntry(span, []);
                    return true;
                }

                if (index < span.Length - 1 && span[index] == '\r')
                {
                    // Check if the '\r' is followed by a '\n' to handle Windows-style line endings ("\r\n").
                    var next = span[index + 1];
                    if (next == '\n')
                    {
                        // Create a LineSplitEntry with the line up to '\r' and the "\r\n" separator.
                        Current = new LineSplitEntry(span.Slice(0, index), span.Slice(index, 2));
                        _str = span[(index + 2)..]; // Advance past the "\r\n" separator.
                        return true;
                    }
                }

                // For '\n' or lone '\r', create a LineSplitEntry with the line up to the separator and the separator itself.
                Current = new LineSplitEntry(span.Slice(0, index), span.Slice(index, 1));
                _str = span[(index + 1)..]; // Advance past the separator.
                return true;
            }

            /// <summary>
            /// Gets the current line and its separator.
            /// </summary>
            public LineSplitEntry Current { get; private set; }
        }

        /// <summary>
        /// Represents a single line and its associated line separator.
        /// </summary>
        public readonly ref struct LineSplitEntry
        {
            /// <summary>
            /// Initializes a new instance of the <see cref="LineSplitEntry"/> struct.
            /// </summary>
            /// <param name="line">The line of text.</param>
            /// <param name="separator">The line separator following the line.</param>
            public LineSplitEntry(ReadOnlySpan<char> line, ReadOnlySpan<char> separator)
            {
                Line = line;
                Separator = separator;
            }

            /// <summary>
            /// Gets the line of text.
            /// </summary>
            public ReadOnlySpan<char> Line { get; }

            /// <summary>
            /// Gets the line separator (e.g., "\r\n", "\n", or "\r").
            /// </summary>
            public ReadOnlySpan<char> Separator { get; }

            /// <summary>
            /// Deconstructs the LineSplitEntry into its line and separator components.
            /// </summary>
            /// <param name="line">The line of text.</param>
            /// <param name="separator">The line separator.</param>
            public void Deconstruct(out ReadOnlySpan<char> line, out ReadOnlySpan<char> separator)
            {
                line = Line;
                separator = Separator;
            }

            /// <summary>
            /// Implicitly converts a LineSplitEntry to a ReadOnlySpan&lt;char&gt;, allowing direct access to the line.
            /// </summary>
            /// <param name="entry">The LineSplitEntry to convert.</param>
            public static implicit operator ReadOnlySpan<char>(LineSplitEntry entry) => entry.Line;
        }

        /// <summary>
        /// Splits the specified string into segments based on the provided separator without allocating additional memory.
        /// </summary>
        /// <param name="str">The string to split.</param>
        /// <param name="separator">The delimiter character.</param>
        /// <returns>An enumerator that can iterate through the segments of the string.</returns>
        public static SeparatorSplitEnumerator SplitBySeparator(this string str, char separator)
        {
            // SeparatorSplitEnumerator is a struct, ensuring no heap allocations occur.
            return new SeparatorSplitEnumerator(str.AsSpan(), separator);
        }

        /// <summary>
        /// Enumerates through the segments of a ReadOnlySpan&lt;char&gt; based on a specified separator without allocations.
        /// </summary>
        /// <remarks>
        /// This ref struct is necessary because it contains a ReadOnlySpan&lt;char&gt;, which is a ref struct itself.
        /// Ref structs cannot be boxed or stored on the managed heap, ensuring high performance and safety.
        /// </remarks>
        public ref struct SeparatorSplitEnumerator
        {
            // The remaining portion of the string to process.
            private ReadOnlySpan<char> _str;
            private readonly char _separator;

            /// <summary>
            /// Initializes a new instance of the <see cref="SeparatorSplitEnumerator"/> struct.
            /// </summary>
            /// <param name="str">The span of characters to split.</param>
            /// <param name="separator">The delimiter character.</param>
            public SeparatorSplitEnumerator(ReadOnlySpan<char> str, char separator)
            {
                _str = str;
                _separator = separator;
                Current = default;
            }

            /// <summary>
            /// Returns the enumerator itself. Required for the foreach pattern.
            /// </summary>
            /// <returns>The enumerator instance.</returns>
            public readonly SeparatorSplitEnumerator GetEnumerator() => this;

            /// <summary>
            /// Advances the enumerator to the next segment.
            /// </summary>
            /// <returns>True if the enumerator was successfully advanced to the next segment; false if the end was reached.</returns>
            public bool MoveNext()
            {
                var span = _str;

                // If there's no more characters to process, return false to end enumeration.
                if (span.Length == 0)
                    return false;

                // Find the index of the next separator.
                var index = span.IndexOf(_separator);

                if (index == -1)
                {
                    // No separators found; the entire remaining span is a single segment.
                    _str = []; // Mark as fully processed.
                    Current = new SeparatorSplitEntry(span, ReadOnlySpan<char>.Empty);
                    return true;
                }

                // Create a SeparatorSplitEntry with the segment up to the separator and the separator itself.
                Current = new SeparatorSplitEntry(span.Slice(0, index), span.Slice(index, 1));
                _str = span[(index + 1)..]; // Advance past the separator.
                return true;
            }

            /// <summary>
            /// Gets the current segment and its separator.
            /// </summary>
            public SeparatorSplitEntry Current { get; private set; }
        }

        /// <summary>
        /// Represents a single segment and its associated separator.
        /// </summary>
        public readonly ref struct SeparatorSplitEntry
        {
            /// <summary>
            /// Initializes a new instance of the <see cref="SeparatorSplitEntry"/> struct.
            /// </summary>
            /// <param name="segment">The segment of text.</param>
            /// <param name="separator">The separator following the segment.</param>
            public SeparatorSplitEntry(ReadOnlySpan<char> segment, ReadOnlySpan<char> separator)
            {
                Segment = segment;
                Separator = separator;
            }

            /// <summary>
            /// Gets the segment of text.
            /// </summary>
            public ReadOnlySpan<char> Segment { get; }

            /// <summary>
            /// Gets the separator character following the segment.
            /// </summary>
            public ReadOnlySpan<char> Separator { get; }

            /// <summary>
            /// Deconstructs the SeparatorSplitEntry into its segment and separator components.
            /// </summary>
            /// <param name="segment">The segment of text.</param>
            /// <param name="separator">The separator.</param>
            public void Deconstruct(out ReadOnlySpan<char> segment, out ReadOnlySpan<char> separator)
            {
                segment = Segment;
                separator = Separator;
            }

            /// <summary>
            /// Implicitly converts a SeparatorSplitEntry to a ReadOnlySpan&lt;char&gt;, allowing direct access to the segment.
            /// </summary>
            /// <param name="entry">The SeparatorSplitEntry to convert.</param>
            public static implicit operator ReadOnlySpan<char>(SeparatorSplitEntry entry) => entry.Segment;
        }

        public static SpanSplitEnumerator<char> Split(this ReadOnlySpan<char> span, char separator)
        {
            return new SpanSplitEnumerator<char>(span, separator);
        }

        public ref struct SpanSplitEnumerator<T> where T : IEquatable<T>
        {
            private readonly ReadOnlySpan<T> _span;
            private readonly T _separator;
            private int _start;
            private int _end;

            public SpanSplitEnumerator(ReadOnlySpan<T> span, T separator)
            {
                _span = span;
                _separator = separator;
                _start = 0;
                _end = -1;
            }

            public readonly SpanSplitEnumerator<T> GetEnumerator() => this;

            public bool MoveNext()
            {
                if (_end >= _span.Length)
                {
                    return false;
                }

                _start = _end + 1;
                _end = _span[_start..].IndexOf(_separator);

                if (_end == -1)
                {
                    _end = _span.Length;
                }
                else
                {
                    _end += _start;
                }

                return _start != _end;
            }

            public readonly ReadOnlySpan<T> Current => _span[_start.._end];
        }
    }
}
