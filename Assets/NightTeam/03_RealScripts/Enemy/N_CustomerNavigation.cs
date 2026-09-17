using System.Collections.Generic;
using NightTeam._03_RealScripts.ModuleSystem;
using NightTeam._03_RealScripts.Weapon;
using UnityEngine;
using UnityEngine.AI;

namespace NightTeam._03_RealScripts.Enemy
{
    // Builds only this scene's static collision geometry; no baked asset or package setup is needed.
    public class N_CustomerNavigation : MonoBehaviour
    {
        private NavMeshData _data;
        private NavMeshDataInstance _instance;
        public bool IsReady => _instance.valid;
        public int AgentTypeId { get; private set; }

        public void Build()
        {
            if (IsReady) return;
            var sources = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources((Transform)null, ~0, NavMeshCollectGeometry.PhysicsColliders,
                0, new List<NavMeshBuildMarkup>(), sources);
            sources.RemoveAll(source => source.component == null ||
                source.component.gameObject.scene != gameObject.scene || !IsEnvironment(source.component));
            if (sources.Count == 0) return;

            Bounds bounds = new Bounds(sources[0].transform.GetColumn(3), Vector3.one);
            foreach (var source in sources)
                if (source.component is Collider collider) bounds.Encapsulate(collider.bounds);
            bounds.Expand(8f);

            var settings = NavMesh.GetSettingsByIndex(0);
            AgentTypeId = settings.agentTypeID;
            settings.agentRadius = 1.5f;
            float tallestCustomer = 2f;
            foreach (var customer in FindObjectsByType<N_CustomerInteract>(FindObjectsSortMode.None))
                foreach (var body in customer.GetComponentsInChildren<Collider>())
                    tallestCustomer = Mathf.Max(tallestCustomer, body.bounds.size.y);
            settings.agentHeight = tallestCustomer;
            settings.agentClimb = 0.2f;
            settings.overrideVoxelSize = true;
            settings.voxelSize = 0.15f;
            _data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
            if (_data != null) _instance = NavMesh.AddNavMeshData(_data);
        }

        public static bool IsEnvironment(Component component)
        {
            if (component is Collider collider && (!collider.enabled || collider.isTrigger)) return false;
            return component.GetComponentInParent<N_ModuleOwner>() == null &&
                   component.GetComponentInParent<N_CustomerInteract>() == null &&
                   component.GetComponentInParent<TestWeapon>() == null;
        }

        public static bool HasClearHit(Vector3 from, Vector3 to)
        {
            Vector3 direction = to - from;
            foreach (var hit in Physics.RaycastAll(from, direction.normalized, direction.magnitude,
                         ~0, QueryTriggerInteraction.Ignore))
                if (IsEnvironment(hit.collider)) return false;
            return true;
        }

        private void OnDestroy()
        {
            if (_instance.valid) _instance.Remove();
            if (_data != null) Destroy(_data);
        }
    }
}
