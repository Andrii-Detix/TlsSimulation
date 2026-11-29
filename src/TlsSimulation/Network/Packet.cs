namespace TlsSimulation.Network;

public sealed record Packet(int Sequence, int Total, byte[] Payload);
