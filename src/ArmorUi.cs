using System.Numerics;
using Meitou.Simulation.Items;
using Meitou.Data.Ui;
using Meitou.Game.Ui;
using Meitou.Game.Host.Input;
using Meitou.Simulation;

namespace PowerArmorFramework;

/// <summary>The inventory owns the button and its attached module drawer, including all input.</summary>
internal sealed class ArmorUi(ArmorPresenter presenter, ArmorCatalog catalog, bool enableTestKit = false) : IUiExtension
{
    private ArmorText text => catalog.Text;
    internal Vector2 Pointer { get; set; }
    private UiRect _inventory, _returnZone;
    private long _snapshotSerial;
    private bool _open;
    private ArmorView? _view;
    private CharacterId _owner = CharacterId.None;
    private string _selected = "";
    private DraggedModule? _drag;
    private UiRect _grid;
    private float _cell = 44;
    private int _firstAvailable;
    private UiRect? _limbs;
    private UiRect? _middle;
    private float _gap;
    internal void Close()
    {
        _open = false;
        _view = null;
        _drag = null;
        _selected = "";
        _firstAvailable = 0;
        _owner = CharacterId.None;
    }
    public string Id => "power-armor-framework";

    public void Register(UiRegistration registration)
    {
        registration.AddItemTooltipLines(item => catalog.Module(item.Record)?.Details(text) ?? []);
        registration.RegisterStyle("panel", new UiStyle { Background = new(.055f, .075f, .09f, .98f) });
        registration.RegisterStyle("button", new UiStyle
        {
            Background = new(.16f, .22f, .25f, 1), Hover = new(.24f, .35f, .38f, 1),
            TextAlign = "Center VCenter", TextScale = .85f
        });
        registration.RegisterStyle("cell", new UiStyle { Background = new(.11f, .14f, .16f, 1), Hover = new(.20f, .29f, .31f, 1) });
        registration.RegisterStyle("reserved", new UiStyle
        {
            Background = new(.29f, .20f, .13f, 1), TextAlign = "Center VCenter", TextScale = .8f
        });
        registration.RegisterStyle("module", new UiStyle
        {
            Background = new(.18f, .31f, .32f, 1), Hover = new(.28f, .43f, .42f, 1),
            TextAlign = "Center VCenter", TextScale = .82f
        });
        registration.RegisterStyle("off", new UiStyle
        {
            Background = new(.19f, .19f, .19f, 1), Hover = new(.31f, .31f, .31f, 1)
        });
        registration.RegisterStyle("valid", new UiStyle { Background = new(.13f, .49f, .32f, .85f) });
        registration.RegisterStyle("invalid", new UiStyle { Background = new(.66f, .19f, .13f, .9f) });
        registration.RegisterStyle("bonus", new UiStyle { TextAlign = "Center VCenter" });
        registration.RegisterStyle("effect", new UiStyle { Background = new(.085f, .125f, .14f, 1) });
        registration.RegisterStyle("amount", new UiStyle { TextScale = .8f, TextAlign = "Right VCenter" });
        registration.RegisterStyle("text", new UiStyle { TextScale = .88f, TextAlign = "Left VCenter" });
        registration.RegisterAction("toggle", _ => { if (_open) Close(); else _open = true; });
        registration.RegisterAction("kit", _ =>
        {
            if (_view is { } view) presenter.Send(view, ModuleAction.TestKit);
        });
        registration.RegisterAction("cell", action =>
        {
            if (_view is not { } view || _selected.Length == 0) return;
            var parts = action.Argument.Split(',');
            presenter.Send(view, ModuleAction.Install, _selected, int.Parse(parts[0]), int.Parse(parts[1]));
            _selected = "";
        });
        registration.RegisterAction("recover", action =>
        {
            if (_view is not { } view) return;
            var parts = action.Argument.Split(',');
            if (parts.Length != 2 || !int.TryParse(parts[0], out int x) || !int.TryParse(parts[1], out int y) || x < 0 || y < 0) return;
            var stored = view.Available.FirstOrDefault(m => m.StoredX == x && m.StoredY == y);
            if (stored is not null)
                presenter.Send(view, ModuleAction.Remove, stored.Record, fromX: stored.StoredX, fromY: stored.StoredY);
        });
        registration.RegisterAction("source", action => Source(action, false));
        registration.RegisterAction("previous", _ => _firstAvailable = Math.Max(0, _firstAvailable - 5));
        registration.RegisterAction("next", _ =>
        {
            if (_view is { } view && _firstAvailable + 5 < view.Available.Length) _firstAvailable += 5;
        });
        registration.RegisterAction("installed", action => Source(action, true));
        // Use the two native buttons' combined height for three rows. Preserve game actions,
        // disabled states and the original bottom edge above the first equipment slot.
        registration.AddScreenOverrides("inventory", "LimbsButton", c =>
        {
            _limbs = CanShow(c) ? c.Anchor : null;
            _middle = null;
            return null;
        });
        registration.AddScreenOverrides("inventory", "OpenBagButton", c =>
        {
            if (!CanShow(c) || _limbs is not { } limbs) return null;
            var bag = c.Anchor;
            if (Math.Abs(bag.X - limbs.X) > limbs.Width * .25f || limbs.Y <= bag.Y) return null;
            _gap = Math.Clamp(limbs.Height * .09f, 1, 4);
            float h = (limbs.Y + limbs.Height - bag.Y - 2 * _gap) / 3;
            if (h <= 0) return null;
            _middle = limbs with { Y = bag.Y + h + _gap, Height = h };
            return new UiWidgetOverride { Bounds = bag with { Width = limbs.Width, Height = h } };
        });
        registration.AddScreenOverrides("inventory", "LimbsButton", c =>
            CanShow(c) && _middle is { } row ? new UiWidgetOverride { Bounds = row } : null);
        registration.AddScreenControls("inventory", "LimbsButton", UiAnchorPlacement.Below, c =>
        {
            if (!CanShow(c)) return null;
            var b = c.Anchor;
            return new UiNode(registration.Key("toggle"), UiNodeKind.Button)
            {
                Placement = new(b.Width, b.Height, 0, _middle is null ? 1 : _gap),
                Style = registration.Key("button"), Text = text["button"], Tooltip = text["hint"],
                TextScale = Math.Clamp(Math.Min(b.Width / 98, b.Height / 28), .55f, .88f),
                Action = registration.Key("toggle")
            };
        });
        registration.AddScreenControls("inventory", "Root", UiAnchorPlacement.Right, c => Build(registration, c));
    }

