namespace Key._01.Scripts.Plant {
    internal class PlantPassiveState : PlantState {
        public override PlantStateType StateType => PlantStateType.Passive;

        public PlantPassiveState(Plant plant) : base(plant) {
        }

        public override void FixedUpdate() {
        }
    }
}
