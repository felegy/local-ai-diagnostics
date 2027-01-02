namespace LocalAgent.Documents;

// The contracts of the "params" of a step. Each capability names one of them in its descriptor, and the same rules as for a plan
// apply: an unknown field is an error, and an optional field is absent, never null.

/// <summary>Parameters of one step. They come only from <see cref="PlanDocument.TryReadParams"/>, so they were checked.</summary>
internal abstract record CapabilityParams;

/// <summary>The capability has no parameter. An empty mapping is allowed, because it asks for nothing.</summary>
internal sealed record NoParams : CapabilityParams;

internal sealed record EdidParams(
    [property: ConnectorName, SchemaDescription("Read only this connector, for example card1-HDMI-A-1. Without it, all connectors are read.")]
    string? Connector = null) : CapabilityParams;