    private bool CanShow(UiScreenContext c) => c.Screen == "inventory" && c.Character is { } who
        && presenter.ViewFor(who.Id) is not null;

    private UiNode? Build(UiRegistration r, UiScreenContext screen)
    {
        if (screen.Screen != "inventory") return null;
        if (screen.Character is not { } who || presenter.ViewFor(who.Id) is not { } view)
        { Close(); return null; }
        if (_owner != view.Character) { Close(); _owner = view.Character; }
        if (!_open) return null;
        if (_view is { } previous && previous.Torso != view.Torso)
        { _drag = null; _selected = ""; _firstAvailable = 0; }
        _view = view;
        _snapshotSerial = screen.Snapshot.HeldSerial;
        _inventory = screen.Anchor;
        if (_firstAvailable >= view.Available.Length) _firstAvailable = Math.Max(0, (view.Available.Length - 1) / 5 * 5);
        var viewport = screen.Frame.Viewport;
        var anchor = screen.Anchor;
        float right = anchor.X + anchor.Width;
        float freeRight = viewport.Width - right, freeLeft = anchor.X;
        const float gridY = 58, effectsY = gridY + 166;
        int effectRows = Math.Max(1, (view.Bonuses.Length + 1) / 2);
        float inventoryY = effectsY + 28 + effectRows * 22;
        float panelHeight = inventoryY + 264;
        float scale = Math.Min(1, Math.Min(viewport.Height / (panelHeight + 8),
            Math.Max(.72f, (Math.Max(freeRight, freeLeft) - 4) / 360f)));
        float width = 360 * scale, height = panelHeight * scale;
        float left = freeRight >= width + 4 || freeRight >= freeLeft ? right + 4 : anchor.X - width - 4;
        left = Math.Clamp(left, 0, Math.Max(0, viewport.Width - width));
        float top = Math.Clamp(anchor.Y, 0, Math.Max(0, viewport.Height - height));
        var panel = new UiNode(r.Key("panel"))
        {
            Placement = new(width, height, left - right, top - anchor.Y), Style = r.Key("panel"), Pickable = true
        };
        Text("title", text["title"], 12, 5, 138, 24);
        Button("close", "X", 320, 4, 28, 25, "toggle");
        Text("name", view.Name, 150, 5, 162, 24);
        var torso = view.Torso;
        bool equipped = torso.Record.Length != 0;
        var status = equipped ? text.Format("status", torso.Name, torso.Width, torso.Height) : text["noTorso"];
        if (!equipped) Text("owner-help", text["ownerHelp"], 12, gridY, 164, 150);
        if (torso.StrengthPercent > 0) status = text.Format("torsoPower", status, torso.StrengthPercent);
        Text("status", status, 12, 31, 336, 22);
        float cell = Math.Min(52, 160f / Math.Max(1, Math.Max(torso.Width, torso.Height)));
        _cell = cell * scale;
        _grid = new(left + 12 * scale, top + gridY * scale, _cell * torso.Width, _cell * torso.Height);
        _returnZone = new(left + 12 * scale, top + inventoryY * scale, 336 * scale, 180 * scale);
        for (int y = 0; y < torso.Height; y++)
            for (int x = 0; x < torso.Width; x++)
            {
                // A module straddling an edge still occupies part of the smaller grid.
                var reserved = view.Available.FirstOrDefault(m => m.StoredX >= 0 && x >= m.StoredX && y >= m.StoredY
                    && x < m.StoredX + m.Width && y < m.StoredY + m.Height);
                panel.Children.Add(new UiNode(r.Key($"cell-{x}-{y}"), UiNodeKind.Button)
                {
                    Placement = Place(12 + x * cell, gridY + y * cell, cell - 1, cell - 1), Style = r.Key(reserved is null ? "cell" : "reserved"),
                    Text = reserved is null ? "" : "×", Enabled = reserved is null,
                    Action = r.Key("cell"), Argument = $"{x},{y}",
                    Tooltip = reserved is not null ? text.Format("reserved", reserved.Name) : _selected.Length > 0 ? text["place"] : text["slot"]
                });
            }
        foreach (var module in view.Installed)
        {
            var node = new UiNode(r.Key($"module-{module.X}-{module.Y}"), UiNodeKind.Button)
            {
                Placement = Place(13 + module.X * cell, gridY + 1 + module.Y * cell, module.Width * cell - 2, module.Height * cell - 2),
                Style = r.Key(module.SwitchedOff ? "off" : module.Online ? "module" : "invalid"), Action = r.Key("installed"),
                Argument = $"{module.Record}|{module.X}|{module.Y}", Pointer = UiPointerEvents.Drag | UiPointerEvents.Release | UiPointerEvents.Buttons,
                Tooltip = text.Format("installedHint", module.Name, catalog.Module(module.Record)?.Tooltip(text) ?? text["inactive"])
                    + "\n" + (module.SwitchedOff ? text["offHint"] : module.Online ? text.Format("currentBonus", module.Bonus) : text["offlineHint"])
            };
            float w = module.Width * cell - 2, h = module.Height * cell - 2;
            bool fullLabel = w >= 75 && h >= 70;
            bool shortLabel = !fullLabel && w >= 46 && h >= 46 && (module.Bonus.StartsWith('+') || module.Bonus.StartsWith('-') || !module.Online);
            bool compactStatus = !module.Online && !shortLabel && !fullLabel;
            float labelHeight = compactStatus ? h : fullLabel ? h - 40 : shortLabel ? 18 : 0;
            float icon = Math.Min(32, Math.Min(w, h - labelHeight) - 2);
            if (!compactStatus && module.Icon.Length > 0) node.Children.Add(new UiNode(r.Key($"icon-{module.X}-{module.Y}"), UiNodeKind.Image)
            { Placement = Place((w - icon) / 2, (h - labelHeight - icon) / 2, icon, icon), Image = module.Icon, Pickable = false });
            if (labelHeight > 0) node.Children.Add(new UiNode(r.Key($"bonus-{module.X}-{module.Y}"), UiNodeKind.Label)
            {
                Placement = Place(0, h - labelHeight, w, labelHeight),
                Text = compactStatus ? text[module.SwitchedOff ? "off" : "noPowerShort"] : shortLabel ? module.Bonus.Split(' ', 2)[0] : module.Bonus.Replace(" ", "\n"),
                Style = r.Key("bonus"), TextScale = .78f, Pickable = false
            });
            panel.Children.Add(node);
        }
        bool shortage = view.Demand > view.Capacity;
        Text("energy", text.Format("power", view.Used, view.Capacity), 184, gridY, 164, 22);
        int segments = Math.Clamp(view.Capacity, 1, 16);
        for (int i = 0; i < segments; i++)
        {
            bool lit = i * view.Capacity < view.Used * segments;
            panel.Children.Add(new UiNode(r.Key($"power-{i}"))
            {
                Placement = Place(184 + 164f * i / segments, gridY + 26, 164f / segments - 2, 10),
                Style = r.Key(shortage ? "invalid" : lit ? "valid" : "cell"), Pickable = false
            });
        }
        Text("help", !equipped ? text["noTorsoHelp"] : shortage ? text.Format("shortfall", view.Demand - view.Capacity) + "\n" + text["offlineHint"]
            : text[view.Available.Any(m => m.StoredX >= 0) ? "overflowHelp" : "help"], 184, gridY + 40, 164, 120);
        Text("active-bonuses", text["activeBonuses"], 12, effectsY, 336, 22);
        if (view.Bonuses.Length == 0) Text("none", text["none"], 12, effectsY + 23, 336, 20);
        for (int i = 0; i < view.Bonuses.Length; i++)
        {
            var effect = view.Bonuses[i];
            var row = new UiNode(r.Key($"effect-{i}"))
            {
                Placement = Place(12 + i % 2 * 170, effectsY + 23 + i / 2 * 22, 166, 20),
                Style = r.Key("effect"), Pickable = false
            };
            row.Children.Add(new UiNode(r.Key($"effect-name-{i}"), UiNodeKind.Label)
            {
                Placement = Place(5, 0, 94, 20), Style = r.Key("text"), TextScale = .8f,
                Text = effect.Name, Pickable = false
            });
            row.Children.Add(new UiNode(r.Key($"effect-value-{i}"), UiNodeKind.Label)
            {
                Placement = Place(99, 0, 62, 20), Style = r.Key("amount"), Text = effect.Value, Pickable = false
            });
            panel.Children.Add(row);
        }
        Text("inventory", text[equipped ? "inventory" : "recoverTitle"], 12, inventoryY, 254, 22);
        if (view.Available.Length > 5)
        {
            Button("previous", "<", 276, inventoryY, 32, 22, "previous", _firstAvailable > 0);
            Button("next", ">", 316, inventoryY, 32, 22, "next", _firstAvailable + 5 < view.Available.Length);
        }
        for (int index = 0; index < Math.Min(view.Available.Length - _firstAvailable, 5); index++)
        {
            var available = view.Available[_firstAvailable + index];
            if (available.StoredX >= 0)
            {
                panel.Children.Add(new UiNode(r.Key($"recover-{index}"), UiNodeKind.Button)
                {
                    Placement = Place(12, inventoryY + 26 + index * 31, 336, 28), Style = r.Key("button"),
                    Text = text.Format("recover", available.Name), Action = r.Key("recover"),
                    Argument = $"{available.StoredX},{available.StoredY}",
                    Tooltip = text.Format("recoverHint", available.StoredX + 1, available.StoredY + 1)
                });
                continue;
            }
            var definition = catalog.Module(available.Record)!;
            string cost = definition.IsGenerator ? "+" + definition.EnergyGeneration : definition.EnergyCost == 0 ? "0" : "-" + definition.EnergyCost;
            var source = new UiNode(r.Key($"available-{index}"), UiNodeKind.Button)
            {
                Placement = Place(12, inventoryY + 26 + index * 31, 336, 28), Style = r.Key(_selected == available.Record ? "module" : "button"),
                Text = $"{(available.Name.StartsWith("PAF - ", StringComparison.Ordinal) ? available.Name[6..] : available.Name)}  ×{available.Count}",
                Action = r.Key("source"), Argument = available.Record, Pointer = UiPointerEvents.Drag | UiPointerEvents.Release,
                Tooltip = text.Format("sourceHint", definition.Tooltip(text))
            };
            source.Children.Add(new UiNode(r.Key($"source-icon-{index}"), UiNodeKind.Image)
            { Placement = Place(5, 1, 26, 26), Image = available.Icon, Pickable = false });
            source.Children.Add(new UiNode(r.Key($"source-power-{index}"), UiNodeKind.Label)
            {
                Placement = Place(276, 0, 58, 28), Style = r.Key("bonus"), TextScale = .76f,
                Text = $"{cost} {text["energyUnit"]}", Pickable = false
            });
            panel.Children.Add(source);
        }
        if (view.Available.Length == 0) Text("empty", text[equipped ? "empty" : "noPending"], 12, inventoryY + 26, 336, 42);
        string message = !equipped && view.Available.Length == 0 ? text["noTorsoHint"] : view.Message;
        var held = screen.Snapshot.Held;
        var drag = _drag;
        if (equipped && held is not null && catalog.Module(held.Record) is not null)
            drag = new(view, held.Record, -1, -1, 0, 0);
        if (drag is not null && catalog.Module(drag.Record) is { } moving && OverGrid(Pointer))
        {
            var (x, y) = Target(Pointer, moving, drag.GrabX, drag.GrabY);
            bool Blocks(int a, int b, int w, int h) =>
                x < a + w && x + moving.Width > a && y < b + h && y + moving.Height > b;
            bool overlap = view.Installed.Any(m => !(drag.X == m.X && drag.Y == m.Y)
                && Blocks(m.X, m.Y, m.Width, m.Height))
                || view.Available.Any(m => m.StoredX >= 0 && Blocks(m.StoredX, m.StoredY, m.Width, m.Height));
            string? reason = held is not null && (held.From != ItemOwner.Of(view.Character) || held.Quantity != 1) ? "wrongOwner"
                : overlap || !torso.Contains(x, y, moving.Width, moving.Height) ? "fit"
                : drag.X < 0 && moving.EnergyCost > 0 && view.Demand + moving.EnergyCost > view.Capacity ? "noPower" : null;
            message = reason is null ? moving.Name + "   " + moving.PowerLabel(text) : text[reason];
            float w = cell * Math.Min(torso.Width, moving.Width), h = cell * Math.Min(torso.Height, moving.Height);
            panel.Children.Add(new UiNode(r.Key("drop-preview"))
            {
                Placement = Place(12 + cell * x, gridY + cell * y, w - 1, h - 1),
                Style = r.Key(reason is null ? "valid" : "invalid"), Pickable = false, Opacity = .82f
            });
            if (held is null)
                panel.Children.Add(new UiNode(r.Key("drag-icon"), UiNodeKind.Image)
                {
                    Placement = Place(15 + cell * x, gridY + 3 + cell * y, w - 6, h - 6),
                    Image = moving.IconPath, Pickable = false, Opacity = .82f
                });
        }
        else if (drag is not null && held is null && catalog.Module(drag.Record) is { } carried
            && Inside(new UiRect(left, top, width, height), Pointer))
        {
            float px = Math.Clamp((Pointer.X - left) / scale - 18, 0, 324);
            float py = Math.Clamp((Pointer.Y - top) / scale - 18, 0, panelHeight - 36);
            panel.Children.Add(new UiNode(r.Key("drag-icon"), UiNodeKind.Image)
            {
                Placement = Place(px, py, 36, 36), Image = carried.IconPath, Pickable = false, Opacity = .85f
            });
            if (drag.X >= 0 && Inside(_returnZone, Pointer)) message = text["return"];
        }
        Text("message", message, 12, inventoryY + 181, 336, 40);
        if (enableTestKit && equipped)
            Button("kit", text[view.KitGranted ? "claimed" : "kit"], 12, inventoryY + 224, 336, 30, "kit", !view.KitGranted);
        else Text("workbench", text["craftHint"], 12, inventoryY + 224, 336, 30);
        return panel;

        UiPlacement Place(float x, float y, float w, float h) => new(w * scale, h * scale, x * scale, y * scale);
        void Text(string id, string text, float x, float y, float w, float h) => panel.Children.Add(new UiNode(r.Key(id), UiNodeKind.Label)
        { Placement = Place(x, y, w, h), Text = text, Style = r.Key("text") });
        void Button(string id, string label, float x, float y, float w, float h, string action, bool enabled = true) =>
            panel.Children.Add(new UiNode(r.Key(id), UiNodeKind.Button)
            { Placement = Place(x, y, w, h), Style = r.Key("button"), Text = label, Action = r.Key(action), Enabled = enabled, Tooltip = id == "close" ? text["close"] : "" });
    }

