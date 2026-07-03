using Microsoft.AspNetCore.Http;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.Json;

namespace Ph.BasePackage.Extensions
{
    /// <summary>
    /// Extension methods for Session
    /// </summary>
    public static class SessionExtensions
    {
        public static async Task SetStringAsync(this ISession session, string key, string value, CancellationToken cancellationToken = default)
        {
            if (!session.IsAvailable)
            {
                await session.LoadAsync(cancellationToken);
            }

            session.SetString(key, value);
        }

        public static async Task<string?> GetStringAsync(this ISession session, string key, string? defaultValue = null, CancellationToken cancellationToken = default)
        {
            if (!session.IsAvailable)
            {
                await session.LoadAsync(cancellationToken);
            }

            return session.GetString(key) ?? defaultValue;
        }

        public static void SetObject(this ISession session, string key, object value)
        {
            if (string.IsNullOrEmpty(key))
            {
                throw new ArgumentNullException(nameof(key));
            }

            if (value != null)
            {
                session.SetString(key, JsonSerializer.Serialize(value));
            }
        }

        public static async Task SetObjectAsync(this ISession session, string key, object value, CancellationToken cancellationToken = default)
        {
            if (!session.IsAvailable)
            {
                await session.LoadAsync(cancellationToken);
            }

            session.SetObject(key, value);
        }

        public static T? GetObject<T>(this ISession session, string key, T? defaultValue = default)
        {
            if (string.IsNullOrEmpty(key))
            {
                throw new ArgumentNullException(nameof(key));
            }

            var value = session.GetString(key);
            return value == null ? defaultValue : JsonSerializer.Deserialize<T>(value);
        }

        public static async Task<T?> GetObjectAsync<T>(this ISession session, string key, T? defaultValue = default, CancellationToken cancellationToken = default)
        {
            if (!session.IsAvailable)
            {
                await session.LoadAsync(cancellationToken);
            }

            return session.GetObject(key, defaultValue);
        }

        public static bool TryGetObject<T>(this ISession session, string key, [NotNullWhen(returnValue: true)] out T? value)
        {
            if (string.IsNullOrEmpty(key))
            {
                throw new ArgumentNullException(nameof(key));
            }

            value = session.GetObject<T>(key);
            return value != null;
        }

        public static void SetBoolean(this ISession session, string key, bool value)
        {
            if (string.IsNullOrEmpty(key))
            {
                throw new ArgumentNullException(nameof(key));
            }

            session.Set(key, BitConverter.GetBytes(value));
        }

        public static async Task SetBooleanAsync(this ISession session, string key, bool value, CancellationToken cancellationToken = default)
        {
            if (!session.IsAvailable)
            {
                await session.LoadAsync(cancellationToken);
            }

            session.SetBoolean(key, value);
        }

        public static bool? GetBoolean(this ISession session, string key, bool? defaultValue = null)
        {
            if (string.IsNullOrEmpty(key))
            {
                throw new ArgumentNullException(nameof(key));
            }

            var data = session.Get(key);

            if (data == null)
            {
                return defaultValue;
            }

            return BitConverter.ToBoolean(data, 0);
        }

        public static async Task<bool?> GetBooleanAsync(this ISession session, string key, bool? defaultValue = null, CancellationToken cancellationToken = default)
        {
            if (!session.IsAvailable)
            {
                await session.LoadAsync(cancellationToken);
            }

            return session.GetBoolean(key, defaultValue);
        }

        public static void SetDouble(this ISession session, string key, double value)
        {
            if (string.IsNullOrEmpty(key))
            {
                throw new ArgumentNullException(nameof(key));
            }

            session.Set(key, BitConverter.GetBytes(value));
        }

        public static async Task SetDoubleAsync(this ISession session, string key, double value, CancellationToken cancellationToken = default)
        {
            if (!session.IsAvailable)
            {
                await session.LoadAsync(cancellationToken);
            }

            session.SetDouble(key, value);
        }

        public static double? GetDouble(this ISession session, string key, double? defaultValue = null)
        {
            if (string.IsNullOrEmpty(key))
            {
                throw new ArgumentNullException(nameof(key));
            }

            var data = session.Get(key);

            if (data == null)
            {
                return defaultValue;
            }

            return BitConverter.ToDouble(data, 0);
        }

        public static async Task<double?> GetDoubleAsync(this ISession session, string key, double? defaultValue = null, CancellationToken cancellationToken = default)
        {
            if (!session.IsAvailable)
            {
                await session.LoadAsync(cancellationToken);
            }

            return session.GetDouble(key, defaultValue);
        }

    }
}
