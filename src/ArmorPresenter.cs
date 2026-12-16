using Meitou.Simulation;

namespace PowerArmorFramework;

/// <summary>The window owner comes from the inventory screen, including when multiple characters are selected.</summary>
internal sealed class ArmorPresenter(Action<SimCommand> enqueue, Func<long> tick)
{
    private ArmorSystem? _system;
    internal void Bind(ArmorSystem system) => Volatile.Write(ref _system, system);
    internal ArmorView? ViewFor(CharacterId id) =>
        Volatile.Read(ref _system)?.Views.GetValueOrDefault(id);

    internal void Send(ArmorView view, ModuleAction action, string record = "", int x = 0, int y = 0, int fromX = -1, int fromY = -1, long heldSerial = 0) =>
        enqueue(new ArmorCommand(view.Character, action, record, x, y, fromX, fromY, view.Revision, view.Torso.Record, heldSerial) { Tick = tick() });
}
