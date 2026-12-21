using Meitou.Modding;
using Meitou.Data.Fcs;
using PowerArmorFramework;

public sealed class Suit : IMod, IModDataPhase
{
    public void EditData(ModDataContext c)
    {
        const string id = "1-Suit.mod";
        c.Add(id, FcsRecordType.Armour, "Test suit").Ints["slot"] = 5;
        PowerArmorMod.Register(c, armours: [new("test.suit", "Test suit", id, CraftPieces: [id, id])]);
    }

    public void Initialize(ModContext c) { }
}

public sealed class Booster : IMod, IModDataPhase
{
    public void EditData(ModDataContext c)
    {
        var module = new ModuleDefinition("test.boost", "1-Booster.mod", "Boost", "Strength", 7, 2, 2, "test.png");
        PowerArmorMod.Register(c, modules: [module]);
        PowerArmorMod.Register(c, modules: [module]);
        PowerArmorMod.Register(c, armours: [new("test.bad", "Bad", "missing-torso")]);
    }

    public void Initialize(ModContext c) { }
}
