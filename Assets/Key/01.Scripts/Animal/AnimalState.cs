using UnityEngine;

namespace Key._01.Scripts.Animal {
    internal abstract class AnimalState {
        protected readonly Animal animal;

        public abstract AnimalStateType StateType { get; }

        protected AnimalState(Animal animal) {
            this.animal = animal;
        }

        public virtual void Enter(Transform target) {
        }

        public virtual void Exit() {
        }

        public abstract void FixedUpdate();
    }
}
