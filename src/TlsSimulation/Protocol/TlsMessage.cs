using System.Text.Json.Serialization;

namespace TlsSimulation.Protocol;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(ClientHello), nameof(ClientHello))]
[JsonDerivedType(typeof(ServerHello), nameof(ServerHello))]
[JsonDerivedType(typeof(ClientKeyExchange), nameof(ClientKeyExchange))]
[JsonDerivedType(typeof(Finished), nameof(Finished))]
public abstract record TlsMessage;
