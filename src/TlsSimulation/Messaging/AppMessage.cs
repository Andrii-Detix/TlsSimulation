using System.Text.Json.Serialization;

namespace TlsSimulation.Messaging;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(ChatMessage), "Chat")]
[JsonDerivedType(typeof(FileStart), "FileStart")]
[JsonDerivedType(typeof(FileChunk), "FileChunk")]
public abstract record AppMessage;
