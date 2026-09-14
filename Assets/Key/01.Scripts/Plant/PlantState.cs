namespace Key._01.Scripts.Plant {
    internal abstract class PlantState {
        protected readonly Plant plant;

        public abstract PlantStateType StateType { get; }

        protected PlantState(Plant plant) {
            this.plant = plant;
        }

        public virtual void Enter() {
        }

        public virtual void Exit() {
        }

        public abstract void FixedUpdate();
    }
}