    private static bool Inside(UiRect rect, Vector2 p) => p.X >= rect.X && p.X < rect.X + rect.Width
        && p.Y >= rect.Y && p.Y < rect.Y + rect.Height;

    internal bool OverGrid(Vector2 p) => _open && _view is { Torso.Width: > 0 } && Inside(_grid, p);

    private (int X, int Y) Target(Vector2 p, ModuleDefinition module, int grabX = 0, int grabY = 0) =>
        (Math.Clamp((int)((p.X - _grid.X) / _cell) - grabX, 0, Math.Max(0, _view!.Torso.Width - module.Width)),
         Math.Clamp((int)((p.Y - _grid.Y) / _cell) - grabY, 0, Math.Max(0, _view.Torso.Height - module.Height)));

    internal bool DropHeld(HeldItemView held, Vector2 p, long serial)
    {
        if (!OverGrid(p) || _view is not { } view || held.From != ItemOwner.Of(view.Character)
            || held.Quantity != 1 || catalog.Module(held.Record) is not { } module) return false;
        var (x, y) = Target(p, module);
        _drag = null;
        _selected = "";
        presenter.Send(view, ModuleAction.InstallHeld, held.Record, x, y, heldSerial: serial == 0 ? _snapshotSerial : serial);
        return true;
    }

