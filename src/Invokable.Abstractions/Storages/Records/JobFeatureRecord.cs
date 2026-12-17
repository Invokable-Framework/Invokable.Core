using System;

namespace Invokable.Storages.Records;

/// <summary>A persistable job feature; the data contract between the core services and a storage implementation.</summary>
/// <param name="JobId">The stable identifier of the job the feature belongs to, or <see langword="null"/> for a global feature.</param>
/// <param name="FeatureKey">The key identifying the feature.</param>
/// <param name="ConfigJson">The JSON configuration of the feature.</param>
public sealed record JobFeatureRecord(string? JobId, string FeatureKey, string ConfigJson);
