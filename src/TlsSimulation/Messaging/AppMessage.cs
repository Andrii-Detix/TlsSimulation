using System.Text.Json.Serialization;

namespace TlsSimulation.Messaging;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(ChatMessage), "Chat")]
public abstract record AppMessage;
