using System.Runtime.CompilerServices;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Defenses;
using Cosmoteer.Ships.Parts.Logic;
using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;
using HarmonyLib;

namespace BubbetsCosmoMods.Components
{
    [HarmonyPatch]
    public class DamageAbsorber : OperationalPartComponent, IPartComponentTrigger
    {
        public DamageAbsorber(OperationalPartComponentRules rules) : base(rules)
        {
        }

        public new DamageAbsorberRules Rules => (DamageAbsorberRules)base.Rules;
        
        /// <summary>
        /// Called when this component becomes operational.
        /// </summary>
        public override void OnOperational()
        {
            s_partDamageAbsorbers.GetValue(Part, _ => []).Add(this);
        }

        /// <summary>
        /// Called when this component becomes non-operational.
        /// </summary>
        public override void OnNonOperational()
        {
            if (!s_partDamageAbsorbers.TryGetValue(Part, out var list) || !list.Remove(this))
            {
                throw new InvalidOperationException("Wasn't associated with a part.");
            }
        }
        
        /// <summary>
        /// Returns whether there are any IonAttractor on the specified part.
        /// </summary>
        public static bool HasOnPart(Part part)
        {
            ArgumentNullException.ThrowIfNull(part);
            return s_partDamageAbsorbers.TryGetValue(part, out var list) && list.Count > 0;
        }
        
        /// <summary>
        /// Returns all the DamageAbsorber on the specified part.
        /// </summary>
        public static IEnumerable<DamageAbsorber> GetAllOnPart(Part part)
        {
            ArgumentNullException.ThrowIfNull(part);
            return s_partDamageAbsorbers.TryGetValue(part, out var list) ? list : [];
        }

        private static readonly ConditionalWeakTable<Part, List<DamageAbsorber>> s_partDamageAbsorbers = new();

        [HarmonyPrefix, HarmonyPatch(typeof(Part), nameof(Part.OnHit))]
        public static void PatchOnHit(Part __instance, ref int damage) // , ID<DamageType>? damageType = null, BaseCollider? hitCollider = null, bool spawnUnderlying = true, IntRect? hitArea = null
        {
            if (!HasOnPart(__instance)) return;
            var absorbedDamaged = 0;
            foreach (var absorber in GetAllOnPart(__instance))
            {
                var amount =
                    (int)Mathx.Ceiling(damage * absorber.Rules.AbsorptionFactor.GetValue(__instance, 1f));
                absorber.Triggered?.Invoke(__instance, new TriggerEventArgs(amount));
                absorbedDamaged += amount;
            }
            damage = Math.Max(0, Math.Min(damage, damage - absorbedDamaged));
        }
        
        [HarmonyPrefix, HarmonyPatch(typeof(ArcShield), nameof(ArcShield.OnHit))]
        public static void PatchArcShieldOnHit(ArcShield __instance, ref int damage)
        {
            PatchOnHit(__instance.Part, ref damage);
        }

        public event EventHandler<TriggerEventArgs>? Triggered;
    }

    [ReflectiveSerialization(Explicit = true)]
    [SerialDerivedType(TypeName = nameof(DamageAbsorber))]
    [ReflectivePortableHashing(Explicit = true)]
    public class DamageAbsorberRules : OperationalPartComponentRules
    {
        public override PartComponent CreateComponent()
        {
            return new DamageAbsorber(this);
        }

        [Serialize] [PortableHash] public ModifiableFloat AbsorptionFactor;
    }
}