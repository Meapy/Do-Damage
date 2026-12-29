using System;
using System.Collections.Generic;
using WorldServer.core.objects;

namespace WorldServer.core.net.stats
{
    public sealed class StatTypeValue<T>
    {
        private readonly StatDataType _type;
        private readonly bool _updateSelfOnly;

        private readonly Entity _owner;
        private readonly Func<T, T> _transform;
        private T _transformValue;
        private T _value;

        public StatTypeValue(Entity e, StatDataType type, T value, bool updateSelfOnly = false, Func<T, T> transform = null)
        {
            _owner = e;
            _type = type;
            _updateSelfOnly = updateSelfOnly;
            _transform = transform;
            _value = value;
            _transformValue = Transform(value);
        }

        public T GetValue() => _value;

        /// <summary>Sets the value without telling anyone; whether what they see of it changed.</summary>
        public bool Change(T value)
        {
            // EqualityComparer, not _value.Equals(value): for a T like int that is object.Equals,
            // which boxed the value on every call (half of all the server's allocations)
            if (EqualityComparer<T>.Default.Equals(_value, value))
                return false;

            _value = value;

            var tVal = Transform(value);

            if (EqualityComparer<T>.Default.Equals(_transformValue, tVal))
                return false;

            _transformValue = tVal;
            return true;
        }

        public void SetValue(T value)
        {
            // nobody sees the owner: nothing to tell (and no boxing of the value for nobody)
            if (!Change(value) || !_owner.HasStatListeners)
                return;
            if (_type == StatDataType.None)
            {
                // a position (Entity X and Y): the players send it from the entity itself
                _owner.InvokeMoved();
                return;
            }

            // hacky fix to xp
            if (_owner is Player && _type == StatDataType.Experience)
                _owner.InvokeStatChange(_type, (int)(object)_transformValue - Player.GetLevelExp((_owner as Player).Level), _updateSelfOnly);
            else
                _owner.InvokeStatChange(_type, _transformValue, _updateSelfOnly);
        }

        public override string ToString() => _value.ToString();

        private T Transform(T value) => _transform == null ? value : _transform.Invoke(value);
    }
}
