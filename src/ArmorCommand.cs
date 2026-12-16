using System.Text.Json;
using Meitou.Simulation;
using Meitou.Simulation.Network;

namespace PowerArmorFramework;

internal enum ModuleAction { Install, Move, Remove, TestKit, InstallHeld, Toggle }

internal sealed record ArmorCommand(CharacterId Character, ModuleAction Action, string Record = "",
    int X = 0, int Y = 0, int FromX = -1, int FromY = -1, int Revision = 0, string Torso = "", long HeldSerial = 0) : SimCommand, IPausedCommand;

internal sealed class ArmorCommandCodec : ICommandCodec<ArmorCommand>
{
    public void Write(BinaryWriter writer, ArmorCommand command) => writer.Write(JsonSerializer.Serialize(command, ArmorCatalog.Json));
    public ArmorCommand Read(BinaryReader reader, long tick) =>
        (JsonSerializer.Deserialize<ArmorCommand>(reader.ReadString(), ArmorCatalog.Json)
            ?? throw new InvalidDataException("Empty power armour command.")) with { Tick = tick };
}
