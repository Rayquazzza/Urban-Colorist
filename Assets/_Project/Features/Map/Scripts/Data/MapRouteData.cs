using System.Collections.Generic;
using UnityEngine;

namespace Features.Map
{
    [CreateAssetMenu(menuName = "Urban Colorist/Map/Route Data", fileName = "MapRouteData")]
    public sealed class MapRouteData : ScriptableObject
    {
        [SerializeField] private string _routeId;
        [SerializeField] private List<MapNodeData> _nodes = new List<MapNodeData>();

        public string RouteId => string.IsNullOrWhiteSpace(_routeId) ? name : _routeId;
        public IReadOnlyList<MapNodeData> Nodes => _nodes;

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(_routeId))
                _routeId = name;
        }
    }
}