using System;
using System.Collections.Generic;
using System.Linq;
using PersistKit.Formatter;
using PersistKit.ReferenceStrategy;
using PersistKit.Settings.Options;
using PersistKit.Storage;

namespace PersistKit.Settings
{
    /// <summary>
    /// Central registry for runtime-pluggable PersistKit providers.
    /// Core code resolves storage, formatter and reference strategy implementations here
    /// instead of hard-coding switch branches in multiple places.
    /// </summary>
    public static class PersistKitProviderRegistry
    {
        private static readonly Dictionary<SaveLocation, Func<IStorage>> StorageFactories = new();
        private static readonly Dictionary<SerializeType, Func<IFormatter>> FormatterFactories = new();
        private static readonly Dictionary<ReferenceMode, Func<IReferenceStrategy>> ReferenceFactories = new();
        private static readonly Dictionary<string, Func<IReferenceStrategy>> ReferenceFactoriesByName =
            new(StringComparer.OrdinalIgnoreCase);

        static PersistKitProviderRegistry()
        {
            RegisterStorage(SaveLocation.File, static () => new FileStorage());
            RegisterStorage(SaveLocation.Memory, static () => new MemoryStorage());
            RegisterStorage(SaveLocation.PlayerPrefs, static () => new PlayerPrefsStorage());

            RegisterFormatter(SerializeType.Json, static () => new JsonFormatter());
            RegisterFormatter(SerializeType.Xml, static () => new XmlFormatter());
            RegisterFormatter(SerializeType.Binary, static () => new BinaryFormatter());

            RegisterReferenceStrategy(ReferenceMode.Off, "off", static () => new OffReferenceStrategy());
            RegisterReferenceStrategy(ReferenceMode.Auto, "auto", static () => new AutoReferenceStrategy());
            RegisterReferenceStrategy(ReferenceMode.Force, "force", static () => new ForceReferenceStrategy());
        }

        public static void RegisterStorage(SaveLocation saveLocation, Func<IStorage> factory)
        {
            StorageFactories[saveLocation] = factory ?? throw new ArgumentNullException(nameof(factory));
        }

        public static bool HasStorage(SaveLocation saveLocation)
        {
            return StorageFactories.ContainsKey(saveLocation);
        }

        public static IReadOnlyList<SaveLocation> GetRegisteredStorages()
        {
            return StorageFactories.Keys.OrderBy(static value => value.ToString()).ToArray();
        }

        public static IStorage CreateStorage(SaveLocation saveLocation)
        {
            if (!StorageFactories.TryGetValue(saveLocation, out var factory))
                throw new ProviderNotRegisteredException($"Storage provider is not registered for '{saveLocation}'.");

            return factory();
        }

        public static void RegisterFormatter(SerializeType serializeType, Func<IFormatter> factory)
        {
            FormatterFactories[serializeType] = factory ?? throw new ArgumentNullException(nameof(factory));
        }

        public static bool HasFormatter(SerializeType serializeType)
        {
            return FormatterFactories.ContainsKey(serializeType);
        }

        public static IReadOnlyList<SerializeType> GetRegisteredFormatters()
        {
            return FormatterFactories.Keys.OrderBy(static value => value.ToString()).ToArray();
        }

        public static IFormatter CreateFormatter(SerializeType serializeType)
        {
            if (!FormatterFactories.TryGetValue(serializeType, out var factory))
                throw new ProviderNotRegisteredException($"Formatter provider is not registered for '{serializeType}'.");

            return factory();
        }

        public static void RegisterReferenceStrategy(ReferenceMode referenceMode, string persistedName, Func<IReferenceStrategy> factory)
        {
            if (string.IsNullOrWhiteSpace(persistedName))
                throw new ArgumentException("Persisted mode name cannot be empty.", nameof(persistedName));

            ReferenceFactories[referenceMode] = factory ?? throw new ArgumentNullException(nameof(factory));
            ReferenceFactoriesByName[persistedName] = factory;
        }

        public static bool HasReferenceStrategy(ReferenceMode referenceMode)
        {
            return ReferenceFactories.ContainsKey(referenceMode);
        }

        public static IReadOnlyList<ReferenceMode> GetRegisteredReferenceStrategies()
        {
            return ReferenceFactories.Keys.OrderBy(static value => value.ToString()).ToArray();
        }

        public static bool HasReferenceStrategy(string persistedName)
        {
            return !string.IsNullOrWhiteSpace(persistedName) && ReferenceFactoriesByName.ContainsKey(persistedName);
        }

        public static IReferenceStrategy CreateReferenceStrategy(ReferenceMode referenceMode)
        {
            if (!ReferenceFactories.TryGetValue(referenceMode, out var factory))
                throw new ProviderNotRegisteredException($"Reference strategy is not registered for '{referenceMode}'.");

            return factory();
        }

        public static IReferenceStrategy CreateReferenceStrategy(string persistedName)
        {
            if (string.IsNullOrWhiteSpace(persistedName) ||
                !ReferenceFactoriesByName.TryGetValue(persistedName, out var factory))
            {
                throw new ProviderNotRegisteredException($"Reference strategy is not registered for '{persistedName}'.");
            }

            return factory();
        }
    }

    public sealed class ProviderNotRegisteredException : Exception
    {
        public ProviderNotRegisteredException(string message) : base(message)
        {
        }
    }
}
