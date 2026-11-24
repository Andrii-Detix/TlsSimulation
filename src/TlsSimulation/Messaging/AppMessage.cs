using System.Text.Json.Serialization;

namespace TlsSimulation.Messaging;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(ChatMessage), "Chat")]
[JsonDerivedType(typeof(FileStart), "FileStart")]
[JsonDerivedType(typeof(FileChunk), "FileChunk")]
[JsonDerivedType(typeof(BroadcastMessage), "Broadcast")]
public abstract record AppMessage;
