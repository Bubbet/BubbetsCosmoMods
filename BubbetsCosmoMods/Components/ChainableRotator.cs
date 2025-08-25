using Cosmoteer.Data;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Logic;
using Halfling.Geometry;

namespace BubbetsCosmoMods.Components
{
    public class ChainableRotator : PartComponent
    {
        private ChainablePartComponent _chainable;
        private IPartComponentValue _rotation;
        private float _prevRotation;

        public ChainableRotator(PartComponentRules rules) : base(rules)
        {
        }

        public new ChainableRotatorRules Rules => (ChainableRotatorRules)base.Rules;

        public override void OnAddedToPart(Part part)
        {
            _chainable = part.GetComponent<ChainablePartComponent>(Rules.TargetChainable);
            _rotation = part.GetComponent<IPartComponentValue>(Rules.ValueFrom.GetValueOrDefault());
            _rotation.ValueChanged += RotationChanged;
        }

        public override void OnRemovedFromPart(Part part)
        {
            _chainable = null;
            _rotation.ValueChanged -= RotationChanged;
            _rotation = null;
        }
        
        public void RotationChanged(object? sender, EventArgs e)
        {
            if (_prevRotation == _rotation.Value) return;
            _chainable.Rules.Rotation = new Direction(_rotation.Value);
            _chainable.InvalidateRotation();
            _prevRotation = _rotation.Value;
        }
    }

    [ReflectiveSerialization(Explicit = true)]
    [SerialDerivedType(TypeName = nameof(ChainableRotator))]
    [ReflectivePortableHashing(Explicit = true)]
    public class ChainableRotatorRules : PartComponentRules
    {
        public override PartComponent CreateComponent()
        {
            return new ChainableRotator(this);
        }

        [Serialize] public ID<PartComponentRules> TargetChainable;

        [Serialize(Optional = true)] [PortableHash]
        public ID<PartComponentRules>? ValueFrom;
    }
}