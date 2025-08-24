using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Simulation.HitEffects;
using Halfling.PortableHashing;
using Halfling.Serialization;
using HarmonyLib;

namespace BubbetsCosmoMods.Components
{
    [ReflectiveSerialization(Explicit = true)]
    [SerialDerivedType(TypeName = "Damage")]
    [ReflectivePortableHashing(Explicit = true)]
    [HarmonyPatch]
    public class DamageEffectTransformerRules : TargetEffectRules
    {
        [Serialize] [PortableHash] public ValueModifier DamageFactor;
        [Serialize] [PortableHash] public ValueModifier DamagePoolFactor;

        public override void DoEffect(HitEffectParams effectParams)
        {
        }


        [HarmonyPrefix, HarmonyPatch(typeof(DamageEffectRules), nameof(DamageEffectRules.HitPart))]
        public static void PatchHitPart(DamageEffectRules __instance, Part hitPart, ref DamageEffectState __state)
        {
            if (!HitEffectTransformer.HasOnPart(hitPart) || HitEffectTransformer.GetAllOnPart(hitPart) is not
                    { Count: > 0 } transformers) return;
            __state.OriginalDamageModifiers = __instance.Damage.Modifiers;
            __state.OriginalDamagePoolModifiers = __instance.DamagePoolFactor.Modifiers;
            __state.Modified = false;
            var convertedDamage = new Dictionary<DamageEffectTransformerRules, float>();
            __state.ConvertedDamage = convertedDamage;
            var transformerMap = new Dictionary<DamageEffectTransformerRules, HitEffectTransformer>();
            __state.TransformerMap = transformerMap;
            var damageModifiers = __instance.Damage.Modifiers.ToList();
            var damagePoolModifiers = __instance.DamagePoolFactor.Modifiers?.ToList();
            foreach (var transformer in transformers)
            {
                foreach (var rule in transformer.Rules.TargetEffects.Effects.OfType<DamageEffectTransformerRules>())
                {
                    damageModifiers.Add(new ModifierWrapper(rule.DamageFactor, ConvertedDamageCallback));
                    damagePoolModifiers?.Add(new ModifierWrapper(rule.DamagePoolFactor, ConvertedDamageCallback));
                    continue;

                    void ConvertedDamageCallback(float amount)
                    {
                        transformerMap.TryAdd(rule, transformer);
                        if (convertedDamage.TryAdd(rule, amount)) return;
                        convertedDamage[rule] += amount;
                    }
                }
            }

            if (damageModifiers.Count != __state.OriginalDamageModifiers.Length)
            {
                __instance.Damage.Modifiers = damageModifiers.ToArray();
                __state.Modified = true;
            }

            if (__state.OriginalDamagePoolModifiers != null &&
                damagePoolModifiers?.Count != __state.OriginalDamagePoolModifiers?.Length)
            {
                __instance.DamagePoolFactor.Modifiers = damagePoolModifiers.ToArray();
                __state.Modified = true;
            }
        }

        [HarmonyPostfix, HarmonyPatch(typeof(DamageEffectRules), nameof(DamageEffectRules.HitPart))]
        public static void PatchHitPartPostfix(DamageEffectRules __instance, Part hitPart, DamageEffectState __state)
        {
            if (!__state.Modified || !HitEffectTransformer.HasOnPart(hitPart) ||
                HitEffectTransformer.GetAllOnPart(hitPart) is not
                    { Count: > 0 } transformers) return;
            __instance.Damage.Modifiers = __state.OriginalDamageModifiers;
            if (__state.OriginalDamagePoolModifiers is not null)
            {
                __instance.DamagePoolFactor.Modifiers = __state.OriginalDamagePoolModifiers;
            }

            foreach (var (rule, damage) in __state.ConvertedDamage)
            {
                var transformer = __state.TransformerMap[rule];
                transformer.DoEffect(rule, damage);
            }
        }
    }

    public struct DamageEffectState
    {
        public ValueModifier[] OriginalDamageModifiers;
        public ValueModifier[]? OriginalDamagePoolModifiers;
        public bool Modified;
        public Dictionary<DamageEffectTransformerRules, float> ConvertedDamage;
        public Dictionary<DamageEffectTransformerRules, HitEffectTransformer> TransformerMap;
    }

    public class ModifierWrapper : ValueModifier
    {
        public readonly ValueModifier Modifier;
        private readonly Action<float> Callback;

        public ModifierWrapper(ValueModifier modifier, Action<float> callback)
        {
            Modifier = modifier;
            Callback = callback;
        }

        public override float GetValue<TStatus>(float value, in ValueModificationData<TStatus> data)
        {
            var result = Modifier.GetValue(value, data);
            Callback(value - result);
            return result;
        }
    }
}