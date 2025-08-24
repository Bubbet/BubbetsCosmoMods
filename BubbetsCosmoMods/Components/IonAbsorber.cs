using System.Runtime.CompilerServices;
using Cosmoteer.Nebulas;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Simulation;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using HarmonyLib;
using Mono.Cecil.Cil;
using MonoMod.Cil;

namespace BubbetsCosmoMods.Components
{
    [HarmonyPatch]
    public class IonAbsorber : OperationalPartComponent, IPartComponentToggle
    {
        [HarmonyILManipulator,
         HarmonyPatch(typeof(NebulaLightningStrikesEffectRules), nameof(NebulaLightningStrikesEffectRules.DoEffects))]
        public static void PatchIonNebula(ILContext il)
        {
            var c = new ILCursor(il);
            var local = new VariableDefinition(il.Import(typeof(bool)));
            il.Body.Variables.Add(local);
            var shipLoc = -1;
            c.GotoNext(MoveType.After, x => x.MatchCallOrCallvirt<IReadOnlyList<Ship>>("get_Item"),
                x => x.MatchStloc(out shipLoc));
            c.Index--;
            c.Emit(OpCodes.Dup);
            c.EmitDelegate(HasOnShip);
            c.Emit(OpCodes.Stloc, local);
            var tileInd = -1;
            c.GotoNext(MoveType.After, x => x.MatchCallOrCallvirt<Rand>(nameof(Rand.PointInside)),
                x => x.MatchStloc(out tileInd));
            c.GotoNext(MoveType.After, x => x.MatchCallOrCallvirt<CommonBasePartsManager<Part>>("get_Item"));
            c.Emit(OpCodes.Ldloc, local);
            c.Emit(OpCodes.Ldloc, shipLoc);
            c.Emit(OpCodes.Ldarg_1);
            c.EmitDelegate<Func<Part, bool, Ship, SimRoot, Part>>((original, hasIonAbsorber, ship, sim) =>
            {
                if (!hasIonAbsorber) return original;
                var absorbers = GetAllOnShip(ship).ToArray();
                var target = absorbers[sim.Rand.Int32(0, absorbers.Length - 1)];
                return target.Part;
            });
            c.Emit(OpCodes.Dup);
            c.Emit(OpCodes.Ldloc, tileInd);
            c.Emit(OpCodes.Ldloc, local);
            c.EmitDelegate<Func<Part, IntVector2, bool, IntVector2>>((part, original,hasIonAbsorber) =>
            {
                if (hasIonAbsorber) return part.Location;
                return original;
            });
            c.Emit(OpCodes.Stloc, tileInd);
        }

        [HarmonyILManipulator,
         HarmonyPatch(typeof(NebulaLightningStrikesEffectRules),
             nameof(NebulaLightningStrikesEffectRules.DoLightningStrike))]
        public static void PatchDoLightningStrike(ILContext il)
        {
            var c = new ILCursor(il);
            var hasIonAbsorber = new VariableDefinition(il.Import(typeof(bool)));
            c.Body.Variables.Add(hasIonAbsorber);
            c.Emit(OpCodes.Ldarg, 5);
            c.EmitDelegate(HasOnPart);
            c.Emit(OpCodes.Stloc, hasIonAbsorber);

            
            var hitPointInd = -1;
            c.GotoNext(x => x.MatchLdloc(out hitPointInd), x => x.MatchLdloca(out _),
                x => x.MatchCallOrCallvirt<ShipPhysics>(nameof(ShipPhysics.GetContactPart)));
            c.GotoPrev(MoveType.After, x => x.MatchBrfalse(out _));
            c.Emit(OpCodes.Ldloc, hitPointInd);
            c.Emit(OpCodes.Ldarg, 5);
            c.Emit(OpCodes.Ldloc, hasIonAbsorber);
            c.EmitDelegate<Func<Vector2, Part, bool, Vector2>>((original, targetPart, isAbsorber) =>
            {
                if (isAbsorber) return targetPart.WorldCenter;
                return original;
            });
            c.Emit(OpCodes.Stloc, hitPointInd);
            
            c.GotoNext(MoveType.After,
                x => x.MatchCallOrCallvirt<ShipPhysics>(nameof(ShipPhysics.GetContactPart)));
            c.Emit(OpCodes.Ldarg, 5);
            c.Emit(OpCodes.Ldloc, hasIonAbsorber);
            c.EmitDelegate<Func<Part, Part, bool, Part>>((original, targetPart, isAbsorber) =>
            {
                if (!isAbsorber) return original;
                foreach(var absorber in targetPart.Components.Where(x => x is IonAbsorber))
                {
                    ((IonAbsorber) absorber).IsToggleOn = true;
                }
                return targetPart;
            });
            c.GotoNext(x => x.MatchLeaveS(out _));
            c.Emit(OpCodes.Ldloc, hasIonAbsorber);
            c.Emit(OpCodes.Ldarg, 5);
            c.EmitDelegate<Action<bool, Part>>((isAbsorber, targetPart) =>
            {
                if (!isAbsorber) return;
                foreach (var absorber in targetPart.Components.Where(x => x is IonAbsorber))
                {
                    ((IonAbsorber)absorber).IsToggleOn = false;
                }
            });
        }


        public IonAbsorber(OperationalPartComponentRules rules) : base(rules)
        {
        }

        public static IEnumerable<IonAbsorber> GetAllOnShip(Ship ship)
        {
            ArgumentNullException.ThrowIfNull(ship);
            return s_shipIonAbsorbers.TryGetValue(ship, out var list) ? list : [];
        }

        /// <summary>
        /// Returns whether there are any IonAbsorber on the specified ship.
        /// </summary>
        public static bool HasOnShip(Ship ship)
        {
            ArgumentNullException.ThrowIfNull(ship);
            return s_shipIonAbsorbers.TryGetValue(ship, out var list) && list.Count > 0;
        }
        
        /// <summary>
        /// Returns whether there are any IonAbsorber on the specified part.
        /// </summary>
        public static bool HasOnPart(Part part)
        {
            ArgumentNullException.ThrowIfNull(part);
            return HasOnShip(part.Ship);
        }

        /// <summary>
        /// Called when this component becomes operational.
        /// </summary>
        public override void OnOperational()
        {
            var ftlBeacons = s_shipIonAbsorbers.GetValue(Ship, _ => new List<IonAbsorber>());
            ftlBeacons.Add(this);
        }

        /// <summary>
        /// Called when this component becomes non-operational.
        /// </summary>
        public override void OnNonOperational()
        {
            if (!s_shipIonAbsorbers.TryGetValue(Ship, out var list) || !list.Remove(this))
            {
                throw new InvalidOperationException("Wasn't associated with a ship.");
            }
        }

        private static readonly ConditionalWeakTable<Ship, List<IonAbsorber>> s_shipIonAbsorbers = new();
        
        private bool p_isToggleOn;
        public bool IsToggleOn
        {
            get => p_isToggleOn;
            private set
            {
                if (value == p_isToggleOn) return;
                p_isToggleOn = value;
                var toggleChanged = ToggleChanged;
                toggleChanged?.Invoke(this, EventArgs.Empty);
            }
        }
        public bool IsToggleOnAnticipated => IsToggleOn;
        public event EventHandler<EventArgs>? ToggleChanged;
    }

    [ReflectiveSerialization(Explicit = true)]
    [SerialDerivedType(TypeName = nameof(IonAbsorber))]
    [ReflectivePortableHashing(Explicit = true)]
    public class IonAbsorberRules : OperationalPartComponentRules
    {
        public override PartComponent CreateComponent()
        {
            return new IonAbsorber(this);
        }
    }
}