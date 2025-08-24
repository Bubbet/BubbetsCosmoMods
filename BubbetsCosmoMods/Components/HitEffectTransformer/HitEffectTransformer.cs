using System.Runtime.CompilerServices;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Resources;
using Halfling.PortableHashing;
using Halfling.Serialization;
using HarmonyLib;

namespace BubbetsCosmoMods.Components
{
    [ReflectiveSerialization(Explicit = true)]
    [SerialDerivedType(TypeName = nameof(HitEffectTransformer))]
    [ReflectivePortableHashing(Explicit = true)]
    public class HitEffectTransformerRules : OperationalPartComponentRules
    {
        public override PartComponent CreateComponent()
        {
            return new HitEffectTransformer(this);
        }

        [Serialize] [PortableHash] public MultiTargetEffectRules TargetEffects;
    }

    [HarmonyPatch]
    public class HitEffectTransformer : OperationalPartComponent
    {
        private Dictionary<TargetEffectRules, IResourceStorage> EffectMap =
            new Dictionary<TargetEffectRules, IResourceStorage>();
        public HitEffectTransformerRules Rules => (HitEffectTransformerRules)base.Rules;

        public HitEffectTransformer(OperationalPartComponentRules rules) : base(rules)
        {
        }

        public override void OnAddedToPart2(Part part)
        {
            foreach (var effect in Rules.TargetEffects.Effects)
            {
                var storage = part.GetComponent<IResourceStorage>(effect.Storage);
                EffectMap[effect] = storage;
            }
        }

        public override void OnRemovedFromPart2(Part part)
        {
            foreach (var effect in Rules.TargetEffects.Effects)
            {
                EffectMap.Remove(effect);
            }
        }


        public static IEnumerable<HitEffectTransformer> GetAllOnShip(Ship ship)
        {
            ArgumentNullException.ThrowIfNull(ship);
            return s_shipHitEffectTransformers.TryGetValue(ship, out var list) ? list : [];
        }

        public static List<HitEffectTransformer> GetAllOnPart(Part part)
        {
            ArgumentNullException.ThrowIfNull(part);
            return s_partHitEffectTransformers.TryGetValue(part, out var list) ? list : [];
        }

        /// <summary>
        /// Returns whether there are any IonAbsorber on the specified ship.
        /// </summary>
        public static bool HasOnShip(Ship ship)
        {
            ArgumentNullException.ThrowIfNull(ship);
            return s_shipHitEffectTransformers.TryGetValue(ship, out var list) && list.Count > 0;
        }

        /// <summary>
        /// Returns whether there are any IonAbsorber on the specified part.
        /// </summary>
        public static bool HasOnPart(Part part)
        {
            ArgumentNullException.ThrowIfNull(part);
            return s_partHitEffectTransformers.TryGetValue(part, out var list) && list.Count > 0;
        }

        /// <summary>
        /// Called when this component becomes operational.
        /// </summary>
        public override void OnOperational()
        {
            s_shipHitEffectTransformers.GetValue(Ship, _ => new List<HitEffectTransformer>()).Add(this);
            s_partHitEffectTransformers.GetValue(Part, _ => new List<HitEffectTransformer>()).Add(this);
        }

        /// <summary>
        /// Called when this component becomes non-operational.
        /// </summary>
        public override void OnNonOperational()
        {
            if (!s_shipHitEffectTransformers.TryGetValue(Ship, out var list) || !list.Remove(this))
            {
                throw new InvalidOperationException("Wasn't associated with a ship.");
            }

            if (!s_partHitEffectTransformers.TryGetValue(Part, out var list2) || !list2.Remove(this))
            {
                throw new InvalidOperationException("Wasn't associated with a part.");
            }
        }

        private static readonly ConditionalWeakTable<Ship, List<HitEffectTransformer>> s_shipHitEffectTransformers =
            new();

        private static readonly ConditionalWeakTable<Part, List<HitEffectTransformer>> s_partHitEffectTransformers =
            new();

        public void DoEffect(DamageEffectTransformerRules rule, float amount)
        {
            EffectMap[rule].AddResources((int)(rule.ConversionFactor.GetValue(Part, 1) * amount));
        }
    }
}