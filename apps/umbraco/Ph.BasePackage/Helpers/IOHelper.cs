using System.Text.Json;

namespace Ph.BasePackage.Helpers
{
    /// <summary>
    /// Helps with IO operations such as writing and deleting files with retries
    /// </summary>
    public static class IOHelper
    {
        /// <summary>
        /// Attempts to delete a directory and, if it fails, retries after a period for a defined number of retry attempts
        /// </summary>
        public async static Task<bool> DeleteDirectoryRecursivelyWithRetriesAsync(string directory, int retries = 10, int sleepMs = 100, bool recreate = false, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(directory))
            {
                throw new ArgumentException("Directory path cannot be null or whitespace.", nameof(directory));
            }

            if (!Directory.Exists(directory))
            {
                if (recreate)
                {
                    Directory.CreateDirectory(directory);
                }
                return true;
            }

            for (var retry = 1; retry <= retries; retry++)
            {
                try
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    Directory.Delete(directory, true);

                    if (recreate)
                    {
                        Directory.CreateDirectory(directory);
                    }
                    return true;
                }
                catch (DirectoryNotFoundException)
                {
                    if (recreate)
                    {
                        Directory.CreateDirectory(directory);
                    }
                    return true; // good!
                }
                catch (OperationCanceledException)
                {
                    return false; // Operation was canceled
                }
                // Only retry on IO or Unauthorized exceptions
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    if (retry == retries) return false; // Failed on last retry
                    await Task.Delay(sleepMs, cancellationToken);
                }
                // Any other exception is not retriable
                catch
                {
                    return false;
                }
            }
            return false;
        }

        /// <summary>
        /// Attempts to delete a file and, if it fails, retries after a period for a defined number of retry attempts
        /// </summary>
        public static async Task<bool> DeleteFileWithRetriesAsync(string filePath, int retries = 10, int sleepMs = 50, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("File path cannot be null or whitespace.", nameof(filePath));
            }

            if (!File.Exists(filePath))
            {
                return true;
            }

            for (int attempt = 1; attempt <= retries; attempt++)
            {
                try
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    File.Delete(filePath);
                    return true;
                }
                catch (FileNotFoundException)
                {
                    return true; // File already deleted
                }
                catch (IOException) when (attempt < retries)
                {
                    // The file is in use or an IO error occurred; wait and retry
                    await Task.Delay(sleepMs, cancellationToken);
                }
                catch (UnauthorizedAccessException)
                {
                    return false; // Insufficient permissions; cannot recover
                }
                catch (OperationCanceledException)
                {
                    return false; // Operation was canceled
                }
            }
            return false; // Failed after all retries
        }


        /// <summary>
        /// Attempts to write the specified file contents to the file path with retries.
        /// </summary>
        public static async Task WriteFileWithRetriesAsync(string filePath, string content, int retries = 5, int sleepMs = 100, bool throwOnError = true, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("File path cannot be null or whitespace.", nameof(filePath));
            }

            if (content is null)
            {
                throw new ArgumentNullException(nameof(content), "Content cannot be null.");
            }

            for (int attempt = 1; attempt <= retries; attempt++)
            {
                try
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    await File.WriteAllTextAsync(filePath, content, cancellationToken);
                    return;
                }
                catch (IOException) when (attempt < retries)
                {
                    await Task.Delay(sleepMs, cancellationToken);
                }
                catch (Exception ex) when (ex is UnauthorizedAccessException || ex is OperationCanceledException)
                {
                    if (throwOnError) throw;
                    return; // Non-retriable, exit loop
                }
                catch (Exception) when (attempt == retries)
                {
                    if (throwOnError) throw; // Rethrow last-ditch effort
                    return; // Suppress
                }
            }

            if (throwOnError)
            {
                throw new IOException($"Failed to write to file '{filePath}' after {retries} attempts.");
            }
        }

        /// <summary>
        /// Copies the source directory and contents to the target directory
        /// </summary>
        public static void CopyDirectory(string sourceDirectory, string targetDirectory, int maxDepth = 5)
        {
            if (string.IsNullOrWhiteSpace(sourceDirectory))
            {
                throw new ArgumentException("Source directory cannot be null or whitespace.", nameof(sourceDirectory));
            }

            if (string.IsNullOrWhiteSpace(targetDirectory))
            {
                throw new ArgumentException("Target directory cannot be null or whitespace.", nameof(targetDirectory));
            }

            var fullSourcePath = Path.GetFullPath(sourceDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            var fullTargetPath = Path.GetFullPath(targetDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));

            if (string.Equals(fullSourcePath, fullTargetPath, StringComparison.Ordinal))
            {
                throw new ArgumentException("Target directory cannot be same as source directory", nameof(targetDirectory));
            }

            var srcWithSep = fullSourcePath + Path.DirectorySeparatorChar;
            if (fullTargetPath.StartsWith(srcWithSep, StringComparison.OrdinalIgnoreCase))
            {
                throw new IOException("Cannot copy directory. The target directory is a subdirectory of the source directory.");
            }

            var diSource = new DirectoryInfo(sourceDirectory);
            var diTarget = new DirectoryInfo(targetDirectory);

            if (maxDepth < 1)
            {
                maxDepth = 1;
            }

            CopyAll(diSource, diTarget, maxDepth);
        }

        private static void CopyAll(DirectoryInfo source, DirectoryInfo target, int depth)
        {
            if (depth <= 0)
            {
                return;
            }

            Directory.CreateDirectory(target.FullName);

            foreach (FileInfo fi in source.GetFiles())
            {
                fi.CopyTo(Path.Combine(target.FullName, fi.Name), true);
            }

            // Copy each subdirectory using recursion.
            foreach (DirectoryInfo diSourceSubDir in source.GetDirectories())
            {
                DirectoryInfo nextTargetSubDir = target.CreateSubdirectory(diSourceSubDir.Name);
                CopyAll(diSourceSubDir, nextTargetSubDir, depth - 1);
            }
        }

        /// <summary>
        /// Copies the source directory and its contents to the target directory asynchronously.
        /// </summary>
        public static async Task CopyDirectoryAsync(string sourceDirectory, string targetDirectory, bool overwrite = true, int maxDepth = 5, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(sourceDirectory))
            {
                throw new ArgumentException("Source directory cannot be null or whitespace.", nameof(sourceDirectory));
            }

            if (string.IsNullOrWhiteSpace(targetDirectory))
            {
                throw new ArgumentException("Target directory cannot be null or whitespace.", nameof(targetDirectory));
            }

            if (maxDepth > 16)
            {
                maxDepth = 16; // Cap max depth to prevent excessive recursion
            }

            var fullSourcePath = Path.GetFullPath(sourceDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            var fullTargetPath = Path.GetFullPath(targetDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));

            if (string.Equals(fullSourcePath, fullTargetPath, StringComparison.Ordinal))
            {
                throw new ArgumentException("Target directory cannot be same as source directory", nameof(targetDirectory));
            }

            var srcWithSep = fullSourcePath + Path.DirectorySeparatorChar;
            if (fullTargetPath.StartsWith(srcWithSep, StringComparison.OrdinalIgnoreCase))
            {
                throw new IOException("Cannot copy directory. The target directory is a subdirectory of the source directory.");
            }

            var sourceDirInfo = new DirectoryInfo(sourceDirectory);

            if (!sourceDirInfo.Exists)
            {
                throw new DirectoryNotFoundException($"Source directory not found: {sourceDirectory}");
            }

            var targetDirInfo = new DirectoryInfo(targetDirectory);

            if (maxDepth < 1)
            {
                maxDepth = 1;
            }

            await CopyAllAsync(sourceDirInfo, targetDirInfo, overwrite, maxDepth, cancellationToken);
        }

        private static async Task CopyAllAsync(DirectoryInfo source, DirectoryInfo target, bool overwrite, int depth, CancellationToken cancellationToken = default)
        {
            if (depth <= 0)
            {
                return;
            }

            Directory.CreateDirectory(target.FullName);

            foreach (FileInfo fileInfo in source.EnumerateFiles())
            {
                cancellationToken.ThrowIfCancellationRequested(); // Check for cancellation
                string targetFilePath = Path.Combine(target.FullName, fileInfo.Name);

                using FileStream sourceStream = fileInfo.OpenRead();
                using FileStream destinationStream = new(
                    targetFilePath,
                    overwrite ? FileMode.Create : FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None,
                    bufferSize: 81920, // 80k buffer
                    useAsync: true);

                await sourceStream.CopyToAsync(destinationStream, cancellationToken);
            }

            // Recursively copy subdirectories
            foreach (DirectoryInfo subDirectory in source.EnumerateDirectories())
            {
                cancellationToken.ThrowIfCancellationRequested(); // Check for cancellation
                DirectoryInfo nextTargetSubDir = target.CreateSubdirectory(subDirectory.Name);
                await CopyAllAsync(subDirectory, nextTargetSubDir, overwrite, depth - 1, cancellationToken);
            }
        }

        /// <summary>
        /// Serialises the JSON model to the specified file path with retries.
        /// </summary>
        public static async Task WriteJsonWithRetriesAsync<T>(string path, T model, int retries = 5, int sleepMs = 500, bool throwOnError = true, JsonSerializerOptions? options = null, CancellationToken cancellationToken = default)
        {
            if (retries > 16)
            {
                retries = 16; // Cap retries to prevent excessive attempts
            }

            for (int attempt = 1; attempt <= retries; attempt++)
            {
                try
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    await using (var createStream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, bufferSize: 4096, useAsync: true))
                    {
                        await JsonSerializer.SerializeAsync(createStream, model, options: options, cancellationToken: cancellationToken);
                        await createStream.FlushAsync(cancellationToken);
                    }
                    return; // Success
                }
                catch (IOException) when (attempt < retries)
                {
                    await Task.Delay(sleepMs, cancellationToken);
                }
                catch (IOException) when (attempt == retries && throwOnError)
                {
                    throw; // Rethrow last attempt's IO error
                }
                catch (IOException) when (attempt == retries && !throwOnError)
                {
                    break; // Exit loop, suppressing error
                }
                catch (Exception ex) when (ex is UnauthorizedAccessException || ex is OperationCanceledException)
                {
                    if (throwOnError) throw;
                    break; // Non-retriable, exit loop
                }
                catch (Exception ex) when (ex is not (IOException or UnauthorizedAccessException or OperationCanceledException))
                {
                    // Catch JsonException, ArgumentException, etc.
                    if (throwOnError) throw;
                    break; // Non-retriable, exit loop
                }
            }
        }
    }
}