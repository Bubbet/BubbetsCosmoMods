using System.Collections.Concurrent;
using System.Reflection;
using Cosmoteer.Data;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Simulation.HitEffects;
using CosmoteerCoreLibrary;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.ObjectText;

namespace BubbetsCosmoMods.Components
{
    [ReflectiveSerialization(Explicit = true)]
    [ReflectivePortableHashing(Explicit = true)]
    [TrackMultipleReferences]
    public class MultiTargetEffectRules
    {
        /// <summary>
        /// Applies this hit effect to the game simulation.
        /// </summary>
        public void DoEffect(HitEffectParams effectParams)
        {
            foreach (var hitEffect in Effects)
            {
                hitEffect.DoEffect(effectParams);
            }
        }

        // Token: 0x04000695 RID: 1685
        [Serialize(Alias = "")] [PortableHash] public TargetEffectRules[] Effects;
    }

    [ReflectiveSerialization(Explicit = true)]
    [SerialBaseType(Explicit = true, TypeFieldName = "Type", ValueFieldName = "")]
    [ReflectivePortableHashing(Explicit = true)]
    public abstract class TargetEffectRules : IObjectTextContentDeserializable
    {
        [ExtraCustomObject]
        private static readonly ConcurrentDictionary<int, TargetEffectRules> _targetEffectRulesByID = new ConcurrentDictionary<int, TargetEffectRules>();
        public abstract void DoEffect(HitEffectParams effectParams);

        public void ReadContentFrom(ObjectTextSerializer s, IOTNode source,
            ProgressTracker? progressTracker, MemberInfo? member)
        {
            s.ReflectiveRead(source, this, false, progressTracker);

            s_portableHasher ??= new PortableHasher();
            ID = s_portableHasher.GetPortableHash(this);
            var rulesById = SerialState.CurrentOperation.GetCustomObject<ConcurrentDictionary<int, TargetEffectRules>>();
            rulesById.TryAdd(ID, this);
        }

        public int ID { get; private set; }
        
        [ThreadStatic]
        private static PortableHasher? s_portableHasher;
        
        [Serialize]
        [PortableHash]
        public ID<PartComponentRules> Storage;
        
        [Serialize]
        [PortableHash]
        public ID<ResourceRules> ResourceType;
        
        [Serialize]
        [PortableHash]
        public ModifiableFloat ConversionFactor;
    }
}