    private void Source(UiActionContext action, bool installed)
    {
        Pointer = action.Position;
        if (action.Kind == UiEventKind.Press && _view is { } view)
        {
            var parts = action.Argument.Split('|');
            int x = installed ? int.Parse(parts[1]) : -1, y = installed ? int.Parse(parts[2]) : -1;
            if (action.Button != MouseButton.Left)
            {
                if (installed && action.Button == MouseButton.Right)
                {
                    _drag = null;
                    _selected = "";
                    presenter.Send(view, ModuleAction.Remove, parts[0], fromX: x, fromY: y);
                }
                return;
            }
            _drag = new DraggedModule(view, parts[0], x, y,
                installed ? Math.Clamp((int)((action.Position.X - _grid.X) / _cell) - x, 0, 3) : 0,
                installed ? Math.Clamp((int)((action.Position.Y - _grid.Y) / _cell) - y, 0, 3) : 0);
            if (!installed) _selected = parts[0];
        }
        if (action.Kind != UiEventKind.Release || _drag is not { } drag) return;
        _drag = null;
        bool moved = (action.Position - action.Start).LengthSquared() > 16;
        if (!moved && drag.X < 0) return;
        if (!moved)
            presenter.Send(drag.View, ModuleAction.Toggle, drag.Record, fromX: drag.X, fromY: drag.Y);
        else if (drag.X >= 0 && (Inside(_returnZone, Pointer) || (!OverGrid(Pointer) && Inside(_inventory, Pointer))))
            presenter.Send(drag.View, ModuleAction.Remove, drag.Record, fromX: drag.X, fromY: drag.Y);
        else if (OverGrid(Pointer) && catalog.Module(drag.Record) is { } module)
        {
            var (column, row) = Target(Pointer, module, drag.GrabX, drag.GrabY);
            presenter.Send(drag.View, drag.X >= 0 ? ModuleAction.Move : ModuleAction.Install,
                drag.Record, column, row, drag.X, drag.Y);
        }
        _selected = "";
    }

    private sealed record DraggedModule(ArmorView View, string Record, int X, int Y, int GrabX, int GrabY);
}
